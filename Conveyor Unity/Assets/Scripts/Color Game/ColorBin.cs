using UnityEngine;

namespace UR5eScanningBridge
{
    /// <summary>
    /// A colored bin. Place one per color. Needs a Collider set to
    /// "Is Trigger" sized to the bin's opening. When a released block
    /// falls in, it reports the block + this bin to the game manager,
    /// which decides if the color matches.
    ///
    /// Setup:
    ///   1. Create a bin GameObject (a box, an open container mesh, etc.).
    ///   2. Add a Collider (e.g. BoxCollider), check "Is Trigger",
    ///      size it to the catch area.
    ///   3. Set acceptedColor in the Inspector.
    ///   4. Optionally assign a Renderer to tint the bin its color.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ColorBin : MonoBehaviour
    {
        [Header("Bin")]
        public BlockColor acceptedColor;

        [Tooltip("Optional: a renderer to tint this bin its color.")]
        public Renderer binRenderer;

        private ColorSortGame game;

        void Start()
        {
            game = FindObjectOfType<ColorSortGame>();

            // Tint the bin so players can see which color it wants
            if (binRenderer != null)
            {
                Color c = ColorBlock.ToUnityColor(acceptedColor);
                c.a = binRenderer.material.color.a;
                binRenderer.material.color = c;
            }

            // Make sure the collider is a trigger
            Collider col = GetComponent<Collider>();
            col.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            ColorBlock block = other.GetComponent<ColorBlock>();
            if (block == null)
                block = other.GetComponentInParent<ColorBlock>();
            if (block == null) return;

            // Ignore blocks that are still held (kinematic while gripped)
            Rigidbody rb = block.GetComponent<Rigidbody>();
            if (rb != null && rb.isKinematic) return;

            // Ignore already-scored blocks
            if (block.scored) return;

            block.scored = true;
            if (game != null)
                game.OnBlockSorted(block, this);
        }
    }
}
