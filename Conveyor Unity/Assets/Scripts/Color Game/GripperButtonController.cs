using UnityEngine;

namespace UR5eScanningBridge
{
    /// <summary>
    /// Opens/closes the Robotiq 2F-85 by driving ALL finger joints together.
    /// Pure Unity — no ROS, no URDF Importer.
    ///
    /// Unity's URDF import does not implement mimic joints, so only driving
    /// the left knuckle moves one finger. This script implements the mimic
    /// in software: every frame, the driven angle is copied to the five
    /// follower joints with per-joint multipliers (matching the URDF mimic
    /// tags: knuckles/inner knuckles +1, finger tips -1).
    ///
    /// If a finger bends the wrong way after import, flip that joint's
    /// multiplier sign in the Inspector — importer axis conventions can
    /// flip signs per joint.
    ///
    /// Wire UI buttons to OpenGripper() and CloseGripper().
    /// Works with GripperAttachController unchanged (it watches the left
    /// knuckle angle, which this script drives).
    /// </summary>
    public class GripperButtonController : MonoBehaviour
    {
        [Header("Driven joint (auto-found if empty)")]
        [Tooltip("robotiq_85_left_knuckle_joint's ArticulationBody")]
        public ArticulationBody knuckleJoint;

        [Header("Follower joints (auto-found if empty)")]
        public ArticulationBody rightKnuckle;
        public ArticulationBody leftInnerKnuckle;
        public ArticulationBody rightInnerKnuckle;
        public ArticulationBody leftFingerTip;
        public ArticulationBody rightFingerTip;

        [Header("Mimic multipliers (flip signs if a finger bends outward)")]
        public float rightKnuckleMult = 1f;
        public float leftInnerMult = 1f;
        public float rightInnerMult = 1f;
        public float leftTipMult = -1f;
        public float rightTipMult = -1f;

        [Header("Positions (radians on driven knuckle)")]
        public float openPosition = 0.0f;
        public float closedPosition = 0.7929f;

        [Header("Drive")]
        public float stiffness = 100000f;
        public float damping = 10000f;
        public float forceLimit = 10000f;

        [Header("Motion")]
        [Tooltip("Gripper speed in degrees/second.")]
        public float speed = 90f;

        private float targetDegrees;
        private float currentDegrees;

        void Start()
        {
            AutoFindMissing();

            if (knuckleJoint == null)
            {
                Debug.LogError("[GripperButtonController] Driven knuckle joint not found.");
                enabled = false;
                return;
            }

            // Configure drives on every finger joint so they hold position
            ConfigureDrive(knuckleJoint);
            ConfigureDrive(rightKnuckle);
            ConfigureDrive(leftInnerKnuckle);
            ConfigureDrive(rightInnerKnuckle);
            ConfigureDrive(leftFingerTip);
            ConfigureDrive(rightFingerTip);

            currentDegrees = knuckleJoint.xDrive.target;
            targetDegrees = currentDegrees;

            int found = CountFound();
            Debug.Log($"[GripperButtonController] Ready. Driving {found}/6 finger joints." +
                      (found < 6 ? " Missing joints listed below:" : ""));
            if (found < 6) LogMissing();
        }

        private void AutoFindMissing()
        {
            // Search under this object first, then the whole scene
            ArticulationBody[] local = GetComponentsInChildren<ArticulationBody>();
            ArticulationBody[] all = local.Length > 0 ? local : FindObjectsOfType<ArticulationBody>();
            // If some are still missing after local search, widen to scene
            AssignFrom(all);
            if (CountFound() < 6)
                AssignFrom(FindObjectsOfType<ArticulationBody>());
        }

        private void AssignFrom(ArticulationBody[] bodies)
        {
            foreach (var b in bodies)
            {
                string n = b.name;
                if (knuckleJoint == null && n.Contains("robotiq_85_left_knuckle"))
                    knuckleJoint = b;
                else if (rightKnuckle == null && n.Contains("robotiq_85_right_knuckle"))
                    rightKnuckle = b;
                else if (leftInnerKnuckle == null && n.Contains("robotiq_85_left_inner_knuckle"))
                    leftInnerKnuckle = b;
                else if (rightInnerKnuckle == null && n.Contains("robotiq_85_right_inner_knuckle"))
                    rightInnerKnuckle = b;
                else if (leftFingerTip == null && n.Contains("robotiq_85_left_finger_tip"))
                    leftFingerTip = b;
                else if (rightFingerTip == null && n.Contains("robotiq_85_right_finger_tip"))
                    rightFingerTip = b;
            }
        }

        private int CountFound()
        {
            int c = 0;
            if (knuckleJoint) c++;
            if (rightKnuckle) c++;
            if (leftInnerKnuckle) c++;
            if (rightInnerKnuckle) c++;
            if (leftFingerTip) c++;
            if (rightFingerTip) c++;
            return c;
        }

        private void LogMissing()
        {
            if (!knuckleJoint) Debug.LogWarning("  missing: left_knuckle (driven)");
            if (!rightKnuckle) Debug.LogWarning("  missing: right_knuckle");
            if (!leftInnerKnuckle) Debug.LogWarning("  missing: left_inner_knuckle");
            if (!rightInnerKnuckle) Debug.LogWarning("  missing: right_inner_knuckle");
            if (!leftFingerTip) Debug.LogWarning("  missing: left_finger_tip");
            if (!rightFingerTip) Debug.LogWarning("  missing: right_finger_tip");
        }

        private void ConfigureDrive(ArticulationBody body)
        {
            if (body == null) return;
            ArticulationDrive drive = body.xDrive;
            drive.stiffness = stiffness;
            drive.damping = damping;
            drive.forceLimit = forceLimit;
            body.xDrive = drive;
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

        /// <summary>0 = open, 1 = fully closed. Useful for a slider or analog trigger.</summary>
        public void SetGripperNormalized(float t)
        {
            float radians = Mathf.Lerp(openPosition, closedPosition, Mathf.Clamp01(t));
            targetDegrees = radians * Mathf.Rad2Deg;
        }

        void Update()
        {
            if (knuckleJoint == null) return;

            currentDegrees = Mathf.MoveTowards(currentDegrees, targetDegrees, speed * Time.deltaTime);

            // Driven joint + software mimic to all followers
            SetTarget(knuckleJoint, currentDegrees);
            SetTarget(rightKnuckle, currentDegrees * rightKnuckleMult);
            SetTarget(leftInnerKnuckle, currentDegrees * leftInnerMult);
            SetTarget(rightInnerKnuckle, currentDegrees * rightInnerMult);
            SetTarget(leftFingerTip, currentDegrees * leftTipMult);
            SetTarget(rightFingerTip, currentDegrees * rightTipMult);
        }

        private void SetTarget(ArticulationBody body, float degrees)
        {
            if (body == null) return;
            ArticulationDrive drive = body.xDrive;
            drive.target = degrees;
            body.xDrive = drive;
        }
    }
}