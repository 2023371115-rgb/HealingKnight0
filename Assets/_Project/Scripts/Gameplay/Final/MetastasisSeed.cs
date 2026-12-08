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
    /// SEMILLA DE METÁSTASIS: el pedazo de Homúnculo que viajó a otro órgano. Revientala y la sala queda limpia.
    /// Opciones (las pone la sala): que flote (los nódulos de la arteria), que escupa células, que suelte clones
    /// cazadores, o que esté ACORAZADA y solo le pegues cuando un anticuerpo la MARQUE (amígdalas).
    /// No le hace nada el ambiente (la tos, el ácido): hay que dispararle.
    /// </summary>
    public class MetastasisSeed : MonoBehaviour
    {
        private EnemyHealth health;
        private Transform visual;
        private SpriteRenderer glow, shell;
        private float size = 1.4f, t, bob, bobSpeed = 1.6f, shootEvery, shootTimer, spawnEvery, spawnTimer, floorY;
        private bool needsMark, aimAtShip;
        private int maxMinions;
        private EnemyHealth minionPrefab;
        private Vector3 basePos;
        private Color accent = FinalFX.Nucleus;
        private readonly List<EnemyHealth> minions = new List<EnemyHealth>();

        public EnemyHealth Health => health;
        public bool IsDead => health == null || !health.IsAlive;

        /// <summary>Crea una semilla con los pies (o el centro, si flota) en 'pos'.</summary>
        public static MetastasisSeed Create(Vector2 pos, EnemyData data, EffectivenessTable table, float size, Color accent)
        {
            var go = new GameObject("SemillaMetastasis");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            EnemyHealth h = go.AddComponent<EnemyHealth>();
            h.Configure(data, table);
            go.AddComponent<Hurtbox>().SetBox(new Vector2(0f, size * 0.5f), Vector2.one * size * 0.9f);
            var s = go.AddComponent<MetastasisSeed>();
            s.health = h;
            s.size = size;
            s.accent = accent;
            s.basePos = go.transform.position;
            s.Build();
            h.DamageScale = info => info.kind == DamageKind.Environment ? 0f : 1f;
            h.Died += s.OnDied;
            return s;
        }

        public MetastasisSeed Floating(float amplitude, float speed) { bob = amplitude; bobSpeed = speed; return this; }
        public MetastasisSeed Shooting(float every, float floor, bool atShip = false) { shootEvery = every; shootTimer = every * 0.6f; floorY = floor; aimAtShip = atShip; return this; }
        public MetastasisSeed Armored() { needsMark = true; return this; }

        public MetastasisSeed Spawning(EnemyHealth prefab, float every, int max, float floor)
        {
            minionPrefab = prefab; spawnEvery = every; spawnTimer = every * 0.5f; maxMinions = max; floorY = floor;
            return this;
        }

        private void Build()
        {
            visual = new GameObject("Semilla").transform;
            visual.SetParent(transform, false);
            visual.localPosition = new Vector3(0f, size * 0.5f, 0f);
            glow = CodeSprites.Add(visual, CodeSprites.Glow, new Color(accent.r, accent.g, accent.b, 0.5f), 4, Vector2.zero, Vector2.one * size * 2.4f, "Brillo");
            CodeSprites.Add(visual, CodeSprites.Circle, FinalFX.Outline, 5, Vector2.zero, Vector2.one * (size + 0.12f), "Borde");
            SpriteRenderer flesh = CodeSprites.Add(visual, CodeSprites.Circle, FinalFX.Flesh, 6, Vector2.zero, Vector2.one * size, "Carne");
            // Bultitos de células alrededor.
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f + 0.4f;
                Vector2 p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * size * 0.42f;
                CodeSprites.Add(visual, CodeSprites.Circle, FinalFX.Outline, 5, p, Vector2.one * size * 0.36f, "BultoBorde");
                CodeSprites.Add(visual, CodeSprites.Circle, Color.Lerp(FinalFX.Flesh, Color.white, 0.12f), 6, p, Vector2.one * size * 0.3f, "Bulto");
            }
            CodeSprites.Add(visual, CodeSprites.Circle, FinalFX.Outline, 7, new Vector2(0f, size * 0.08f), Vector2.one * size * 0.5f, "NucleoBorde");
            CodeSprites.Add(visual, CodeSprites.Circle, FinalFX.Nucleus, 8, new Vector2(0f, size * 0.08f), Vector2.one * size * 0.42f, "Nucleo");
            CodeSprites.Add(visual, CodeSprites.Circle, new Color(1f, 0.9f, 1f, 0.7f), 9, new Vector2(-size * 0.08f, size * 0.17f), Vector2.one * size * 0.12f, "Brillito");
            // Ojitos enojados.
            for (int s = -1; s <= 1; s += 2)
            {
                CodeSprites.Add(visual, CodeSprites.Circle, Color.white, 9, new Vector2(s * size * 0.2f, -size * 0.16f), Vector2.one * size * 0.17f, "Ojo");
                CodeSprites.Add(visual, CodeSprites.Circle, FinalFX.Outline, 10, new Vector2(s * size * 0.19f, -size * 0.17f), Vector2.one * size * 0.08f, "Pupila");
            }
            shell = CodeSprites.Add(visual, CodeSprites.Ring, new Color(0.85f, 0.88f, 0.95f, 0f), 11, Vector2.zero, Vector2.one * size * 1.35f, "Coraza");
            health.SetFlashRenderers(flesh);
        }

        private void Update()
        {
            if (IsDead) return;
            float dt = Time.deltaTime;
            t += dt;
            if (bob > 0f) transform.position = basePos + new Vector3(0f, Mathf.Sin(t * bobSpeed) * bob, 0f);
            float beat = 1f + Mathf.Max(0f, Mathf.Sin(t * 4f)) * 0.07f;
            visual.localScale = new Vector3(beat, 2f - beat, 1f);
            if (glow != null) glow.color = new Color(accent.r, accent.g, accent.b, 0.35f + Mathf.Sin(t * 3f) * 0.15f);

            if (needsMark)
            {
                // ACORAZADA: rebota todo hasta que un anticuerpo la marque.
                health.Shelled = !health.IsMarked;
                Color c = shell.color;
                c.a = Mathf.MoveTowards(c.a, health.Shelled ? 0.85f : 0f, dt * 4f);
                shell.color = c;
            }
            Shoot(dt);
            Spawn(dt);
        }

        private void Shoot(float dt)
        {
            if (shootEvery <= 0f) return;
            shootTimer -= dt;
            if (shootTimer > 0f) return;
            PlayerController p = FinalFX.AlivePlayer;
            Vector2 from = visual.position;
            if (p == null || Vector2.Distance(p.Position, from) > 13f) { shootTimer = 0.5f; return; }
            shootTimer = shootEvery;
            Vector2 target = p.Position + Vector2.up * (aimAtShip ? 0.6f : 0.9f);
            Vector2 dir = (target - from).normalized;
            CellSpit.Launch(from + dir * size * 0.5f, dir * (aimAtShip ? 7f : 6f), 0f, 0, 8f, floorY, Color.Lerp(FinalFX.Flesh, accent, 0.3f), 0.28f);
            ParticleFX.Play(ParticleFX.Kind.Burst, from, FinalFX.Flesh, 6);
            Sfx.EffectAt("Moco_Dispara", from, 0.4f);
        }

        private void Spawn(float dt)
        {
            if (minionPrefab == null || spawnEvery <= 0f) return;
            minions.RemoveAll(m => m == null || !m.IsAlive);
            spawnTimer -= dt;
            if (spawnTimer > 0f || minions.Count >= maxMinions) return;
            spawnTimer = spawnEvery;
            Vector2 at = (Vector2)transform.position + new Vector2(Random.value < 0.5f ? -size : size, 0f);
            EnemyHealth e = Instantiate(minionPrefab, new Vector3(at.x, floorY, 0f), Quaternion.identity);
            HomunculusClone c = e.GetComponent<HomunculusClone>();
            if (c != null) c.Hunt(floorY, 1.25f);
            minions.Add(e);
            ParticleFX.Play(ParticleFX.Kind.Burst, at + Vector2.up * 0.4f, FinalFX.Flesh, 8);
        }

        private void OnDied(EnemyHealth _)
        {
            Vector2 at = visual != null ? (Vector2)visual.position : (Vector2)transform.position;
            ParticleFX.Explosion(at, accent);
            ParticleFX.Explosion(at, FinalFX.Nucleus);
            Sfx.EffectAt("Bomba_Explota", at, 0.7f);
            FinalFX.Shake(0.25f, 0.25f);
            foreach (EnemyHealth m in minions) if (m != null) m.Kill();
            minions.Clear();
        }

        private void OnDestroy()
        {
            foreach (EnemyHealth m in minions) if (m != null) Destroy(m.gameObject);
        }
    }
}
