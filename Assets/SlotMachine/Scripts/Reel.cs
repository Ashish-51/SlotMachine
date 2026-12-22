using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// Draws one reel. A few images recycle inside a masked window, so the strip
    /// appears endless. This class never decides results; it only shows them.
    /// </summary>
    public class Reel : MonoBehaviour
    {
        [SerializeField] private Image[] cells;          // ordered bottom to top
        [SerializeField] private float spacing = 90f;

        private Sprite[] sprites;
        private float position;                          // measured in strip steps

        public void Initialise(Sprite[] symbolSprites, int startStop)
        {
            sprites = symbolSprites;
            position = startStop;
            Draw();
        }

        /// <summary>Spins and lands on stopIndex after the given number of full turns.</summary>
        public IEnumerator SpinTo(int stopIndex, int turns, float duration)
        {
            int length = SlotMath.Strip.Length;
            float start = position;
            int steps = (stopIndex - Mathf.RoundToInt(start) % length + length) % length;
            float distance = turns * length + steps;
            const float overshoot = 0.25f;

            // Main movement: accelerate, hold speed, then brake.
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                position = start + (distance + overshoot) * Trapezoid(t / duration);
                Draw();
                yield return null;
            }

            // Small bounce back onto the exact stop.
            const float settle = 0.15f;
            for (float t = 0f; t < settle; t += Time.deltaTime)
            {
                position = start + distance + overshoot * (1f - Mathf.SmoothStep(0f, 1f, t / settle));
                Draw();
                yield return null;
            }

            position = stopIndex;
            Draw();
        }

        // Distance covered (0 to 1) for a trapezoid-shaped speed curve.
        private static float Trapezoid(float t)
        {
            const float accel = 0.2f, brake = 0.4f;
            float peak = 1f / (1f - accel / 2f - brake / 2f);

            if (t < accel) return peak * t * t / (2f * accel);
            if (t < 1f - brake) return peak * (accel / 2f + (t - accel));
            float left = 1f - t;
            return 1f - peak * left * left / (2f * brake);
        }

        private void Draw()
        {
            int length = SlotMath.Strip.Length;
            int whole = Mathf.FloorToInt(position);
            float fraction = position - whole;
            int middle = cells.Length / 2;

            for (int i = 0; i < cells.Length; i++)
            {
                int offset = i - middle;
                int index = ((whole + offset) % length + length) % length;
                cells[i].sprite = sprites[SlotMath.Strip[index]];
                cells[i].rectTransform.anchoredPosition = new Vector2(0f, (offset - fraction) * spacing);
            }
        }
    }
}
