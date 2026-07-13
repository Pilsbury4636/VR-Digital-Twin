using UnityEngine;
using UnityEngine.UI;

namespace UR5eScanningBridge
{
    /// <summary>
    /// Drives the 6 UR5e arm joints from UI sliders. Pure Unity — no ROS,
    /// no URDF Importer — so it builds and runs on Android / Meta Quest.
    ///
    /// Each slider (0..1) maps to a joint's angle range and writes directly
    /// to that ArticulationBody's xDrive.target.
    ///
    /// Setup:
    ///   1. Build 6 UI Sliders in your world-space Canvas.
    ///   2. Attach this script to any GameObject.
    ///   3. Assign the 6 ArticulationBodies (in order: shoulder_pan,
    ///      shoulder_lift, elbow, wrist_1, wrist_2, wrist_3) to Joints[].
    ///   4. Assign the 6 matching Sliders to Sliders[].
    ///   5. Adjust min/max angle ranges per joint if needed.
    ///
    /// The sliders drive the arm; nothing reads back — this is manual
    /// joystick-style control, exactly what you want for the game.
    /// </summary>
    public class JointSliderController : MonoBehaviour
    {
        [System.Serializable]
        public class JointSlider
        {
            public string label = "joint";
            public ArticulationBody joint;
            public Slider slider;

            [Tooltip("Min angle (degrees) at slider value 0.")]
            public float minAngle = -180f;

            [Tooltip("Max angle (degrees) at slider value 1.")]
            public float maxAngle = 180f;

            [HideInInspector] public float currentTarget;
        }

        [Header("Drive Configuration")]
        public float driveStiffness = 100000f;
        public float driveDamping = 10000f;
        public float driveForceLimit = 10000f;

        [Header("Joints (in order: pan, lift, elbow, wrist1, wrist2, wrist3)")]
        public JointSlider[] joints = new JointSlider[6];

        [Header("Motion")]
        [Tooltip("Max joint speed in degrees/second — lower = smoother, less jitter.")]
        public float jointSpeed = 60f;

        void Start()
        {
            foreach (var j in joints)
            {
                if (j.joint == null || j.slider == null)
                {
                    Debug.LogWarning($"[JointSliderController] '{j.label}' missing joint or slider.");
                    continue;
                }

                // Configure the drive so the joint actually holds position
                ArticulationDrive drive = j.joint.xDrive;
                drive.stiffness = driveStiffness;
                drive.damping = driveDamping;
                drive.forceLimit = driveForceLimit;
                j.joint.xDrive = drive;

                // Initialize slider to the joint's current angle
                float currentAngle = j.joint.xDrive.target;
                float normalized = Mathf.InverseLerp(j.minAngle, j.maxAngle, currentAngle);
                j.slider.SetValueWithoutNotify(normalized);
                j.currentTarget = currentAngle;

                // Wire the slider's onValueChanged to this joint
                JointSlider captured = j; // capture for closure
                j.slider.onValueChanged.AddListener((v) => OnSliderChanged(captured, v));
            }
        }

        private void OnSliderChanged(JointSlider j, float value)
        {
            // Map slider 0..1 to the joint's angle range
            j.currentTarget = Mathf.Lerp(j.minAngle, j.maxAngle, value);
        }

        void Update()
        {
            // Apply targets every frame so the arm smoothly tracks the sliders
            foreach (var j in joints)
            {
                if (j.joint == null) continue;
                ArticulationDrive drive = j.joint.xDrive;
                drive.target = Mathf.MoveTowards(drive.target, j.currentTarget, jointSpeed * Time.deltaTime);
                j.joint.xDrive = drive;
            }
        }

        /// <summary>Reset all sliders (and the arm) to a neutral pose.</summary>
        public void ResetToZero()
        {
            foreach (var j in joints)
            {
                if (j.slider == null) continue;
                float normalized = Mathf.InverseLerp(j.minAngle, j.maxAngle, 0f);
                j.slider.value = normalized; // fires onValueChanged
            }
        }
    }
}
