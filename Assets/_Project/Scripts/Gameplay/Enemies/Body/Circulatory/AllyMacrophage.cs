using System;
using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Level;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// MACRÓFAGO ALIADO (bazo): célula de tu sistema inmune que se come lo que no debe estar ahí. La Leishmania se
    /// esconde ADENTRO de ellos.
    ///  - Sano: tus disparos lo atraviesan (equipo neutral).
    ///  - Infectado: tiene un INDICADOR (puntitos verdes adentro y un brillo; a veces muy sutil) y tus disparos SÍ le
    ///    pegan: es tu aliado, no le dispares. Si muere, se pierde y la Leishmania sale.
    ///  - Los enemigos no le hacen daño (la Leishmania vive adentro sin dañarlo).
    /// </summary>
    public class AllyMacrophage : MonoBehaviour, IDamageable
    {
        public static readonly List<AllyMacrophage> All = new List<AllyMacrophage>();

        [SerializeField] private float maxHealth = 40f;
        [SerializeField] private float wander = 1.8f;
        private float hp, age, flash, homeX, bulge;
        private bool infected, subtle;
        private Transform art;
        private SpriteRenderer body;
        private readonly List<SpriteRenderer> parasites = new List<SpriteRenderer>();
        private SpriteRenderer glow;

        public Team Team => infected ? Team.Enemy : Team.Neutral;
        public bool IsAlive => hp > 0f;
        public bool Infected => infected;
        public float Health01 => maxHealth > 0f ? hp / maxHealth : 0f;
        public float DamageTakenFromPlayer { get; private set; }

        public event Action<AllyMacrophage> Hurt;
        public event Action<AllyMacrophage> Died;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        public static AllyMacrophage Spawn(Vector2 at, float health = 40f)
        {
            var go = new GameObject("MacrofagoAliado");
            go.transform.position = at;
            AllyMacrophage m = go.AddComponent<AllyMacrophage>();
            m.maxHealth = Mathf.Max(1f, health);
            m.hp = m.maxHealth;
            m.homeX = at.x;
            m.BuildArt();
            Hurtbox box = go.AddComponent<Hurtbox>();
            box.SetBox(new Vector2(0f, 0.8f), new Vector2(1.5f, 1.5f));
            return m;
        }

        private void Awake()
        {
            if (hp <= 0f) hp = maxHealth;
        }

        /// <summary>Colocado desde un prefab (SceneSetup): se arma solo al empezar.</summary>
        private void Start()
        {
            if (art != null) return;
            hp = maxHealth;
            homeX = transform.position.x;
            BuildArt();
            Hurtbox box = GetComponent<Hurtbox>();
            if (box == null) box = gameObject.AddComponent<Hurtbox>();
            box.SetBox(new Vector2(0f, 0.8f), new Vector2(1.5f, 1.5f));
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        private void BuildArt()
        {
            art = new GameObject("Dibujo").transform;
            art.SetParent(transform, false);
            art.localPosition = new Vector3(0f, 0.8f, 0f);
            Color c = new Color(0.55f, 0.75f, 1f);
            glow = CodeSprites.Add(art, CodeSprites.Glow, new Color(0.45f, 1f, 0.45f, 0f), 6, Vector2.zero, Vector2.one * 2.4f, "Infeccion");
            CodeSprites.Add(art, CodeSprites.Circle, Color.Lerp(c, Color.black, 0.5f), 7, Vector2.zero, new Vector2(1.7f, 1.5f), "Contorno");
            body = CodeSprites.Add(art, CodeSprites.Circle, c, 8, Vector2.zero, new Vector2(1.55f, 1.35f), "Citoplasma");
            for (int i = 0; i < 4; i++)   // seudópodos
            {
                float a = i * Mathf.PI / 2f + 0.4f;
                CodeSprites.Add(art, CodeSprites.Circle, c, 7, new Vector2(Mathf.Cos(a) * 0.75f, Mathf.Sin(a) * 0.6f), new Vector2(0.55f, 0.4f), "Seudopodo" + i);
            }
            CodeSprites.Add(art, CodeSprites.Circle, new Color(0.35f, 0.45f, 0.8f), 9, new Vector2(-0.25f, -0.1f), new Vector2(0.55f, 0.45f), "Nucleo");
            CodeSprites.Add(art, CodeSprites.Circle, Color.white, 10, new Vector2(0.35f, 0.25f), Vector2.one * 0.3f, "Ojo");
            CodeSprites.Add(art, CodeSprites.Circle, Color.black, 11, new Vector2(0.38f, 0.23f), Vector2.one * 0.13f, "Pupila");
            for (int i = 0; i < 4; i++)
                parasites.Add(CodeSprites.Add(art, CodeSprites.Circle, new Color(0.35f, 0.85f, 0.35f), 10,
                    new Vector2(-0.3f + i * 0.22f, 0.25f - (i % 2) * 0.35f), new Vector2(0.18f, 0.12f), "Amastigote" + i));
            SetInfected(infected, subtle);   // respeta si ya lo infectaron antes de armarse
        }

        /// <summary>Infectado o sano. 'subtleIndicator' = indicador apenas visible (parece aliado sano).</summary>
        public void SetInfected(bool value, bool subtleIndicator)
        {
            infected = value;
            subtle = subtleIndicator;
            foreach (SpriteRenderer p in parasites) if (p != null) p.enabled = value;
        }

        /// <summary>Aviso de que la Leishmania va a salir (se abulta).</summary>
        public void Bulge(float amount) => bulge = Mathf.Clamp01(amount);

        public HitResult ApplyDamage(DamageInfo info)
        {
            // Solo tus disparos le pegan (cuando está infectado y lo tomas por enemigo); los enemigos nunca lo dañan.
            if (!IsAlive || info.sourceTeam != Team.Player || !infected) return HitResult.Ignored;
            float amount = Mathf.Max(1f, info.amount * 0.6f);
            hp -= amount;
            DamageTakenFromPlayer += amount;
            flash = 0.12f;
            Hurt?.Invoke(this);
            if (hp <= 0f)
            {
                hp = 0f;
                ParticleFX.Burst(transform.position + Vector3.up * 0.8f, new Color(0.55f, 0.75f, 1f), 1.2f);
                Sfx.EffectAt("Escudo_Rompe", transform.position, 0.5f);
                Died?.Invoke(this);
                Destroy(gameObject);
                return new HitResult { outcome = HitOutcome.Killed, effectiveness = Effectiveness.Effective, damageDealt = amount };
            }
            return new HitResult { outcome = HitOutcome.Damaged, effectiveness = Effectiveness.Effective, damageDealt = amount };
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            // Pasea despacio cerca de su lugar.
            float x = homeX + Mathf.Sin(age * 0.45f + homeX) * wander;
            transform.position = new Vector3(Mathf.MoveTowards(transform.position.x, x, dt * 0.8f), transform.position.y, 0f);
            if (art != null)
            {
                float k = 1f + Mathf.Sin(age * 2.2f) * 0.04f + bulge * 0.18f;
                art.localScale = new Vector3(k + Mathf.Sin(age * 30f) * bulge * 0.05f, 1f / Mathf.Sqrt(k), 1f);
            }
            if (glow != null)
            {
                float a = infected ? (subtle ? 0.08f : 0.3f) * (0.7f + 0.3f * Mathf.Sin(age * 3f)) : 0f;
                glow.color = new Color(0.45f, 1f, 0.45f, a);
            }
            if (body != null)
            {
                if (flash > 0f) { flash -= dt; body.color = new Color(1f, 0.4f, 0.4f); }
                else body.color = new Color(0.55f, 0.75f, 1f);
            }
        }
    }
}
