using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.CameraSystem;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>
    /// Colores y atajos de la PELEA FINAL (el Homúnculo, sus ataques y las salas de metástasis): pegarle al jugador si
    /// toca una zona, sacudir la cámara y pasar un color a texto para la barra del jefe.
    /// </summary>
    public static class FinalFX
    {
        public static readonly Color Flesh = new Color(0.88f, 0.47f, 0.56f);
        public static readonly Color FleshDark = new Color(0.46f, 0.15f, 0.26f);
        public static readonly Color Outline = new Color(0.2f, 0.05f, 0.12f);
        public static readonly Color Nucleus = new Color(0.8f, 0.32f, 1f);
        public static readonly Color Blood = new Color(0.86f, 0.1f, 0.16f);
        public static readonly Color Necrosis = new Color(0.12f, 0.04f, 0.1f);

        /// <summary>Las CUATRO FÓRMULAS (y los colores del rayo Omega): digestivo, respiratorio, nervioso, circulatorio.</summary>
        public static readonly Color[] Formula =
        {
            new Color(1f, 0.6f, 0.2f), new Color(0.45f, 0.82f, 1f), new Color(1f, 0.86f, 0.3f), new Color(1f, 0.28f, 0.33f)
        };
        public static readonly string[] FormulaName = { "DIGESTIVO", "RESPIRATORIO", "NERVIOSO", "CIRCULATORIO" };

        /// <summary>El jugador, solo si está vivo (null si no hay o si está muerto).</summary>
        public static PlayerController AlivePlayer
        {
            get
            {
                PlayerController p = PlayerController.Current;
                return p != null && p.Health != null && p.Health.IsAlive ? p : null;
            }
        }

        public static Hurtbox PlayerBox(PlayerController p) => p != null ? p.GetComponent<Hurtbox>() : null;

        /// <summary>Le pega al jugador si su cuerpo toca el rectángulo. Devuelve true si lo tocó (aunque lo bloquee el escudo).</summary>
        public static bool HitPlayer(Rect zone, float damage, float knockback, Vector2 from, DamageKind kind = DamageKind.Projectile, bool blockable = true)
        {
            Hurtbox box = PlayerBox(AlivePlayer);
            if (box == null || !box.IsAlive || !box.OverlapsRect(zone)) return false;
            Apply(box, damage, knockback, from, kind, blockable);
            return true;
        }

        /// <summary>Le pega al jugador si su cuerpo toca el círculo. Devuelve true si lo tocó.</summary>
        public static bool HitPlayerCircle(Vector2 center, float radius, float damage, float knockback, DamageKind kind = DamageKind.Projectile, bool blockable = true)
        {
            Hurtbox box = PlayerBox(AlivePlayer);
            if (box == null || !box.IsAlive || !box.OverlapsCircle(center, radius)) return false;
            Apply(box, damage, knockback, center, kind, blockable);
            return true;
        }

        private static void Apply(Hurtbox box, float damage, float knockback, Vector2 from, DamageKind kind, bool blockable)
        {
            DamageInfo info = DamageInfo.Create(damage, kind, Team.Enemy, from);
            info.knockback = knockback;
            info.blockable = blockable && kind != DamageKind.Environment;
            if (box.Damageable.ApplyDamage(info).outcome == HitOutcome.Damaged) Audio.BossSfx.At(HomunculusBoss.Bank, "Golpea", box.Center, 0.9f);
        }

        /// <summary>
        /// Coloca la cámara de golpe donde va a quedar (dentro de la zona cerrada: arena o sala), para que después de un
        /// fundido no se vea deslizarse.
        /// </summary>
        public static void SnapCamera(float x)
        {
            Camera cam = Camera.main;
            if (cam == null || !cam.TryGetComponent(out GameCamera gc)) return;
            float half = cam.orthographicSize * cam.aspect;
            float min = HealingKnight.Gameplay.Movement.WalkableArea.MinX + half;
            float max = HealingKnight.Gameplay.Movement.WalkableArea.MaxX - half;
            x = min <= max ? Mathf.Clamp(x, min, max) : (HealingKnight.Gameplay.Movement.WalkableArea.MinX + HealingKnight.Gameplay.Movement.WalkableArea.MaxX) * 0.5f;
            gc.SnapTo(x);
        }

        public static void Shake(float strength, float seconds)
        {
            Camera cam = Camera.main;
            if (cam != null && cam.TryGetComponent(out GameCamera gameCamera)) gameCamera.Shake(strength, seconds);
        }

        /// <summary>"FFAA33" (para pintar texto con &lt;color=#...&gt;).</summary>
        public static string Hex(Color c) =>
            Byte(c.r).ToString("X2") + Byte(c.g).ToString("X2") + Byte(c.b).ToString("X2");

        private static int Byte(float v) => Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);

        /// <summary>Distancia de un punto a un segmento (para el rayo Omega y los vasos).</summary>
        public static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float len = ab.sqrMagnitude;
            float t = len > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / len) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
