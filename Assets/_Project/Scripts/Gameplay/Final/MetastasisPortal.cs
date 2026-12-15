using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using TMPro;
using UnityEngine;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>
    /// PORTAL DE METÁSTASIS en la arena: un aro de carne que gira, con el nombre del órgano adonde viajó la semilla.
    /// Camina hacia él para entrar (lo maneja <see cref="HomunculusFight"/>). Al limpiar la sala, se cierra.
    /// </summary>
    public class MetastasisPortal : MonoBehaviour
    {
        private const float Radius = 1.15f;
        private MetastasisRoom room;
        private HomunculusFight fight;
        private Transform ring, swirlA, swirlB;
        private TextMeshPro label;
        private float age, closing = -1f;
        private bool locked;

        public MetastasisRoom Room => room;
        private Vector2 Center => (Vector2)transform.position + Vector2.up * 1.35f;

        public static MetastasisPortal Create(Vector2 floorPoint, MetastasisRoom room, HomunculusFight fight)
        {
            var go = new GameObject("PortalMetastasis_" + room.Title);
            go.transform.position = new Vector3(floorPoint.x, floorPoint.y, 0f);
            var p = go.AddComponent<MetastasisPortal>();
            p.room = room;
            p.fight = fight;
            p.Build();
            return p;
        }

        private void Build()
        {
            Color c = room.Accent;
            ring = new GameObject("Aro").transform;
            ring.SetParent(transform, false);
            ring.localPosition = new Vector3(0f, 1.35f, 0f);
            CodeSprites.Add(ring, CodeSprites.Glow, new Color(c.r, c.g, c.b, 0.55f), 2, Vector2.zero, new Vector2(3.6f, 3.9f), "Halo");
            CodeSprites.Add(ring, CodeSprites.Circle, FinalFX.Outline, 3, Vector2.zero, new Vector2(2.45f, 2.75f), "Borde");
            CodeSprites.Add(ring, CodeSprites.Circle, FinalFX.FleshDark, 3, Vector2.zero, new Vector2(2.25f, 2.55f), "Carne");
            CodeSprites.Add(ring, CodeSprites.Circle, new Color(0.08f, 0.01f, 0.08f), 3, Vector2.zero, new Vector2(1.7f, 2f), "Hueco");
            swirlA = CodeSprites.Add(ring, CodeSprites.Ring, new Color(c.r, c.g, c.b, 0.9f), 3, Vector2.zero, new Vector2(1.5f, 1.8f), "RemolinoA").transform;
            swirlB = CodeSprites.Add(ring, CodeSprites.Ring, new Color(1f, 1f, 1f, 0.5f), 3, Vector2.zero, new Vector2(0.9f, 1.1f), "RemolinoB").transform;
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2f / 7f;
                Vector2 p = new Vector2(Mathf.Cos(a) * 1.17f, Mathf.Sin(a) * 1.32f);
                CodeSprites.Add(ring, CodeSprites.Circle, Color.Lerp(FinalFX.Flesh, FinalFX.FleshDark, 0.3f), 3, p, Vector2.one * 0.42f, "Bulto");
            }
            label = WorldText.Create(transform, room.Title, new Vector2(0f, 3.25f), new Vector2(3.6f, 0.6f), Color.Lerp(c, Color.white, 0.45f), 4, null, 2.8f);
            label.fontStyle = FontStyles.Bold;
            label.outlineWidth = 0.22f;
            label.outlineColor = new Color32(25, 6, 20, 255);
            transform.localScale = Vector3.one * 0.05f;
            Sfx.EffectAt("Quiste_Sale", transform.position, 0.8f);
            ParticleFX.Explosion(Center, c);
        }

        /// <summary>Que nadie entre mientras hay un fundido (o ya se usó).</summary>
        public void SetLocked(bool value) => locked = value;

        public void Close()
        {
            if (closing >= 0f) return;
            closing = 0f;
            locked = true;
            ParticleFX.Explosion(Center, room.Accent);
            Sfx.EffectAt("Quiste_Entra", transform.position, 0.7f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (closing >= 0f)
            {
                closing += dt;
                transform.localScale = Vector3.one * Mathf.Max(0.01f, 1f - closing / 0.5f);
                if (closing >= 0.5f) Destroy(gameObject);
                return;
            }
            float grow = Mathf.Clamp01(age / 0.6f);
            float wob = 1f + Mathf.Sin(age * 4f) * 0.04f;
            transform.localScale = Vector3.one * Mathf.SmoothStep(0.05f, 1f, grow) * wob;
            if (swirlA != null) swirlA.Rotate(0f, 0f, 160f * dt);
            if (swirlB != null) swirlB.Rotate(0f, 0f, -230f * dt);
            if (label != null) label.transform.localPosition = new Vector3(0f, 3.25f + Mathf.Sin(age * 3f) * 0.08f, 0f);

            if (locked || grow < 1f || fight == null) return;
            PlayerController p = FinalFX.AlivePlayer;
            if (p == null) return;
            if (Vector2.Distance(p.Position + Vector2.up * 0.9f, Center) > Radius) return;
            locked = true;
            fight.EnterRoom(this);
        }
    }
}
