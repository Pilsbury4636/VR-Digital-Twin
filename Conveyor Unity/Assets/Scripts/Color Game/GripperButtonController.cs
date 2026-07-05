using UnityEngine;

namespace UR5eScanningBridge
{
    /// <summary>
    /// Opens/closes the Robotiq 2F-85 by driving the knuckle joint directly.
    /// Pure Unity — no ROS. Wire the Open/Close UI buttons to OpenGripper()
    /// and CloseGripper().
    ///
    /// Works alongside GripperAttachController: that script watches the same
    /// knuckle joint angle and grabs/releases Grippable objects, so closing
    /// via these buttons triggers the grab automatically.
    ///
    /// Setup:
    ///   1. Attach to any GameObject.
    ///   2. Assign the driven knuckle ArticulationBody
    ///      (robotiq_85_left_knuckle_joint) — or leave empty to auto-find.
    ///   3. Wire Open button -> OpenGripper(), Close button -> CloseGripper().
    /// </summary>
    public class GripperButtonController : MonoBehaviour
    {
        [Header("Gripper")]
        [Tooltip("Driven knuckle ArticulationBody. Auto-found if empty.")]
        public ArticulationBody knuckleJoint;

        [Header("Positions (radians)")]
        public float openPosition = 0.0f;
        public float closedPosition = 0.7929f;

        [Header("Drive")]
        public float stiffness = 100000f;
        public float damping = 10000f;
        public float forceLimit = 10000f;

        [Header("Motion")]
        [Tooltip("How fast the gripper moves toward the target (deg/sec-ish).")]
        public float speed = 90f;

        private float targetDegrees;
        private float currentDegrees;

        void Start()
        {
            if (knuckleJoint == null)
                AutoFind();

            if (knuckleJoint == null)
            {
                Debug.LogError("[GripperButtonController] No knuckle joint found.");
                enabled = false;
                return;
            }

            ArticulationDrive drive = knuckleJoint.xDrive;
            drive.stiffness = stiffness;
            drive.damping = damping;
            drive.forceLimit = forceLimit;
            knuckleJoint.xDrive = drive;

            currentDegrees = knuckleJoint.xDrive.target;
            targetDegrees = currentDegrees;
        }

        private void AutoFind()
        {
            ArticulationBody[] bodies = GetComponentsInChildren<ArticulationBody>();
            foreach (var b in bodies)
            {
                if (b.name.Contains("robotiq_85_left_knuckle"))
                {
                    knuckleJoint = b;
                    return;
                }
            }
            // Also try searching the whole scene if not under this object
            if (knuckleJoint == null)
            {
                foreach (var b in FindObjectsOfType<ArticulationBody>())
                {
                    if (b.name.Contains("robotiq_85_left_knuckle"))
                    {
                        knuckleJoint = b;
                        return;
                    }
                }
            }
        }

        // ─── Public API for buttons ───

        public void OpenGripper()
        {
            targetDegrees = openPosition * Mathf.Rad2Deg;
        }

        public void CloseGripper()
        {
            targetDegrees = closedPosition * Mathf.Rad2Deg;
        }

        void Update()
        {
            if (knuckleJoint == null) return;

            // Smoothly move current toward target
            currentDegrees = Mathf.MoveTowards(currentDegrees, targetDegrees, speed * Time.deltaTime);

            ArticulationDrive drive = knuckleJoint.xDrive;
            drive.target = currentDegrees;
            knuckleJoint.xDrive = drive;
        }
    }
}
