using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>
    /// La FÓRMULA OMEGA: las cuatro fórmulas juntas en un solo RAYO. Mientras esté lista, el botón de disparo ya no
    /// lanza cápsulas: MANTENLO apuntando al NÚCLEO del Homúnculo 3 segundos (él te empuja hacia atrás). Si lo sueltas,
    /// se recarga en 2 segundos, pero lo que llevabas no se pierde.
    /// </summary>
    public class OmegaBeam : MonoBehaviour
    {
        private const float Needed = 3f, Length = 18f, RechargeTime = 2f, CoreRadius = 1.4f, Push = 1.3f;

        private HomunculusBoss boss;
        private OmegaMeter meter;
        private PlayerController player;
        private float progress, recharge, emit, hum;
        private bool firing, finished;
        private readonly SpriteRenderer[] stripes = new SpriteRenderer[4];
        private SpriteRenderer coreLine, glowStart, glowEnd;

        public static OmegaBeam Begin(HomunculusBoss boss, OmegaMeter meter)
        {
            var go = new GameObject("RayoOmega");
            var b = go.AddComponent<OmegaBeam>();
            b.boss = boss;
            b.meter = meter;
            b.Build();
            return b;
        }

        private void Build()
        {
            for (int i = 0; i < stripes.Length; i++)
                stripes[i] = CodeSprites.Add(transform, CodeSprites.Square, FinalFX.Formula[i], 50, Vector2.zero, Vector2.one, "Franja");
            coreLine = CodeSprites.Add(transform, CodeSprites.Square, Color.white, 51, Vector2.zero, Vector2.one, "Centro");
            glowStart = CodeSprites.Add(transform, CodeSprites.Glow, new Color(1f, 1f, 1f, 0.8f), 52, Vector2.zero, Vector2.one * 1.4f, "Boca");
            glowEnd = CodeSprites.Add(transform, CodeSprites.Glow, new Color(1f, 0.9f, 1f, 0.9f), 52, Vector2.zero, Vector2.one * 2.2f, "Impacto");
            Show(false);
        }

        private void Update()
        {
            if (finished) return;
            float dt = Time.deltaTime;
            player = FinalFX.AlivePlayer;
            if (player == null || boss == null) { firing = false; Show(false); return; }
            if (player.Shooter != null) player.Shooter.Suppressed = true;
            if (recharge > 0f) recharge -= dt;

            bool wants = player.Input != null && player.Input.ShootHeld && !player.Input.Blocked;
            if (wants && recharge <= 0f && !firing)
            {
                firing = true;
                Sfx.Effect("Nave_Despegue", 0.9f);
                ScreenFeedback.Blast(0.5f);
            }
            else if (firing && !wants)
            {
                firing = false;
                recharge = RechargeTime;
                FloatingText.Spawn(player.Position + Vector2.up * 2.4f, "RECARGANDO...", new Color(1f, 0.92f, 0.7f), 0.7f, 1.2f);
            }
            if (!firing) { Show(false); return; }

            Vector2 dir = player.Aim.sqrMagnitude > 0.01f ? player.Aim.normalized : new Vector2(player.Motor.Facing, 0f);
            Vector2 from = player.Position + Vector2.up * player.MuzzleHeight + dir * 0.6f;
            Vector2 to = from + dir * Length;
            Vector2 core = boss.CorePosition;
            bool onCore = Vector2.Dot(core - from, dir) > 0f && FinalFX.DistanceToSegment(core, from, to) <= CoreRadius;
            if (onCore)
            {
                to = from + dir * Vector2.Dot(core - from, dir);
                progress += dt;
                // El jefe empuja: te vas resbalando hacia atrás.
                float away = player.Position.x < core.x ? -1f : 1f;
                Rigidbody2D body = player.Motor.Body;
                if (body != null) body.position += new Vector2(away * Push * dt, 0f);
                FinalFX.Shake(0.08f, 0.1f);
                emit -= dt;
                if (emit <= 0f)
                {
                    emit = 0.05f;
                    ParticleFX.Play(ParticleFX.Kind.Explosion, core, FinalFX.Formula[Random.Range(0, 4)], 4);
                    boss.FlashCore();
                }
            }
            hum -= dt;
            if (hum <= 0f) { hum = 0.35f; Sfx.Effect("Neurona_Descarga", 0.35f); }
            Draw(from, to);
            if (meter != null) meter.SetBeam(progress / Needed);

            if (progress < Needed) return;
            finished = true;
            Show(false);
            if (player.Shooter != null) player.Shooter.Suppressed = false;
            boss.OmegaFinished();
            Destroy(gameObject);
        }

        private void Draw(Vector2 from, Vector2 to)
        {
            Show(true);
            Vector2 d = to - from;
            float len = d.magnitude;
            if (len < 0.01f) return;
            Vector2 n = new Vector2(-d.y, d.x) / len;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            float wob = 1f + Mathf.Sin(Time.time * 40f) * 0.12f;
            for (int i = 0; i < stripes.Length; i++)
            {
                Vector2 mid = (from + to) * 0.5f + n * ((i - 1.5f) * 0.16f * wob);
                stripes[i].transform.position = new Vector3(mid.x, mid.y, 0f);
                stripes[i].transform.rotation = Quaternion.Euler(0f, 0f, angle);
                stripes[i].transform.localScale = new Vector3(len, 0.16f * wob, 1f);
            }
            Vector2 c = (from + to) * 0.5f;
            coreLine.transform.position = new Vector3(c.x, c.y, 0f);
            coreLine.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            coreLine.transform.localScale = new Vector3(len, 0.1f, 1f);
            glowStart.transform.position = new Vector3(from.x, from.y, 0f);
            glowEnd.transform.position = new Vector3(to.x, to.y, 0f);
            glowEnd.transform.localScale = Vector3.one * (2f + Mathf.Sin(Time.time * 30f) * 0.4f);
        }

        private void Show(bool on)
        {
            foreach (SpriteRenderer r in stripes) if (r != null && r.enabled != on) r.enabled = on;
            if (coreLine != null) coreLine.enabled = on;
            if (glowStart != null) glowStart.enabled = on;
            if (glowEnd != null) glowEnd.enabled = on;
        }

        private void OnDestroy()
        {
            PlayerController p = PlayerController.Current;
            if (p != null && p.Shooter != null) p.Shooter.Suppressed = false;
        }
    }
}
