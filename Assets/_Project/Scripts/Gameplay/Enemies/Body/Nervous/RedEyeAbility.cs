using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Enemies.Rules;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// N-06 ADENOVIRUS DEL OJO ROJO (élite del Ojo). La conjuntivitis por adenovirus pone el ojo rojo, llorón e
    /// irritado; es MUY contagiosa (manos, toallas) y casi siempre se quita sola.
    ///  - La pantalla se va ENROJECIENDO por partes (ScreenVeil) y sus disparos la irritan más.
    ///  - Ataques: irritación ocular, lluvia de lágrimas, REFLEJOS FALSOS de Knight y COPIAS falsas de sí mismo.
    ///  - Las LÁGRIMAS ARTIFICIALES limpian la vista un rato (quitan el rojo y las ilusiones): ese es el momento de
    ///    atacar (recibe más daño mientras ves bien). NO curan la infección.
    /// </summary>
    public class RedEyeAbility : EliteAbility
    {
        private enum Attack { Irritacion, Lagrimas, Reflejos, Copias }

        [SerializeField] private float rednessPerSecond = 0.025f;
        [SerializeField] private float rednessPerHit = 0.25f;
        [SerializeField] private float maxRedness = 0.85f;
        [SerializeField] private float clearVisionBonus = 1.5f;
        [SerializeField] private float tearsEvery = 12f;

        private ScreenVeil veil;
        private AttackScheduler scheduler;
        private Attack? pending;
        private float attackTime, tearsTimer = 5f, clearUntil;
        private readonly List<GameObject> illusions = new List<GameObject>();
        private TreatmentPickup tears;

        public float Redness => veil != null ? veil.Target : 0f;
        public bool VisionClear => Time.time < clearUntil;
        public int IllusionsAlive { get { illusions.RemoveAll(i => i == null); return illusions.Count; } }
        public override string StateName => (pending.HasValue ? "Ataque:" + pending.Value : "Flota") + (VisionClear ? " (vista limpia)" : "");

        private static readonly Color Red = new Color(0.95f, 0.18f, 0.22f);
        private static readonly Color Tear = new Color(0.6f, 0.85f, 1f);

        public override void Begin()
        {
            scheduler = NewScheduler(1.5f);
            scheduler.Add((int)Attack.Irritacion, 1.3f, AttackCooldown("irritacion", 3f));
            scheduler.Add((int)Attack.Lagrimas, 1f, AttackCooldown("lagrimas", 5f));
            scheduler.Add((int)Attack.Reflejos, 0.7f, AttackCooldown("reflejos", 11f), () => IllusionsAlive < 4);
            scheduler.Add((int)Attack.Copias, 0.7f, AttackCooldown("copias", 11f), () => IllusionsAlive < 4);
            TreatmentPickup.Taken += OnTreatment;
        }

        public override float DamageScale(DamageInfo info) => VisionClear ? clearVisionBonus : 1f;

        public override void Tick(float dt)
        {
            if (!Alive) return;
            if (veil == null) veil = ScreenVeil.Ensure(Red);
            if (!VisionClear && veil.Target < maxRedness) veil.SetTarget(Mathf.Min(maxRedness, veil.Target + rednessPerSecond * dt));
            TearsSupply(dt);
            Meters.SetIcon("vista", VisionClear, Tear, "O");
            Meters.SetBar("rojo", veil.Target / maxRedness, Red, veil.Target > 0.05f);
            if (pending.HasValue) { RunPending(dt); return; }
            Host.SetBrainActive(true);
            scheduler.Tick(dt);
            if (!scheduler.Ready || !PlayerAlive) return;
            int id = scheduler.Pick();
            if (id >= 0) StartAttack((Attack)id);
        }

        private static string Key(Attack a) => a == Attack.Irritacion ? "irritacion" : a == Attack.Lagrimas ? "lagrimas" : a == Attack.Reflejos ? "reflejos" : "copias";

        private void StartAttack(Attack a)
        {
            Host.SetBrainActive(false);
            pending = a;
            attackTime = 0f;
            float w = AttackWindup(Key(a), Tuning.windup);
            if (a == Attack.Lagrimas)
                for (int i = 0; i < 3; i++) Own(Telegraph.Column(Host.ClampToArena(PlayerX + (i - 1) * 1.8f), GroundY, 8f, 1f, w, Tear));
            else Own(Telegraph.Mark(transform, new Vector2(0f, Host.BarTop + 0.9f), w, Red, "!"));
        }

        private void RunPending(float dt)
        {
            attackTime += dt;
            Attack a = pending.Value;
            if (attackTime < AttackWindup(Key(a), Tuning.windup)) return;
            switch (a)
            {
                case Attack.Irritacion:
                    int n = AttackCount("irritacion", 3);
                    Vector2 d = DirToPlayer(Center);
                    for (int i = 0; i < n; i++)
                    {
                        float ang = Mathf.Atan2(d.y, d.x) + (i - (n - 1) * 0.5f) * 0.2f;
                        PathogenShot s = PathogenShot.Fire(Center, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 7.5f, AttackDamage("irritacion", 5f), Red, 0.3f);
                        s.OnHitPlayer(_ => Irritate());
                        Own(s);
                    }
                    break;
                case Attack.Lagrimas:
                    int drops = AttackCount("lagrimas", 9);
                    for (int i = 0; i < drops; i++)
                    {
                        float x = Host.ClampToArena(PlayerX + (i % 3 - 1) * 1.8f + Random.Range(-0.5f, 0.5f));
                        Own(PathogenShot.Fire(new Vector2(x, GroundY + 8.5f + (i / 3) * 1.1f), new Vector2(0f, -2f), AttackDamage("lagrimas", 5f), Tear, 0.3f, 12f, 3f));
                    }
                    SayOnce("lagrimas", "¡Lluvia de lágrimas! El ojo irritado llora mucho.");
                    break;
                case Attack.Reflejos:
                    for (int i = 0; i < 2; i++) illusions.Add(Own(Reflection.Spawn(i == 0 ? -1 : 1, Tuning.effectDuration + 3f)).gameObject);
                    SayOnce("reflejos", "¡REFLEJOS FALSOS! Con el ojo irritado ves cosas dobles. El Knight de verdad es el que controlas.");
                    break;
                case Attack.Copias:
                    for (int i = 0; i < 2; i++) illusions.Add(Own(Illusion.Spawn(this, i, Tuning.effectDuration + 3f)).gameObject);
                    SayOnce("copias", "¡Se DUPLICÓ! Las copias son ilusiones: revientan con un disparo y no le hacen nada al de verdad.");
                    break;
            }
            pending = null;
            scheduler.Delay(Tuning.recovery);
        }

        private void Irritate()
        {
            if (VisionClear || veil == null) return;
            veil.Add(rednessPerHit);
            SayOnce("rojo", "¡Ojo ROJO! Cada vez ves menos. Busca las LÁGRIMAS ARTIFICIALES para limpiar la vista (alivian, no curan).");
        }

        private void TearsSupply(float dt)
        {
            tearsTimer -= dt;
            if (tearsTimer > 0f || tears != null) return;
            tearsTimer = tearsEvery;
            tears = TreatmentPickup.Spawn(TreatmentPickup.Kind.LagrimasArtificiales, new Vector2(Host.ClampToArena(ArenaMid + Random.Range(-4f, 4f)), GroundY + 1.2f), 8f, 12f);
            Own(tears);
        }

        private void OnTreatment(TreatmentPickup.Kind kind, Vector2 at, float seconds)
        {
            if (kind != TreatmentPickup.Kind.LagrimasArtificiales) return;
            clearUntil = Time.time + seconds;
            if (veil != null) veil.ClearNow();
            foreach (GameObject g in illusions) if (g != null) Destroy(g);
            illusions.Clear();
            SayOnce("vista", "¡Vista limpia! Ahora sí: ATACA mientras ves bien (le entra más daño). Las lágrimas no curan la infección: suele quitarse sola en una o dos semanas.");
        }

        protected override void OnDied()
        {
            if (veil != null) veil.SetTarget(0f);
            Say(profile != null && !string.IsNullOrEmpty(profile.lesson) ? profile.lesson :
                "La conjuntivitis por adenovirus se contagia muy fácil: lávate las manos y no compartas toallas. Suele quitarse sola; si hay dolor fuerte o ves mal, al médico.");
        }

        protected override void OnCleanup()
        {
            TreatmentPickup.Taken -= OnTreatment;
            if (veil != null) veil.SetTarget(0f);
        }

        // ---------------------------------------------------------------- ilusiones (solo visuales)

        /// <summary>Reflejo falso de Knight: una silueta translúcida que imita sus movimientos al revés.</summary>
        private sealed class Reflection : MonoBehaviour
        {
            private float side, life, age;
            private Transform art;

            public static Reflection Spawn(float side, float life)
            {
                var go = new GameObject("ReflejoFalso");
                Reflection r = go.AddComponent<Reflection>();
                r.side = side;
                r.life = life;
                r.art = new GameObject("Silueta").transform;
                r.art.SetParent(go.transform, false);
                Color c = new Color(0.75f, 0.85f, 1f, 0.45f);
                CodeSprites.Add(r.art, CodeSprites.Capsule, c, 40, new Vector2(0f, 0.7f), new Vector2(0.75f, 1.1f), "Cuerpo").transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                CodeSprites.Add(r.art, CodeSprites.Circle, c, 41, new Vector2(0f, 1.45f), Vector2.one * 0.6f, "Casco");
                CodeSprites.Add(r.art, CodeSprites.Square, new Color(0.2f, 0.3f, 0.5f, 0.45f), 42, new Vector2(0.12f, 1.45f), new Vector2(0.32f, 0.12f), "Visor");
                CodeSprites.Add(r.art, CodeSprites.Circle, new Color(0.95f, 0.8f, 0.4f, 0.4f), 42, new Vector2(-0.35f, 0.75f), new Vector2(0.4f, 0.6f), "Escudo");
                return r;
            }

            private void LateUpdate()
            {
                age += Time.deltaTime;
                if (age >= life) { Destroy(gameObject); return; }
                PlayerController p = PlayerController.Current;
                if (p == null) return;
                // Se mueve al revés que tú, a unos pasos (como un reflejo en un vidrio mojado).
                Vector2 pos = p.Position + new Vector2(side * (2.6f + Mathf.Sin(age * 1.3f) * 0.4f), 0f);
                transform.position = new Vector3(pos.x, pos.y, 0f);
                float face = p.Motor != null ? p.Motor.Facing : 1f;
                art.localScale = new Vector3(-face, 1f, 1f);
                float a = Mathf.Clamp01((life - age) / 0.5f) * (0.75f + 0.25f * Mathf.Sin(age * 6f));
                foreach (SpriteRenderer r in art.GetComponentsInChildren<SpriteRenderer>())
                {
                    Color c = r.color;
                    r.color = new Color(c.r, c.g, c.b, 0.45f * a);
                }
            }
        }

        /// <summary>Copia falsa del adenovirus: da vueltas, "dispara" sin daño y revienta con un disparo.</summary>
        private sealed class Illusion : MonoBehaviour, IDamageable
        {
            private RedEyeAbility owner;
            private float phase, life, age, shotTimer = 1.5f;
            private bool popped;

            public Team Team => Team.Enemy;
            public bool IsAlive => !popped;

            public static Illusion Spawn(RedEyeAbility owner, int index, float life)
            {
                var go = new GameObject("CopiaFalsa");
                Illusion i = go.AddComponent<Illusion>();
                i.owner = owner;
                i.phase = index * Mathf.PI;
                i.life = life;
                Color c = new Color(0.95f, 0.75f, 0.75f, 0.75f);
                CodeSprites.Add(go.transform, CodeSprites.Glow, new Color(1f, 0.4f, 0.4f, 0.3f), 20, Vector2.zero, Vector2.one * 1.6f, "Brillo");
                CodeSprites.Add(go.transform, CodeSprites.Circle, c, 21, Vector2.zero, Vector2.one * 0.95f, "Capside");
                for (int k = 0; k < 6; k++)
                {
                    float a = k * Mathf.PI / 3f;
                    CodeSprites.Add(go.transform, CodeSprites.Circle, c, 20, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.62f, Vector2.one * 0.16f, "Fibra" + k);
                }
                Hurtbox box = go.AddComponent<Hurtbox>();
                box.SetBox(Vector2.zero, Vector2.one * 0.9f);
                go.transform.position = owner.transform.position;
                return i;
            }

            private void Update()
            {
                age += Time.deltaTime;
                if (age >= life || owner == null) { Destroy(gameObject); return; }
                Vector2 c = owner.Center;
                float t = age * 1.4f + phase;
                transform.position = c + new Vector2(Mathf.Sin(t) * 3f, Mathf.Sin(t * 2f) * 1.2f);
                shotTimer -= Time.deltaTime;
                if (shotTimer > 0f) return;
                shotTimer = 2f;
                // Disparo falso: se ve igual pero no hace daño y se desvanece.
                PathogenShot.Fire(transform.position, owner.DirToPlayer(transform.position) * 7f, 0f, new Color(0.95f, 0.2f, 0.25f, 0.6f), 0.3f, 0f, 1.2f).Harmless();
            }

            public HitResult ApplyDamage(DamageInfo info)
            {
                if (popped || info.sourceTeam != Team.Player) return HitResult.Ignored;
                popped = true;
                ParticleFX.Play(ParticleFX.Kind.Smoke, transform.position, new Color(1f, 0.7f, 0.7f), 8);
                Destroy(gameObject);
                return new HitResult { outcome = HitOutcome.Killed, effectiveness = Effectiveness.Effective, damageDealt = 0f };
            }
        }
    }
}
