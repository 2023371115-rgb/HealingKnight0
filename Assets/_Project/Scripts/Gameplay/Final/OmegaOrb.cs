using System;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using TMPro;
using UnityEngine;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>
    /// ORBE de una FÓRMULA (fase 4): el Homúnculo, al romperse, suelta la energía de las cuatro fórmulas que ganaste en
    /// cada sistema. Flota en un lugar peligroso; tócalo para llenar una cuarta parte de la FÓRMULA OMEGA.
    /// </summary>
    public class OmegaOrb : MonoBehaviour
    {
        private Action onCollect;
        private Color color;
        private Vector3 basePosition;
        private float age;
        private bool taken;
        private Transform visual;

        public static OmegaOrb Spawn(Vector2 at, Color color, string label, Action collected)
        {
            var go = new GameObject("OrbeFormula");
            go.transform.position = new Vector3(at.x, at.y, 0f);
            var o = go.AddComponent<OmegaOrb>();
            o.color = color;
            o.onCollect = collected;
            o.basePosition = go.transform.position;
            o.Build(label);
            return o;
        }

        private void Build(string label)
        {
            visual = new GameObject("Orbe").transform;
            visual.SetParent(transform, false);
            CodeSprites.Add(visual, CodeSprites.Glow, new Color(color.r, color.g, color.b, 0.55f), 30, Vector2.zero, Vector2.one * 2.6f, "Halo");
            CodeSprites.Add(visual, CodeSprites.Ring, new Color(1f, 1f, 1f, 0.8f), 31, Vector2.zero, Vector2.one * 1.15f, "Aro");
            CodeSprites.Add(visual, CodeSprites.Circle, new Color(0.15f, 0.05f, 0.15f), 32, Vector2.zero, Vector2.one * 0.86f, "Borde");
            CodeSprites.Add(visual, CodeSprites.Circle, color, 33, Vector2.zero, Vector2.one * 0.74f, "Formula");
            // Una cápsula adentro (la fórmula es un medicamento).
            CodeSprites.Add(visual, CodeSprites.Circle, Color.white, 34, new Vector2(-0.1f, 0f), new Vector2(0.22f, 0.22f), "CapsulaA");
            CodeSprites.Add(visual, CodeSprites.Circle, Color.Lerp(color, Color.white, 0.5f), 34, new Vector2(0.1f, 0f), new Vector2(0.22f, 0.22f), "CapsulaB");
            CodeSprites.Add(visual, CodeSprites.Square, Color.white, 34, Vector2.zero, new Vector2(0.2f, 0.22f), "CapsulaCuerpo");
            CodeSprites.Add(visual, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.7f), 35, new Vector2(-0.18f, 0.2f), Vector2.one * 0.16f, "Brillito");
            TextMeshPro t = WorldText.Create(transform, label, new Vector2(0f, 0.95f), new Vector2(3.2f, 0.5f), color, 36, null, 2.4f);
            t.fontStyle = FontStyles.Bold;
            t.outlineWidth = 0.2f;
            t.outlineColor = new Color32(25, 6, 20, 255);
            Sfx.Effect("Bomba_Ganada", 0.6f);
            ParticleFX.Sparkle(basePosition, color);
        }

        private void Update()
        {
            if (taken) return;
            float dt = Time.deltaTime;
            age += dt;
            transform.position = basePosition + new Vector3(0f, Mathf.Sin(age * 2.6f) * 0.18f, 0f);
            if (visual != null)
            {
                float pop = age < 0.25f ? Mathf.Lerp(0.2f, 1f, age / 0.25f) : 1f + Mathf.Sin(age * 6f) * 0.06f;
                visual.localScale = Vector3.one * pop;
                visual.Rotate(0f, 0f, 40f * dt);
            }
            if (Mathf.Repeat(age, 0.3f) < dt) ParticleFX.Play(ParticleFX.Kind.Sparkle, transform.position, color, 1);

            PlayerController player = FinalFX.AlivePlayer;
            if (player == null) return;
            if (Vector2.Distance(player.Position + Vector2.up * 0.9f, transform.position) > 1.05f) return;
            taken = true;
            ParticleFX.Explosion(transform.position, color);
            Sfx.Effect("Recoger_Capsula", 1f);
            Action cb = onCollect;
            Destroy(gameObject);
            cb?.Invoke();
        }
    }
}
