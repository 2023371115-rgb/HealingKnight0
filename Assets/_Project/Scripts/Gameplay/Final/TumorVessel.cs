using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>
    /// VASO SANGUÍNEO de la ANGIOGÉNESIS (fase 3): el Homúnculo se conecta a las paredes para robar sangre.
    ///  - Mientras está CONECTADO, el jefe se cura poco a poco (lo calcula el jefe con <see cref="Connected"/>).
    ///  - Tiene un NODO rojo que late: dispárale y el vaso se CORTA (se encoge y salpica).
    ///  - A los 20 s un vaso cortado VUELVE A CRECER (no basta con cortarlos y olvidarse).
    ///  - Si te quedas pegado al vaso te CHUPA vida y se la pasa al jefe.
    /// Es un tubo de figuras (curva de Bézier) que va del costado del jefe a la pared de la arena.
    /// </summary>
    public class TumorVessel : MonoBehaviour
    {
        private const int Segments = 16;
        private const float Thickness = 0.5f;
        private const float GrowTime = 1.4f;
        private const float RegrowDelay = 20f;
        private const float NodeT = 0.55f;

        private HomunculusBoss boss;
        private Vector2 bodyOffset, wall, bend;
        private EnemyData nodeData;
        private EffectivenessTable table;
        private readonly List<SpriteRenderer> outer = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> inner = new List<SpriteRenderer>();
        private EnemyHealth node;
        private Transform nodeVisual;
        private float grow, regrowTimer, drainTick, pulse;
        private bool connected, retracting;

        /// <summary>Conectado: ya creció y su nodo sigue vivo.</summary>
        public bool Connected => connected && !retracting;

        /// <summary>'bodyOffset' = dónde sale del jefe (respecto a sus pies); 'wallPoint' = dónde se pega a la pared; 'bendPoint' = hacia dónde se curva.</summary>
        public static TumorVessel Create(HomunculusBoss boss, Vector2 bodyOffset, Vector2 wallPoint, Vector2 bendPoint, EnemyData nodeData, EffectivenessTable table)
        {
            var go = new GameObject("VasoSanguineo");
            var v = go.AddComponent<TumorVessel>();
            v.boss = boss;
            v.bodyOffset = bodyOffset;
            v.wall = wallPoint;
            v.bend = bendPoint;
            v.nodeData = nodeData;
            v.table = table;
            v.Build();
            return v;
        }

        private Vector2 BodyPoint => boss != null ? (Vector2)boss.transform.position + bodyOffset : wall;

        /// <summary>Punto de la curva (t = 0 en el jefe, 1 en la pared).</summary>
        private Vector2 Point(float t)
        {
            Vector2 a = BodyPoint, c = bend, b = wall;
            float u = 1f - t;
            return u * u * a + 2f * u * t * c + t * t * b;
        }

        private void Build()
        {
            for (int i = 0; i < Segments; i++)
            {
                outer.Add(CodeSprites.Add(transform, CodeSprites.Circle, new Color(0.3f, 0.02f, 0.06f), 3, Vector2.zero, Vector2.one * (Thickness + 0.14f), "Pared"));
                inner.Add(CodeSprites.Add(transform, CodeSprites.Circle, FinalFX.Blood, 4, Vector2.zero, Vector2.one * Thickness, "Sangre"));
            }
            grow = 0f;
            connected = false;
            BossSfx.At(HomunculusBoss.Bank, "Vaso_Crece", wall, 0.7f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            pulse += dt;

            if (retracting)
            {
                grow -= dt / 0.5f;
                if (grow <= 0f) { Destroy(gameObject); return; }
            }
            else if (!connected)
            {
                if (regrowTimer > 0f)
                {
                    regrowTimer -= dt;
                    if (regrowTimer <= 0f) { grow = 0f; BossSfx.At(HomunculusBoss.Bank, "Vaso_Crece", wall, 0.65f, 1.08f); }
                }
                else
                {
                    grow = Mathf.Min(1f, grow + dt / GrowTime);
                    if (grow >= 1f) Connect();
                }
            }
            Draw();
            if (Connected) Drain(dt);
        }

        private void Connect()
        {
            connected = true;
            // El nodo: una bola roja que late. Al morir, el vaso se corta.
            var go = new GameObject("NodoVaso");
            go.transform.SetParent(transform, false);
            go.transform.position = Point(NodeT);
            node = go.AddComponent<EnemyHealth>();
            node.Configure(nodeData, table);
            go.AddComponent<Hurtbox>().SetBox(Vector2.zero, new Vector2(0.95f, 0.95f));
            nodeVisual = new GameObject("Bulbo").transform;
            nodeVisual.SetParent(go.transform, false);
            CodeSprites.Add(nodeVisual, CodeSprites.Glow, new Color(1f, 0.3f, 0.3f, 0.55f), 4, Vector2.zero, Vector2.one * 1.9f, "Brillo");
            CodeSprites.Add(nodeVisual, CodeSprites.Circle, new Color(0.3f, 0.02f, 0.06f), 5, Vector2.zero, Vector2.one * 0.95f, "Borde");
            SpriteRenderer bulb = CodeSprites.Add(nodeVisual, CodeSprites.Circle, new Color(1f, 0.32f, 0.36f), 6, Vector2.zero, Vector2.one * 0.8f, "Nodo");
            CodeSprites.Add(nodeVisual, CodeSprites.Circle, new Color(1f, 0.85f, 0.85f, 0.7f), 7, new Vector2(-0.14f, 0.15f), Vector2.one * 0.22f, "Brillito");
            node.SetFlashRenderers(bulb);
            node.Died += OnNodeCut;
        }

        private void OnNodeCut(EnemyHealth _)
        {
            Vector2 at = Point(NodeT);
            connected = false;
            regrowTimer = RegrowDelay;
            grow = 0f;
            node = null;
            ParticleFX.Play(ParticleFX.Kind.Explosion, at, FinalFX.Blood, 26);
            BossSfx.At(HomunculusBoss.Bank, "Vaso_Corta", at);
            FloatingText.Spawn(at + Vector2.up * 0.8f, "¡VASO CORTADO!", new Color(1f, 0.55f, 0.55f), 0.75f);
            if (boss != null) boss.OnVesselCut();
        }

        /// <summary>El jefe se acabó la fase: el vaso se encoge y desaparece (el nodo también).</summary>
        public void Retract()
        {
            if (retracting) return;
            retracting = true;
            if (node != null) { node.Died -= OnNodeCut; Destroy(node.gameObject); node = null; }
            if (grow <= 0f) grow = 0.01f;
        }

        private void Draw()
        {
            float wave = pulse * 1.6f;
            for (int i = 0; i < Segments; i++)
            {
                // Crece desde la PARED hacia el jefe (el tumor "jala" vasos nuevos hacia él).
                float t = (i + 0.5f) / Segments;
                bool visible = 1f - t <= grow;
                Vector2 p = Point(t);
                float bulge = 1f + Mathf.Max(0f, Mathf.Sin((t + wave) * Mathf.PI * 3f)) * 0.18f;   // la sangre viaja al jefe
                SpriteRenderer o = outer[i], n = inner[i];
                o.enabled = n.enabled = visible;
                if (!visible) continue;
                o.transform.position = n.transform.position = new Vector3(p.x, p.y, 0f);
                o.transform.localScale = Vector3.one * (Thickness + 0.14f) * bulge;
                n.transform.localScale = Vector3.one * Thickness * bulge;
            }
            if (node != null)
            {
                node.transform.position = Point(NodeT);
                if (nodeVisual != null) nodeVisual.localScale = Vector3.one * (1f + Mathf.Sin(pulse * 7f) * 0.1f);
            }
        }

        /// <summary>ROBO DE SANGRE: si tu cuerpo toca el vaso, pierdes vida y el jefe la gana.</summary>
        private void Drain(float dt)
        {
            if (drainTick > 0f) { drainTick -= dt; return; }
            PlayerController player = FinalFX.AlivePlayer;
            Hurtbox box = FinalFX.PlayerBox(player);
            if (box == null || !box.IsAlive) return;
            for (int i = 0; i < Segments; i += 2)
            {
                Vector2 p = Point((i + 0.5f) / Segments);
                if (!box.OverlapsCircle(p, Thickness * 0.5f)) continue;
                drainTick = 0.25f;
                DamageInfo info = DamageInfo.Create(2.5f, DamageKind.Environment, Team.Enemy, p);
                info.blockable = false;
                player.Health.ApplyDamage(info);
                if (boss != null) boss.HealCapped(4f);
                ParticleFX.Play(ParticleFX.Kind.Hurt, p, FinalFX.Blood, 4);
                if (boss != null) boss.ExplainVesselDrain();
                return;
            }
        }

        private void OnDestroy()
        {
            if (node != null) node.Died -= OnNodeCut;
        }
    }
}
