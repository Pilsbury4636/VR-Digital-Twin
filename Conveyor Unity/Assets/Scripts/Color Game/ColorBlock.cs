using UnityEngine;

namespace UR5eScanningBridge
{
    /// <summary>
    /// The set of colors used in the sorting game.
    /// Add or remove entries here and everything else adapts.
    /// </summary>
    public enum BlockColor
    {
        Red,
        Blue,
        Green,
        Yellow
    }

    /// <summary>
    /// Identity component placed on each spawnable block. Stores which
    /// color the block is, updates its material to match, and tracks
    /// whether it has already been scored.
    /// </summary>
    public class ColorBlock : MonoBehaviour
    {
        public BlockColor color;
        [HideInInspector] public bool scored = false;

        private Renderer rend;

        public static Color ToUnityColor(BlockColor c)
        {
            switch (c)
            {
                case BlockColor.Red:    return new Color(0.85f, 0.2f, 0.2f);
                case BlockColor.Blue:   return new Color(0.2f, 0.4f, 0.85f);
                case BlockColor.Green:  return new Color(0.2f, 0.7f, 0.3f);
                case BlockColor.Yellow: return new Color(0.9f, 0.8f, 0.2f);
                default:                return Color.gray;
            }
        }

        public void SetColor(BlockColor c)
        {
            color = c;
            if (rend == null) rend = GetComponent<Renderer>();
            if (rend != null)
                rend.material.color = ToUnityColor(c);
        }

        void Awake()
        {
            rend = GetComponent<Renderer>();
            SetColor(color);
        }
    }
}
