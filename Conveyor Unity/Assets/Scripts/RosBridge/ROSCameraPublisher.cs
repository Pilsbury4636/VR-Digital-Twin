using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Robotics.ROSTCPConnector;

using RosImage = RosMessageTypes.Sensor.ImageMsg;
using RosCameraInfo = RosMessageTypes.Sensor.CameraInfoMsg;
using RosRegionOfInterest = RosMessageTypes.Sensor.RegionOfInterestMsg;
using RosHeader = RosMessageTypes.Std.HeaderMsg;
using RosTime = RosMessageTypes.BuiltinInterfaces.TimeMsg;

/// <summary>
/// Publishes a Unity camera to ROS as sensor_msgs/Image + CameraInfo, using
/// the same topic names the RealSense driver would use. yolo_ros consumes
/// these identically to a physical camera.
///
/// Attach to a Camera. Assign depthCamera to the same Camera (or a second one
/// at the same transform) if publishing depth.
///
/// Author: Penuel | MERIT Lab
/// </summary>
[RequireComponent(typeof(Camera))]
public class ROSCameraPublisher : MonoBehaviour
{
    [Header("Topics")]
    public string colorTopic = "/camera/color/image_raw";
    public string colorInfoTopic = "/camera/color/camera_info";
    public string depthTopic = "/camera/aligned_depth_to_color/image_raw";
    public string depthInfoTopic = "/camera/aligned_depth_to_color/camera_info";

    [Header("Frames")]
    [Tooltip("Must match the frame used in your hand-eye calibration TF.")]
    public string frameId = "camera_color_optical_frame";

    [Header("Resolution")]
    public int imageWidth = 640;
    public int imageHeight = 480;

    [Header("Rate")]
    [Tooltip("GPU readback is expensive. 5-10 Hz is plenty for grasping.")]
    public float publishRateHz = 10f;

    [Header("Depth")]
    public bool publishDepth = true;
    [Tooltip("Shader that writes linear eye depth in metres to the red channel.")]
    public Shader depthShader;
    [Tooltip("Depth values beyond this are published as 0 (invalid), like a real sensor.")]
    public float maxDepthMeters = 4.0f;

    ROSConnection ros;
    Camera cam;

    RenderTexture colorRT;
    Texture2D colorTex;

    RenderTexture depthRT;
    Texture2D depthTex;
    Material depthMaterial;

    RosImage colorMsg;
    RosImage depthMsg;
    RosCameraInfo infoMsg;

    byte[] colorBuffer;
    byte[] depthBuffer;

    float publishInterval;
    float lastPublishTime;
    uint seq;

    void Start()
    {
        cam = GetComponent<Camera>();
        publishInterval = 1f / Mathf.Max(publishRateHz, 0.1f);

        ros = ROSConnection.GetOrCreateInstance();
        ros.RegisterPublisher<RosImage>(colorTopic);
        ros.RegisterPublisher<RosCameraInfo>(colorInfoTopic);

        if (publishDepth)
        {
            ros.RegisterPublisher<RosImage>(depthTopic);
            ros.RegisterPublisher<RosCameraInfo>(depthInfoTopic);
        }

        // --- color targets -------------------------------------------------
        colorRT = new RenderTexture(imageWidth, imageHeight, 24, RenderTextureFormat.ARGB32);
        colorTex = new Texture2D(imageWidth, imageHeight, TextureFormat.RGB24, false);
        colorBuffer = new byte[imageWidth * imageHeight * 3];   // rgb8

        // --- depth targets -------------------------------------------------
        if (publishDepth)
        {
            if (depthShader == null)
                Debug.LogError("[ROSCameraPublisher] publishDepth is on but no depthShader assigned.");
            else
                depthMaterial = new Material(depthShader);

            // RFloat: full-precision linear depth in metres before conversion.
            depthRT = new RenderTexture(imageWidth, imageHeight, 24, RenderTextureFormat.RFloat);
            depthTex = new Texture2D(imageWidth, imageHeight, TextureFormat.RFloat, false);
            depthBuffer = new byte[imageWidth * imageHeight * 2];   // 16UC1

            cam.depthTextureMode |= DepthTextureMode.Depth;
        }

        colorMsg = new RosImage();
        depthMsg = new RosImage();
        infoMsg = BuildCameraInfo();
        ros.RegisterPublisher<RosImage>(colorTopic);
        Debug.Log("color registered");
        ros.RegisterPublisher<RosCameraInfo>(colorInfoTopic);
        Debug.Log("info registered");
        Debug.Log(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.name ?? "Built-in");
    }

    void LateUpdate()
    {
        if (Time.time - lastPublishTime < publishInterval) return;
        lastPublishTime = Time.time;

        RosTime stamp = GetRosTime();

        PublishColor(stamp);
        if (publishDepth && depthShader != null) PublishDepth(stamp);

        seq++;
    }

    // ---------------------------------------------------------------- color
    void PublishColor(RosTime stamp)
    {
        RenderTexture prevTarget = cam.targetTexture;
        RenderTexture prevActive = RenderTexture.active;

        cam.targetTexture = colorRT;
        cam.Render();

        RenderTexture.active = colorRT;
        colorTex.ReadPixels(new Rect(0, 0, imageWidth, imageHeight), 0, 0);
        colorTex.Apply();

        cam.targetTexture = prevTarget;
        RenderTexture.active = prevActive;

        // Unity's texture origin is bottom-left; ROS images are top-left.
        // Copy row by row in reverse rather than flipping the whole texture.
        byte[] raw = colorTex.GetRawTextureData();
        int rowBytes = imageWidth * 3;
        for (int y = 0; y < imageHeight; y++)
        {
            int srcRow = (imageHeight - 1 - y) * rowBytes;
            Buffer.BlockCopy(raw, srcRow, colorBuffer, y * rowBytes, rowBytes);
        }

        colorMsg.header = new RosHeader { frame_id = frameId, stamp = stamp };
        colorMsg.height = (uint)imageHeight;
        colorMsg.width = (uint)imageWidth;
        colorMsg.encoding = "rgb8";
        colorMsg.is_bigendian = 0;
        colorMsg.step = (uint)rowBytes;
        colorMsg.data = colorBuffer;

        ros.Publish(colorTopic, colorMsg);

        infoMsg.header = colorMsg.header;
        ros.Publish(colorInfoTopic, infoMsg);
    }

    // ---------------------------------------------------------------- depth
    void PublishDepth(RosTime stamp)
    {
        RenderTexture prevActive = RenderTexture.active;
        RenderTexture prevTarget = cam.targetTexture;
        Color prevBg = cam.backgroundColor;
        CameraClearFlags prevFlags = cam.clearFlags;

        cam.targetTexture = depthRT;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;      // background = 0 = invalid
        cam.RenderWithShader(depthShader, "");

        cam.targetTexture = prevTarget;
        cam.clearFlags = prevFlags;
        cam.backgroundColor = prevBg;

        RenderTexture.active = depthRT;
        depthTex.ReadPixels(new Rect(0, 0, imageWidth, imageHeight), 0, 0);
        depthTex.Apply();
        RenderTexture.active = prevActive;

        // --- everything below is unchanged ---
        Color[] pixels = depthTex.GetPixels();
        int idx = 0;
        for (int y = imageHeight - 1; y >= 0; y--)
        {
            for (int x = 0; x < imageWidth; x++)
            {
                float meters = pixels[y * imageWidth + x].r;

                ushort mm = 0;
                if (meters > 0.01f && meters < maxDepthMeters)
                    mm = (ushort)Mathf.RoundToInt(meters * 1000f);

                depthBuffer[idx++] = (byte)(mm & 0xFF);
                depthBuffer[idx++] = (byte)((mm >> 8) & 0xFF);
            }
        }

        depthMsg.header = new RosHeader { frame_id = frameId, stamp = stamp };
        depthMsg.height = (uint)imageHeight;
        depthMsg.width = (uint)imageWidth;
        depthMsg.encoding = "16UC1";
        depthMsg.is_bigendian = 0;
        depthMsg.step = (uint)(imageWidth * 2);
        depthMsg.data = depthBuffer;

        ros.Publish(depthTopic, depthMsg);

        infoMsg.header = depthMsg.header;
        ros.Publish(depthInfoTopic, infoMsg);
    }

    // ----------------------------------------------------------- intrinsics
    /// <summary>
    /// Derives pinhole intrinsics from the Unity camera's vertical FOV.
    /// Unity cameras have no lens distortion, so D is all zeros -- which is
    /// actually one fewer error source than a real camera.
    /// </summary>
    RosCameraInfo BuildCameraInfo()
    {
        float vFovRad = cam.fieldOfView * Mathf.Deg2Rad;
        double fy = (imageHeight * 0.5) / Math.Tan(vFovRad * 0.5);
        double fx = fy;                       // square pixels
        double cx = imageWidth * 0.5;
        double cy = imageHeight * 0.5;

        var info = new RosCameraInfo
        {
            height = (uint)imageHeight,
            width = (uint)imageWidth,
            distortion_model = "plumb_bob",
            D = new double[] { 0, 0, 0, 0, 0 },
            K = new double[]
            {
                fx, 0,  cx,
                0,  fy, cy,
                0,  0,  1
            },
            R = new double[]
            {
                1, 0, 0,
                0, 1, 0,
                0, 0, 1
            },
            P = new double[]
            {
                fx, 0,  cx, 0,
                0,  fy, cy, 0,
                0,  0,  1,  0
            },
            binning_x = 0,
            binning_y = 0,
            roi = new RosRegionOfInterest()
        };

        return info;
    }

    RosTime GetRosTime()
    {
        double now = (double)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
        return new RosTime
        {
            sec = (int)now,
            nanosec = (uint)((now - Math.Floor(now)) * 1e9)
        };
    }

    void OnDestroy()
    {
        if (colorRT != null) colorRT.Release();
        if (depthRT != null) depthRT.Release();
    }
}
