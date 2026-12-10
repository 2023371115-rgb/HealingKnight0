using UnityEngine;

namespace HealingKnight.Gameplay.Hazards
{
    /// <summary>
    /// Aparece, se mantiene y se desvanece (con una reducción uniforme opcional). Se usa para la disolución y el residuo
    /// de las barreras. hold &lt; 0 = se queda para siempre (decoración). Avanza con Time.deltaTime (respeta la pausa).
    /// </summary>
    public class BarrierFx : MonoBehaviour
    {
        private SpriteRenderer sr;
        private float fadeIn, hold, fadeOut, endScale = 1f, time;
        private Vector3 baseScale;

        public static BarrierFx Setup(GameObject go, SpriteRenderer renderer, float fadeInSeconds, float holdSeconds,
            float fadeOutSeconds, float endScaleMultiplier = 1f)
        {
            var fx = go.AddComponent<BarrierFx>();
            fx.sr = renderer;
            fx.fadeIn = fadeInSeconds;
            fx.hold = holdSeconds;
            fx.fadeOut = fadeOutSeconds;
            fx.endScale = endScaleMultiplier;
            fx.baseScale = go.transform.localScale;
            fx.Apply(fadeInSeconds > 0f ? 0f : 1f);
            return fx;
        }

        private void Update()
        {
            time += Time.deltaTime;
            float alpha;
            if (fadeIn > 0f && time < fadeIn)
            {
                alpha = time / fadeIn;
            }
            else if (hold < 0f)
            {
                alpha = 1f;
            }
            else
            {
                float after = time - fadeIn - hold;
                if (after <= 0f)
                {
                    alpha = 1f;
                }
                else
                {
                    float k = fadeOut > 0f ? Mathf.Clamp01(after / fadeOut) : 1f;
                    transform.localScale = baseScale * Mathf.Lerp(1f, endScale, k);
                    if (k >= 1f)
                    {
                        Destroy(gameObject);
                        return;
                    }
                    alpha = 1f - k;
                }
            }
            Apply(alpha);
        }

        private void Apply(float alpha)
        {
            if (sr == null) return;
            Color c = sr.color;
            c.a = alpha;
            sr.color = c;
        }
    }
}
