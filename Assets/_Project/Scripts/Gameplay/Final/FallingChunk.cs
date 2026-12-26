using System.Collections.Generic;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using UnityEngine;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>
    /// PEDAZO que se cae del techo (fase 4: el Homúnculo se desmorona y todo tiembla). Primero aparece su SOMBRA en el
    /// piso y crece (aviso); luego el trozo cae rapidísimo y revienta. Muévete de la sombra.
    /// </summary>
    public class FallingChunk : MonoBehaviour
    {
        private static readonly List<FallingChunk> all = new List<FallingChunk>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => all.Clear();

        public static void ClearAll()
        {
            for (int i = all.Count - 1; i >= 0; i--)
                if (all[i] != null) Destroy(all[i].gameObject);
            all.Clear();
        }

        private float floorY, topY, warn, damage, timer;
        private bool falling;
        private SpriteRenderer shadow;
        private Transform rock;

        public static FallingChunk Spawn(float x, float floorY, float topY, float warnTime, float damage)
        {
            var go = new GameObject("PedazoQueCae");
            go.transform.position = new Vector3(x, floorY, 0f);
            var c = go.AddComponent<FallingChunk>();
            c.floorY = floorY;
            c.topY = topY;
            c.warn = c.timer = Mathf.Max(0.3f, warnTime);
            c.damage = damage;
            c.Build();
            return c;
        }

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        private void Build()
        {
            shadow = CodeSprites.Add(transform, CodeSprites.Circle, new Color(0.05f, 0f, 0.05f, 0.5f), 1, new Vector2(0f, 0.05f), new Vector2(0.2f, 0.12f), "Sombra");
            rock = new GameObject("Trozo").transform;
            rock.SetParent(transform, false);
            rock.localPosition = new Vector3(0f, topY - floorY, 0f);
            CodeSprites.Add(rock, CodeSprites.Circle, FinalFX.Outline, 40, Vector2.zero, new Vector2(1.25f, 1.05f), "Borde");
            CodeSprites.Add(rock, CodeSprites.Circle, new Color(0.62f, 0.33f, 0.38f), 41, Vector2.zero, new Vector2(1.1f, 0.9f), "Carne");
            CodeSprites.Add(rock, CodeSprites.Circle, FinalFX.Necrosis, 42, new Vector2(0.18f, -0.12f), new Vector2(0.45f, 0.35f), "Mancha");
            CodeSprites.Add(rock, CodeSprites.Circle, new Color(1f, 0.8f, 0.85f, 0.5f), 43, new Vector2(-0.22f, 0.2f), new Vector2(0.28f, 0.16f), "Brillo");
            rock.gameObject.SetActive(false);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!falling)
            {
                timer -= dt;
                float k = 1f - Mathf.Clamp01(timer / warn);
                shadow.transform.localScale = new Vector3(Mathf.Lerp(0.3f, 1.6f, k), Mathf.Lerp(0.15f, 0.42f, k), 1f);
                shadow.color = new Color(0.05f, 0f, 0.05f, 0.3f + k * 0.45f + Mathf.Sin(Time.time * 25f) * 0.08f * k);
                if (timer <= 0f)
                {
                    falling = true;
                    rock.gameObject.SetActive(true);
                }
                return;
            }
            Vector3 p = rock.localPosition;
            p.y -= 26f * dt;
            rock.localPosition = p;
            rock.Rotate(0f, 0f, 400f * dt);
            if (p.y > 0.5f) return;
            Vector2 at = new Vector2(transform.position.x, floorY + 0.6f);
            FinalFX.HitPlayerCircle(at, 0.95f, damage, 7f);
            ParticleFX.Play(ParticleFX.Kind.Burst, at, new Color(0.62f, 0.33f, 0.38f), 16);
            BossSfx.At(HomunculusBoss.Bank, "Pedazo_Cae", at, 0.8f);
            FinalFX.Shake(0.12f, 0.12f);
            Destroy(gameObject);
        }
    }
}
