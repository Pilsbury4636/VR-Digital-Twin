using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UR5eScanningBridge
{
    /// <summary>
    /// Runs the color-sort game: spawns colored blocks, keeps score, runs a
    /// timer, and reacts when a block lands in a bin. Pure Unity, no ROS.
    ///
    /// Setup:
    ///   1. Attach to an empty GameObject (e.g. "GameManager").
    ///   2. Add some spawn point Transforms (empty GameObjects above the
    ///      table) and assign them to Spawn Points.
    ///   3. Place your ColorBins in the scene with their acceptedColor set.
    ///   4. Optionally assign score/timer Text fields.
    ///   5. Press Play or call StartGame() from a button.
    ///
    /// Blocks are created at runtime as cubes with the components the gripper
    /// needs (Rigidbody, Collider, "Grippable" tag, ColorBlock). If you'd
    /// rather use a designed prefab, assign Block Prefab and it'll spawn that
    /// instead (must have a Rigidbody, Collider, "Grippable" tag, ColorBlock).
    /// </summary>
    public class ColorSortGame : MonoBehaviour
    {
        [Header("Spawning")]
        public Transform[] spawnPoints;
        [Tooltip("Optional designed prefab. If empty, a cube is generated.")]
        public GameObject blockPrefab;
        public float blockSize = 0.05f;
        public float blockMass = 0.2f;
        [Tooltip("How many blocks are active at once.")]
        public int maxActiveBlocks = 3;
        [Tooltip("Respawn a new block after one is sorted.")]
        public bool autoRespawn = true;

        [Header("Which colors are in play")]
        public List<BlockColor> activeColors = new List<BlockColor>()
        {
            BlockColor.Red, BlockColor.Blue, BlockColor.Green, BlockColor.Yellow
        };

        [Header("Game Rules")]
        public float gameDuration = 120f;   // seconds; 0 = no timer
        public int pointsPerCorrect = 1;
        public int pointsPerWrong = -1;

        [Header("UI (optional)")]
        public Text scoreText;
        public Text timerText;
        public Text messageText;   // brief "Correct!" / "Wrong bin!" feedback

        [Header("Audio (optional)")]
        public AudioSource audioSource;
        public AudioClip correctSound;
        public AudioClip wrongSound;

        private int score = 0;
        private float timeRemaining;
        private bool running = false;
        private readonly List<GameObject> activeBlocks = new List<GameObject>();
        private float messageClearTime = 0f;

        void Start()
        {
            StartGame();
        }

        public void StartGame()
        {
            // Clear any existing blocks
            foreach (var b in activeBlocks)
                if (b != null) Destroy(b);
            activeBlocks.Clear();

            score = 0;
            timeRemaining = gameDuration;
            running = true;
            UpdateScoreUI();

            for (int i = 0; i < maxActiveBlocks; i++)
                SpawnBlock();
        }

        public void EndGame()
        {
            running = false;
            ShowMessage($"Time! Final score: {score}", 999f);
        }

        void Update()
        {
            if (running && gameDuration > 0f)
            {
                timeRemaining -= Time.deltaTime;
                if (timeRemaining <= 0f)
                {
                    timeRemaining = 0f;
                    EndGame();
                }
                UpdateTimerUI();
            }

            // Clear transient feedback message
            if (messageText != null && Time.time > messageClearTime)
                messageText.text = "";
        }

        public void SpawnBlock()
        {
            if (spawnPoints == null || spawnPoints.Length == 0)
            {
                Debug.LogWarning("[ColorSortGame] No spawn points assigned.");
                return;
            }
            if (activeColors.Count == 0) return;

            Transform sp = spawnPoints[Random.Range(0, spawnPoints.Length)];
            BlockColor color = activeColors[Random.Range(0, activeColors.Count)];

            GameObject block;
            if (blockPrefab != null)
            {
                block = Instantiate(blockPrefab, sp.position, Random.rotation);
                ColorBlock cb = block.GetComponent<ColorBlock>();
                if (cb != null) cb.SetColor(color);
            }
            else
            {
                block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.transform.position = sp.position;
                block.transform.rotation = Random.rotation;
                block.transform.localScale = Vector3.one * blockSize;
                block.tag = "Grippable";

                Rigidbody rb = block.AddComponent<Rigidbody>();
                rb.mass = blockMass;

                ColorBlock cb = block.AddComponent<ColorBlock>();
                cb.SetColor(color);
            }

            activeBlocks.Add(block);
        }

        /// <summary>Called by ColorBin when a block lands in it.</summary>
        public void OnBlockSorted(ColorBlock block, ColorBin bin)
        {
            bool correct = block.color == bin.acceptedColor;

            if (correct)
            {
                score += pointsPerCorrect;
                ShowMessage("Correct!", 1.5f);
                PlaySound(correctSound);
            }
            else
            {
                score += pointsPerWrong;
                ShowMessage($"Wrong bin! That was {block.color}", 1.5f);
                PlaySound(wrongSound);
            }

            UpdateScoreUI();

            // Remove the sorted block shortly after it lands
            activeBlocks.Remove(block.gameObject);
            Destroy(block.gameObject, 0.5f);

            if (autoRespawn && running)
                Invoke(nameof(SpawnBlock), 1.0f);
        }

        private void UpdateScoreUI()
        {
            if (scoreText != null) scoreText.text = $"Score: {score}";
        }

        private void UpdateTimerUI()
        {
            if (timerText != null)
            {
                int s = Mathf.CeilToInt(timeRemaining);
                timerText.text = $"Time: {s / 60}:{(s % 60):00}";
            }
        }

        private void ShowMessage(string msg, float duration)
        {
            if (messageText != null)
            {
                messageText.text = msg;
                messageClearTime = Time.time + duration;
            }
            Debug.Log($"[ColorSortGame] {msg}");
        }

        private void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null)
                audioSource.PlayOneShot(clip);
        }
    }
}
