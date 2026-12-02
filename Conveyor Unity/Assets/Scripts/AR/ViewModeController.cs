using UnityEngine;

/// <summary>
/// Switches between two ways of viewing the same scene:
///
///   Local  (passthrough) - operator is in the lab beside the real arm and
///                          sees the room around the virtual cell.
///   Remote (full VR)     - operator is elsewhere; the virtual cell is their
///                          only view of the workspace, so the environment
///                          geometry and skybox stay.
///
/// Same scene, same ROS connection, one runtime flag. Not two builds.
///
/// SETUP
///   - Attach to any persistent GameObject in the scene.
///   - Assign xrCamera (usually CenterEyeAnchor or Main Camera).
///   - Assign passthroughLayer (the OVRPassthroughLayer component).
///   - Optionally list environment objects to hide in passthrough mode.
///     Leave that list empty to keep the floor/table/conveyor visible in
///     both modes, which is the default and the simpler demo.
///
/// Author: Penuel | MERIT Lab
/// </summary>
public class ViewModeController : MonoBehaviour
{
    public enum ViewMode
    {
        LocalPassthrough,
        RemoteVR,
    }

    [Header("Mode")]
    public ViewMode startMode = ViewMode.LocalPassthrough;

    [Header("References")]
    [Tooltip("The XR camera. Usually CenterEyeAnchor under OVRCameraRig.")]
    public Camera xrCamera;

    [Tooltip("OVRPassthroughLayer component. Typed as Behaviour so this file " +
             "compiles without the Meta SDK present; assign the real " +
             "component in the inspector.")]
    public Behaviour passthroughLayer;

    [Header("Remote VR appearance")]
    [Tooltip("Skybox used in remote mode. Leave null to keep whatever the " +
             "lighting settings already use.")]
    public Material remoteSkybox;

    [Tooltip("Background colour in remote mode if no skybox is assigned.")]
    public Color remoteBackground = new Color(0.19f, 0.30f, 0.47f);

    [Header("Optional")]
    [Tooltip("Objects hidden in passthrough mode and shown in remote mode. " +
             "Leave empty to keep the environment visible in both. The floor " +
             "is the usual candidate: it clashes with the real floor but a " +
             "remote operator needs it for spatial reference.")]
    public GameObject[] environmentOnlyInRemote;

    ViewMode current;
    Material originalSkybox;

    void Start()
    {
        originalSkybox = RenderSettings.skybox;

        if (xrCamera == null) xrCamera = Camera.main;
        if (xrCamera == null)
        {
            Debug.LogError("[ViewModeController] No camera assigned and none " +
                           "tagged MainCamera.");
            enabled = false;
            return;
        }

        SetMode(startMode);
    }

    public void SetMode(ViewMode mode)
    {
        current = mode;

        bool passthrough = mode == ViewMode.LocalPassthrough;

        // --- passthrough layer ---
        if (passthroughLayer != null)
        {
            passthroughLayer.enabled = passthrough;
        }
        else if (passthrough)
        {
            Debug.LogWarning("[ViewModeController] Passthrough mode requested " +
                             "but no passthroughLayer assigned. You will get a " +
                             "black background, not the room.");
        }

        // --- camera clear ---
        // Alpha 0 is what actually lets passthrough show through. This is the
        // single most common cause of 'passthrough is just black'.
        if (passthrough)
        {
            xrCamera.clearFlags = CameraClearFlags.SolidColor;
            xrCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            RenderSettings.skybox = null;
        }
        else
        {
            Material sky = remoteSkybox != null ? remoteSkybox : originalSkybox;

            if (sky != null)
            {
                RenderSettings.skybox = sky;
                xrCamera.clearFlags = CameraClearFlags.Skybox;
            }
            else
            {
                xrCamera.clearFlags = CameraClearFlags.SolidColor;
                xrCamera.backgroundColor = remoteBackground;
            }
        }

        DynamicGI.UpdateEnvironment();

        // --- environment geometry ---
        if (environmentOnlyInRemote != null)
        {
            foreach (var go in environmentOnlyInRemote)
            {
                if (go != null) go.SetActive(!passthrough);
            }
        }

        Debug.Log($"[ViewModeController] Mode: {mode}");
    }

    /// <summary>Wire to a UI button.</summary>
    public void ToggleMode()
    {
        SetMode(current == ViewMode.LocalPassthrough
                ? ViewMode.RemoteVR
                : ViewMode.LocalPassthrough);
    }

    public void SetLocalPassthrough() => SetMode(ViewMode.LocalPassthrough);
    public void SetRemoteVR() => SetMode(ViewMode.RemoteVR);

    public ViewMode CurrentMode => current;
}
