
using UnityEngine;
using UnityEngine.UI;
using TMPro;   // use Text + UnityEngine.UI instead if you're on legacy Text
using Unity.Robotics.ROSTCPConnector;

namespace UR5eScanningBridge
{
    /// <summary>
    /// World-space ROS connection indicator for VR.
    /// Shows IP + status, colored dot: green = connected,
    /// yellow = connecting/retrying, red = error, gray = idle.
    /// </summary>
    public class ROSStatusIndicator : MonoBehaviour
    {
        [Header("UI")]
        public TMP_Text statusText;     // e.g. "192.168.1.5:10000  Connected"
        public Image statusDot;         // a small circle Image

        [Header("Polling")]
        public float updateInterval = 0.5f;

        private ROSConnection ros;
        private float nextUpdate;

        void Start()
        {
            ros = ROSConnection.GetOrCreateInstance();
        }

        void Update()
        {
            if (Time.time < nextUpdate) return;
            nextUpdate = Time.time + updateInterval;
            if (ros == null) return;

            string endpoint = $"{ros.RosIPAddress}:{ros.RosPort}";

            if (ros.HasConnectionThread && !ros.HasConnectionError)
            {
                statusText.text = $"{endpoint}  Connected";
                statusDot.color = new Color(0.2f, 0.8f, 0.3f);   // green
            }
            else if (ros.HasConnectionThread && ros.HasConnectionError)
            {
                statusText.text = $"{endpoint}  Connecting...";
                statusDot.color = new Color(0.95f, 0.75f, 0.1f); // yellow
            }
            else
            {
                statusText.text = $"{endpoint}  Not connected";
                statusDot.color = Color.gray;
            }
        }
    }
}