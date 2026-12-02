using System.Collections;
using UnityEngine;

/// <summary>
/// Places the virtual inspection cell relative to where the headset is when
/// the app starts, then leaves it alone.
///
/// Deliberately NOT parented to the camera. Parenting would make the cell
/// follow your head, which turns it into a HUD and breaks the sense that the
/// robot occupies a fixed place in the room.
///
/// Attach to an empty GameObject that is the parent of the whole cell
/// (robot, table, conveyor, floor). Assign that parent to cellRoot, or leave
/// it null to place this object's own transform.
///
/// Author: Penuel | MERIT Lab
/// </summary>
public class CellPlacer : MonoBehaviour
{
    [Header("What to place")]
    [Tooltip("Root of the cell. Leave empty to place this GameObject.")]
    public Transform cellRoot;

    [Header("Placement")]
    [Tooltip("Metres in front of the headset's starting position.")]
    public float distance = 2.0f;

    [Tooltip("Metres to the side. Positive is right.")]
    public float lateralOffset = 0f;

    [Tooltip("Cell floor height relative to the headset's tracking origin. " +
             "0 puts it on the detected floor, which is usually what you want.")]
    public float heightOffset = 0f;

    [Tooltip("Face the cell toward the user on placement.")]
    public bool faceUser = true;

    [Header("Timing")]
    [Tooltip("Frames to wait before placing. Head tracking needs a moment to " +
             "settle after launch; placing on frame 0 can use a stale pose.")]
    public int settleFrames = 30;

    [Header("Repositioning")]
    [Tooltip("Hold this to re-place the cell at your current position. " +
             "Useful during a demo if you start facing the wrong way.")]
    public KeyCode repositionKey = KeyCode.None;

    Transform head;
    bool placed;

    void Start()
    {
        if (cellRoot == null) cellRoot = transform;

        head = Camera.main != null ? Camera.main.transform : null;
        if (head == null)
        {
            Debug.LogError("[CellPlacer] No camera tagged MainCamera. " +
                           "Cell will not be placed.");
            enabled = false;
            return;
        }

        StartCoroutine(PlaceAfterSettle());
    }

    IEnumerator PlaceAfterSettle()
    {
        for (int i = 0; i < settleFrames; i++) yield return null;
        Place();
    }

    void Update()
    {
        if (repositionKey != KeyCode.None && Input.GetKeyDown(repositionKey))
            Place();
    }

    /// <summary>
    /// Snap the cell to a spot relative to the headset's current pose.
    /// Public so a UI button can call it.
    /// </summary>
    public void Place()
    {
        // Flatten the head's forward onto the horizontal plane. Without this,
        // looking up or down at launch tilts the whole cell.
        Vector3 forward = head.forward;
        forward.y = 0f;

        if (forward.sqrMagnitude < 0.0001f)
        {
            // Looking straight up or down. Fall back to head 'up' projected
            // flat, which is the direction the body is facing.
            forward = head.up;
            forward.y = 0f;
        }

        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized * -1f;

        Vector3 position = head.position
                         + forward * distance
                         + right * lateralOffset;

        position.y = cellRoot.position.y + heightOffset;

        cellRoot.position = position;

        if (faceUser)
        {
            // Cell's forward points back at the user.
            cellRoot.rotation = Quaternion.LookRotation(-forward, Vector3.up);
        }

        placed = true;

        Debug.Log($"[CellPlacer] Placed cell at {position}, " +
                  $"facing {cellRoot.eulerAngles.y:F1} deg");
    }

    public bool IsPlaced => placed;
}
