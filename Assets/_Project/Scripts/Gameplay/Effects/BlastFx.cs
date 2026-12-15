using System.Collections.Generic;
using UnityEngine;

namespace HealingKnight.Gameplay.Effects
{
    /// <summary>
    /// EXPLOSIÓN DE CARICATURA (bombas, misiles y sus estallidos de más): un destello, una nube de bolitas con un solo
    /// contorno grueso que se infla con rebote y se deshace hacia arriba, y una onda que marca hasta dónde llegó el
    /// daño. Del color del medicamento. Todo con figuras en código y reusado (pool): no crea basura por explosión.
    /// </summary>
    public class BlastFx : MonoBehaviour
    {
        private const int Puffs = 8;
        private const float Life = 0.62f;
        private static readonly Stack<BlastFx> pool = new Stack<BlastFx>();
        private static readonly Color Ink = new Color(0.17f, 0.05f, 0.09f, 1f);

        private SpriteRenderer flash, core, ring, ring2;
        private readonly SpriteRenderer[] line = new SpriteRenderer[Puffs], fill = new SpriteRenderer[Puffs];
        private readonly Vector2[] dir = new Vector2[Puffs];
        private readonly float[] size = new float[Puffs], reach = new float[Puffs];
        private float radius, cloud, age;
        private int rings;
        private Color color, light, smoke;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => pool.Clear();

        /// <summary>
        /// Una explosión en 'at' que alcanza 'radius'. 'cloud' = tamaño de la nube (1 normal, menos para ondas o
        /// estallidos chicos); 'rings' = cuántas ondas salen (0, 1 o 2).
        /// </summary>
        public static BlastFx Spawn(Vector2 at, float radius, Color color, float cloud = 1f, int rings = 1)
        {
            BlastFx fx = null;
            while (fx == null && pool.Count > 0) fx = pool.Pop();   // los de una escena anterior ya no existen
            if (fx == null) fx = new GameObject("Explosion").AddComponent<BlastFx>().Build();
            fx.transform.position = new Vector3(at.x, at.y, 0f);
            fx.Begin(Mathf.Max(0.2f, radius), color, cloud, rings);
            return fx;
        }

        private BlastFx Build()
        {
            for (int i = 0; i < Puffs; i++)
            {
                line[i] = CodeSprites.Add(transform, CodeSprites.Circle, Ink, 51, Vector2.zero, Vector2.one, "Contorno" + i);
                fill[i] = CodeSprites.Add(transform, CodeSprites.Circle, Color.white, 52, Vector2.zero, Vector2.one, "Bolita" + i);
            }
            core = CodeSprites.Add(transform, CodeSprites.Circle, Color.white, 53, Vector2.zero, Vector2.one, "Centro");
            flash = CodeSprites.Add(transform, CodeSprites.Glow, Color.white, 54, Vector2.zero, Vector2.one, "Destello");
            ring = CodeSprites.Add(transform, CodeSprites.Ring, Color.white, 55, Vector2.zero, Vector2.one, "Onda");
            ring2 = CodeSprites.Add(transform, CodeSprites.Ring, Color.white, 55, Vector2.zero, Vector2.one, "Onda2");
            return this;
        }

        private void Begin(float r, Color c, float cloudScale, int ringCount)
        {
            radius = r;
            cloud = Mathf.Max(0.1f, cloudScale);
            rings = Mathf.Clamp(ringCount, 0, 2);
            color = c; color.a = 1f;
            light = Color.Lerp(color, Color.white, 0.45f);
            smoke = Color.Lerp(color, new Color(0.45f, 0.42f, 0.5f), 0.55f);
            age = 0f;
            float spin = Random.Range(0f, 360f);
            for (int i = 0; i < Puffs; i++)
            {
                // La 0 es la del centro; las demás alrededor (un poco desordenadas, como una nube de verdad).
                float a = (spin + (i - 1) * 360f / (Puffs - 1) + Random.Range(-14f, 14f)) * Mathf.Deg2Rad;
                dir[i] = i == 0 ? new Vector2(0f, 0.1f) : new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                size[i] = i == 0 ? 0.95f : Random.Range(0.55f, 0.78f);
                reach[i] = i == 0 ? 1f : Random.Range(0.78f, 1.15f);
            }
            gameObject.SetActive(true);
            Apply();
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= Life)
            {
                gameObject.SetActive(false);
                pool.Push(this);
                return;
            }
            Apply();
        }

        private void Apply()
        {
            float r = radius;
            float t = age;
            // Nube: se infla con rebote (0.16 s), luego se encoge hacia el centro (sin separarse en bolitas), sube
            // un poco y al final se desvanece.
            float grow = t < 0.16f ? BackOut(t / 0.16f) : 1f;
            float vanish = t < 0.2f ? 0f : Mathf.SmoothStep(0f, 1f, (t - 0.2f) / (Life - 0.2f));
            float spread = Mathf.Lerp(0.28f, 0.62f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.3f), 2f)) * (1f - 0.65f * vanish);
            float alpha = 1f - Mathf.Clamp01((t - (Life - 0.14f)) / 0.14f);
            Color f = Color.Lerp(light, smoke, Mathf.Clamp01((t - 0.12f) / 0.35f));
            Color ink = Ink; ink.a = alpha;
            for (int i = 0; i < Puffs; i++)
            {
                float d = size[i] * r * cloud * grow * (1f - 0.8f * vanish);
                Vector2 p = dir[i] * (r * cloud * spread * reach[i]) + Vector2.up * (0.55f * t * r);
                bool on = d > 0.01f && alpha > 0.01f;
                line[i].enabled = fill[i].enabled = on;
                if (!on) continue;
                line[i].transform.localPosition = p;
                fill[i].transform.localPosition = p;
                line[i].transform.localScale = Vector3.one * (d + 0.16f * (1f - 0.5f * vanish));   // contorno de ~8 px
                fill[i].transform.localScale = Vector3.one * d;
                Color fc = i == 0 ? Color.Lerp(Color.white, f, 0.35f + 0.65f * Mathf.Clamp01(t / 0.25f)) : f;
                fc.a = alpha;
                fill[i].color = fc;
                line[i].color = ink;
            }
            // Centro blanco que se apaga rápido.
            float coreK = Mathf.Clamp01(t / 0.14f);
            core.enabled = coreK < 1f;
            core.transform.localScale = Vector3.one * (r * cloud * 0.9f * (1f - coreK));
            core.color = new Color(1f, 0.98f, 0.9f, 1f);
            // Destello.
            float flashK = Mathf.Clamp01(t / 0.1f);
            flash.enabled = flashK < 1f;
            flash.transform.localScale = Vector3.one * (r * 2.5f * (0.7f + 0.3f * flashK));
            Color fl = Color.Lerp(Color.white, color, flashK); fl.a = 0.9f * (1f - flashK);
            flash.color = fl;
            // Ondas: el aro llega justo hasta el radio del daño (el sprite Ring tiene su aro a 0.43 unidades).
            SetRing(ring, rings >= 1, t, 0f, 1f);
            SetRing(ring2, rings >= 2, t, 0.09f, 1.18f);
        }

        private void SetRing(SpriteRenderer rr, bool on, float t, float delay, float reach)
        {
            float k = Mathf.Clamp01((t - delay) / 0.3f);
            rr.enabled = on && t >= delay && k < 1f;
            if (!rr.enabled) return;
            float e = 1f - (1f - k) * (1f - k);
            rr.transform.localScale = Vector3.one * (radius * reach / 0.43f * Mathf.Lerp(0.35f, 1f, e));
            Color c = Color.Lerp(Color.white, color, 0.35f); c.a = 1f - k;
            rr.color = c;
        }

        private static float BackOut(float x)
        {
            const float s = 1.9f;
            x -= 1f;
            return x * x * ((s + 1f) * x + s) + 1f;
        }
    }
}
