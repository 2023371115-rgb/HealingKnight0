using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>
    /// TENTÁCULO del Homúnculo que sale del piso. Primero el suelo se abomba y burbujea (aviso: ¡muévete!), luego sale.
    /// Cuatro clases, una por fase (cada una con su hoja de 8 cuadros: sale 1-3, ataca 4-6, se mete 7-8):
    ///  - Stab (fase 1): pica hacia arriba justo donde estabas.
    ///  - Sweep (fase 2, mutado): se alza y BARRE el piso hacia un lado: ¡salta!
    ///  - Grab (fase 3, vaso): se lanza con su ventosa; si te atrapa te CHUPA vida (y el jefe se cura).
    ///  - Slam (fase 4, necrótico): golpea el piso y deja una mancha de NECROSIS.
    /// Los dibujos miran a la derecha; 'facing' -1 los voltea. Sin dibujo se ve un tentáculo de figuras.
    /// </summary>
    public class HomunculusTentacle : MonoBehaviour
    {
        public enum Kind { Stab, Sweep, Grab, Slam }

        private static readonly List<HomunculusTentacle> all = new List<HomunculusTentacle>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => all.Clear();

        public static void ClearAll()
        {
            for (int i = all.Count - 1; i >= 0; i--)
                if (all[i] != null) Destroy(all[i].gameObject);
            all.Clear();
        }

        private static readonly float[] StabTimes = { 0.8f, 0.07f, 0.07f, 0.35f, 0.22f, 0.22f, 0.14f, 0.14f };
        private static readonly float[] SweepTimes = { 0.7f, 0.1f, 0.35f, 0.14f, 0.12f, 0.24f, 0.2f, 0.2f };
        private static readonly float[] GrabTimes = { 0.75f, 0.1f, 0.35f, 0.18f, 0.3f, 0.3f, 0.25f, 0.2f };
        private static readonly float[] SlamTimes = { 0.75f, 0.1f, 0.35f, 0.1f, 0.14f, 0.3f, 0.3f, 0.4f };
        // Altura del tentáculo de figuras (sin dibujo) en cada cuadro.
        private static readonly float[] FallbackHeight = { 0.3f, 1.2f, 2.2f, 3f, 2.6f, 2.2f, 1.3f, 0.4f };

        private Kind kind;
        private Sprite[] frames;
        private float[] times;
        private int facing = 1, frame;
        private float timer, damage, tick, grabLeft;
        private bool hitDone, grabbing, slammed;
        private HomunculusBoss boss;
        private SpriteRenderer art, glow, fallback;

        public static HomunculusTentacle Spawn(Kind kind, Sprite[] frames, Vector2 floorPoint, int facing, HomunculusBoss boss, float damage)
        {
            var go = new GameObject("Tentaculo_" + kind);
            go.transform.position = new Vector3(floorPoint.x, floorPoint.y, 0f);
            var t = go.AddComponent<HomunculusTentacle>();
            t.kind = kind;
            t.frames = frames != null && frames.Length >= 8 ? frames : null;
            t.facing = facing >= 0 ? 1 : -1;
            t.boss = boss;
            t.damage = damage;
            t.times = kind == Kind.Stab ? StabTimes : kind == Kind.Sweep ? SweepTimes : kind == Kind.Grab ? GrabTimes : SlamTimes;
            t.Build();
            return t;
        }

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        private void OnDestroy()
        {
            if (grabbing) Release();
        }

        private void Build()
        {
            glow = CodeSprites.Add(transform, CodeSprites.Glow, new Color(1f, 0.35f, 0.55f, 0.6f), 7, new Vector2(0f, 0.15f), new Vector2(2.4f, 0.9f), "Aviso");
            var holder = new GameObject("Dibujo").transform;
            holder.SetParent(transform, false);
            holder.localScale = new Vector3(facing, 1f, 1f);
            if (frames != null)
            {
                art = holder.gameObject.AddComponent<SpriteRenderer>();
                art.sortingOrder = 8;
                art.sprite = frames[0];
            }
            else
            {
                Color skin = kind == Kind.Grab ? new Color(0.75f, 0.12f, 0.18f) : kind == Kind.Slam ? new Color(0.55f, 0.3f, 0.32f) : FinalFX.Flesh;
                fallback = CodeSprites.Add(holder, CodeSprites.Circle, skin, 8, Vector2.zero, new Vector2(0.9f, 0.3f), "Tentaculo");
            }
            BossSfx.At(HomunculusBoss.Bank, "Tentaculo_Avisa", transform.position, 0.75f);
            timer = times[0];
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            timer -= dt;
            if (tick > 0f) tick -= dt;
            Vector2 at = transform.position;

            if (frame == 0)
            {
                // Aviso: el suelo se abomba y burbujea.
                if (glow != null)
                {
                    float pulse = 0.5f + Mathf.Sin(Time.time * 22f) * 0.5f;
                    glow.color = new Color(1f, 0.35f, 0.55f, 0.35f + pulse * 0.45f);
                }
                if (Random.value < 0.25f) ParticleFX.Play(ParticleFX.Kind.Burst, at + new Vector2(Random.Range(-0.5f, 0.5f), 0.1f), FinalFX.Flesh, 1);
            }
            else if (glow != null && glow.color.a > 0f)
            {
                Color c = glow.color; c.a = Mathf.MoveTowards(c.a, 0f, dt * 3f); glow.color = c;
            }

            if (grabbing) UpdateGrab(dt);
            else Hurt(at);

            if (timer <= 0f)
            {
                if (grabbing && grabLeft > 0f) { timer = 0.05f; }
                else NextFrame(at);
            }
            ShowFrame();
        }

        private void NextFrame(Vector2 at)
        {
            frame++;
            if (frame >= times.Length) { Destroy(gameObject); return; }
            timer = times[frame];
            if (frame == 1) { BossSfx.At(HomunculusBoss.Bank, "Tentaculo_Sale", at, 0.9f, kind == Kind.Stab ? 1.12f : kind == Kind.Slam ? 0.88f : 1f); ParticleFX.Play(ParticleFX.Kind.Burst, at + Vector2.up * 0.3f, FinalFX.Flesh, 12); }
            if (kind == Kind.Slam && frame == 4 && !slammed)
            {
                slammed = true;
                Vector2 hit = at + new Vector2(facing * 1.7f, 0f);
                NecrosisPatch.Spawn(hit, 1.4f, 2.8f, 9f, 16f, 6f);
                ParticleFX.Play(ParticleFX.Kind.Explosion, hit + Vector2.up * 0.3f, new Color(0.35f, 0.1f, 0.35f), 20);
                FinalFX.Shake(0.25f, 0.2f);
                BossSfx.At(HomunculusBoss.Bank, "Tentaculo_Azota", hit);
            }
        }

        private void ShowFrame()
        {
            if (art != null && frames != null) { Sprite s = frames[Mathf.Clamp(frame, 0, frames.Length - 1)]; if (art.sprite != s) art.sprite = s; }
            if (fallback != null)
            {
                float h = FallbackHeight[Mathf.Clamp(frame, 0, FallbackHeight.Length - 1)];
                fallback.transform.localScale = new Vector3(0.9f, h, 1f);
                fallback.transform.localPosition = new Vector3(0f, h * 0.5f, 0f);
            }
        }

        /// <summary>Rectángulo que sale hacia donde mira, de 'from' a 'length' de largo y de 'y0' a 'y1' de alto.</summary>
        private Rect Side(Vector2 at, float from, float length, float y0, float y1)
        {
            float a = at.x + facing * from, b = at.x + facing * (from + length);
            return new Rect(Mathf.Min(a, b), at.y + y0, Mathf.Abs(b - a), y1 - y0);
        }

        private void Hurt(Vector2 at)
        {
            if (hitDone || frame == 0 || frame >= 6) return;
            Rect zone;
            switch (kind)
            {
                case Kind.Stab:
                    if (frame < 2 || frame > 4) return;
                    zone = new Rect(at.x - 0.55f, at.y, 1.1f, 3f);
                    break;
                case Kind.Sweep:
                    if (frame == 2) zone = new Rect(at.x - 0.5f, at.y, 1f, 2.8f);
                    else if (frame == 4 || frame == 5) zone = Side(at, -0.3f, 3.1f, 0f, 1.3f);
                    else return;
                    break;
                case Kind.Grab:
                    if (frame == 2) zone = Side(at, 0.4f, 1.2f, 2f, 3.4f);
                    else if (frame == 3) zone = Side(at, 0f, 2.3f, 0.6f, 2.8f);
                    else return;
                    break;
                default: // Slam
                    if (frame == 2) zone = new Rect(at.x - 0.5f, at.y, 1f, 3f);
                    else if (frame == 4 || frame == 5) zone = Side(at, -0.3f, 3f, 0f, 1.4f);
                    else return;
                    break;
            }
            if (!FinalFX.HitPlayer(zone, damage, 7f, at + Vector2.up)) return;
            hitDone = true;
            if (kind == Kind.Grab && frame == 3) StartGrab();
        }

        // ---------- La ventosa (vaso) te atrapa ----------

        private void StartGrab()
        {
            grabbing = true;
            grabLeft = 1.2f;
            tick = 0f;
            BossSfx.At(HomunculusBoss.Bank, "Tentaculo_Atrapa", transform.position);
            FloatingText.Spawn(transform.position + new Vector3(facing * 1.6f, 3.2f, 0f), "¡TE ATRAPÓ!", new Color(1f, 0.4f, 0.45f), 0.8f);
        }

        private void UpdateGrab(float dt)
        {
            grabLeft -= dt;
            PlayerController player = FinalFX.AlivePlayer;
            if (player == null || grabLeft <= 0f) { Release(); return; }
            player.ApplySlow(0.12f, 0.25f);   // atrapado: casi no te puedes mover
            frame = 4 + (int)(Time.time * 5f) % 2;   // la sangre baja por el vaso (cuadros 5 y 6 de la hoja)
            if (tick > 0f) return;
            tick = 0.25f;
            DamageInfo info = DamageInfo.Create(4f, DamageKind.Environment, Team.Enemy, transform.position);
            info.blockable = false;
            player.Health.ApplyDamage(info);
            if (boss != null) boss.HealCapped(7f);
            ParticleFX.Play(ParticleFX.Kind.Hurt, player.Position + Vector2.up, FinalFX.Blood, 6);
        }

        private void Release()
        {
            grabbing = false;
            grabLeft = 0f;
            timer = 0.05f;
        }
    }
}
