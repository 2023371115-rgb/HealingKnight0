using HealingKnight.Gameplay.Level;
using UnityEngine;

namespace HealingKnight.Gameplay.Effects
{
    /// <summary>
    /// VELO de color sobre parte de la pantalla (ojo rojo del adenovirus): manchas en las orillas que siguen a la
    /// cámara y tapan parte de la vista según 'Intensity' (0..1). Sube y baja suave; con 0 se borra solo.
    /// </summary>
    public class ScreenVeil : MonoBehaviour
    {
        private const int Patches = 6;
        private SpriteRenderer[] patches;
        private SpriteRenderer wash;
        private Color color = new Color(0.95f, 0.15f, 0.2f);
        private float intensity, target;

        public static ScreenVeil Current { get; private set; }
        public float Intensity => intensity;
        public float Target => target;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public static ScreenVeil Ensure(Color tint)
        {
            if (Current == null)
            {
                var go = new GameObject("VeloDePantalla");
                Current = go.AddComponent<ScreenVeil>();
                Current.Build();
            }
            Current.color = tint;
            return Current;
        }

        /// <summary>Hacia dónde va (0..1).</summary>
        public void SetTarget(float value) => target = Mathf.Clamp01(value);
        public void Add(float amount) => target = Mathf.Clamp01(target + amount);

        /// <summary>Limpia la vista al instante (lágrimas artificiales).</summary>
        public void ClearNow()
        {
            target = 0f;
            intensity = 0f;
            Apply();
        }

        private void Build()
        {
            patches = new SpriteRenderer[Patches];
            for (int i = 0; i < Patches; i++)
                patches[i] = CodeSprites.Add(transform, CodeSprites.Glow, new Color(color.r, color.g, color.b, 0f), 890 + i, Vector2.zero, Vector2.one, "Mancha" + i);
            wash = CodeSprites.Add(transform, CodeSprites.Vignette, new Color(color.r, color.g, color.b, 0f), 889, Vector2.zero, Vector2.one, "Orillas");
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        private void LateUpdate()
        {
            intensity = Mathf.MoveTowards(intensity, target, Time.deltaTime * 0.6f);
            Apply();
            if (target <= 0f && intensity <= 0.001f) Destroy(gameObject);
        }

        private void Apply()
        {
            Camera cam = Camera.main;
            if (cam == null || patches == null) return;
            float h = cam.orthographic ? cam.orthographicSize : 6f;
            float w = h * cam.aspect;
            transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
            wash.transform.localScale = new Vector3(w * 2.2f, h * 2.2f, 1f);
            wash.color = new Color(color.r, color.g, color.b, 0.55f * intensity);
            float t = Time.time;
            for (int i = 0; i < Patches; i++)
            {
                // Manchas en las orillas y esquinas; con más intensidad crecen hacia el centro.
                float a = i * Mathf.PI * 2f / Patches + 0.4f;
                float reach = Mathf.Lerp(1.05f, 0.55f, intensity);
                Vector2 p = new Vector2(Mathf.Cos(a) * w * reach, Mathf.Sin(a) * h * reach);
                float s = Mathf.Lerp(0.6f, 1.5f, intensity) * h * (0.9f + 0.1f * Mathf.Sin(t * 1.3f + i));
                patches[i].transform.localPosition = p;
                patches[i].transform.localScale = new Vector3(s * 1.6f, s * 1.2f, 1f);
                patches[i].color = new Color(color.r, color.g, color.b, 0.7f * intensity);
            }
        }
    }
}
