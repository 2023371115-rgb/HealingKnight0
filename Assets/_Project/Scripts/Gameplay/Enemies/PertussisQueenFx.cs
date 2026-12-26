using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// Efectos dañinos de la Reina de la Tosferina V2. Son objetos simples (sin Update propio): los crea, reutiliza y
    /// avanza el jefe, así que se detienen con la pausa y desaparecen con él. Cada uno daña UNA sola vez.
    /// </summary>
    internal sealed class QueenGust
    {
        // Ráfaga de tos: aire comprimido (no una bola). Crece (cuadros 0-3), viaja alternando 2-3 y se deshace (4-5).
        private const float Fps = 12f;
        private readonly SpriteRenderer sr;
        private readonly Sprite[] frames;
        private Vector2 pos, dir;
        private float speed, damage, knockback, life, maxLife, age, laneY, width, minX, maxX, floorY;
        private bool lane, hit, dying;

        public bool Active => sr.gameObject.activeSelf;

        public QueenGust(Transform parent, Sprite[] gustFrames, int order)
        {
            frames = gustFrames;
            var go = new GameObject("Ráfaga de tos");
            go.transform.SetParent(parent, false);
            sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            go.SetActive(false);
        }

        /// <summary>laneY = NaN: vuela recto en 'direction'; si no, baja o sube suave hasta esa altura y sigue horizontal.</summary>
        public void Launch(Vector2 from, Vector2 direction, float targetLaneY, float spd, float dmg, float push, float worldWidth,
            float seconds, float arenaMinX, float arenaMaxX, float floor)
        {
            pos = from;
            dir = direction.normalized;
            lane = !float.IsNaN(targetLaneY);
            laneY = targetLaneY;
            speed = spd;
            damage = dmg;
            knockback = push;
            width = worldWidth;
            maxLife = seconds;
            minX = arenaMinX;
            maxX = arenaMaxX;
            floorY = floor;
            life = age = 0f;
            hit = dying = false;
            sr.color = Color.white;
            sr.gameObject.SetActive(true);
            Place();
        }

        public void Tick(float dt, PlayerController player)
        {
            if (!Active) return;
            age += dt;
            if (dying)
            {
                int d = 4 + Mathf.FloorToInt(age * Fps);
                if (frames == null || d >= frames.Length) { sr.gameObject.SetActive(false); return; }
                sr.sprite = frames[d];
                pos += dir * speed * 0.35f * dt;
                Place(false);
                return;
            }

            life += dt;
            pos += dir * speed * dt;
            if (lane) pos.y = Mathf.MoveTowards(pos.y, laneY, 6f * dt);
            int i = Mathf.FloorToInt(age * Fps);
            sr.sprite = frames == null ? null : i < 4 ? frames[Mathf.Min(i, frames.Length - 1)] : frames[2 + (i % 2)];
            Place();

            if (pos.x < minX - 0.5f || pos.x > maxX + 0.5f || pos.y < floorY + 0.15f)
            {
                BossSfx.At(PertussisQueenBoss.Bank, "Rafaga_Choca", pos, 0.4f);   // se deshace contra la pared o el piso
                Dissipate();
                return;
            }
            if (life >= maxLife) { Dissipate(); return; }
            if (hit || player == null || !player.TryGetComponent(out Hurtbox box) || !box.IsAlive) return;
            // Zona de daño = la parte delantera del aire (la que se ve), no antes de alcanzar a Knight.
            Vector2 front = pos + dir * width * 0.12f;
            if (!box.OverlapsCircle(front, width * 0.24f)) return;
            hit = true;
            DamageInfo info = DamageInfo.Create(damage, DamageKind.Projectile, Team.Enemy, pos - dir);
            info.knockback = knockback;
            if (box.Damageable.ApplyDamage(info).outcome == HitOutcome.Damaged) BossSfx.At(PertussisQueenBoss.Bank, "Rafaga_Golpea", pos, 0.8f);
            Dissipate();
        }

        public void Dissipate()
        {
            if (!Active || dying) return;
            dying = true;
            hit = true;
            age = 0f;
        }

        private void Place(bool rescale = true)
        {
            Transform t = sr.transform;
            t.position = pos;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            t.rotation = Quaternion.Euler(0f, 0f, angle);
            if (!rescale || frames == null || frames.Length == 0) return;
            float k = width / Mathf.Max(0.01f, frames[0].bounds.size.x);
            t.localScale = new Vector3(k, dir.x < 0f ? -k : k, 1f);   // hacia la izquierda: sin quedar de cabeza
        }
    }

    /// <summary>Onda del GRAN ESTORNUDO: frente curvo enorme que barre el piso horizontalmente (sáltala o súbete a una plataforma).</summary>
    internal sealed class QueenSneezeWave
    {
        private const float Fps = 15f;
        private readonly SpriteRenderer sr;
        private readonly Sprite[] frames;
        private float x, y, dirX, speed, damage, knockback, height, minX, maxX, floorY, age;
        private bool hit, dying;

        public bool Active => sr.gameObject.activeSelf;

        public QueenSneezeWave(Transform parent, Sprite[] waveFrames, int order)
        {
            frames = waveFrames;
            var go = new GameObject("Onda del gran estornudo");
            go.transform.SetParent(parent, false);
            sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            go.SetActive(false);
        }

        public void Launch(float fromX, int direction, float floor, float waveHeight, float spd, float dmg, float push, float arenaMinX, float arenaMaxX)
        {
            x = fromX;
            dirX = direction;
            floorY = floor;
            height = waveHeight;
            y = floor + waveHeight * 0.5f;
            speed = spd;
            damage = dmg;
            knockback = push;
            minX = arenaMinX;
            maxX = arenaMaxX;
            age = 0f;
            hit = dying = false;
            sr.gameObject.SetActive(true);
            Place();
        }

        public void Tick(float dt, PlayerController player)
        {
            if (!Active) return;
            age += dt;
            if (dying)
            {
                int d = 4 + Mathf.FloorToInt(age * Fps);
                if (frames == null || d >= frames.Length) { sr.gameObject.SetActive(false); return; }
                sr.sprite = frames[d];
                return;
            }
            x += dirX * speed * dt;
            int i = Mathf.FloorToInt(age * Fps);
            if (frames != null) sr.sprite = i < 4 ? frames[Mathf.Min(i, frames.Length - 1)] : frames[2 + (i % 2)];
            Place();
            if (x < minX - 1f || x > maxX + 1f)
            {
                BossSfx.At(PertussisQueenBoss.Bank, "Rafaga_Choca", new Vector2(x, y), 0.9f, 0.72f);
                Dissipate();
                return;
            }

            if (hit || player == null || !player.TryGetComponent(out Hurtbox box) || !box.IsAlive) return;
            float w = height * 0.55f;   // el frente de presión (la parte gruesa de la onda)
            var front = new Rect(dirX > 0f ? x - w * 0.1f : x - w * 0.9f, floorY, w, height * 0.92f);
            if (!box.OverlapsRect(front)) return;
            hit = true;
            DamageInfo info = DamageInfo.Create(damage, DamageKind.Projectile, Team.Enemy, new Vector2(x - dirX * 2f, y));
            info.knockback = knockback;
            if (box.Damageable.ApplyDamage(info).outcome == HitOutcome.Damaged) BossSfx.At(PertussisQueenBoss.Bank, "Estornudo_Golpea", box.Center);
        }

        public void Dissipate()
        {
            if (!Active || dying) return;
            dying = true;
            hit = true;
            age = 0f;
        }

        private void Place()
        {
            Transform t = sr.transform;
            t.position = new Vector2(x, y);
            if (frames == null || frames.Length == 0) return;
            float k = height / Mathf.Max(0.01f, frames[0].bounds.size.y);
            t.localScale = new Vector3(dirX < 0f ? -k : k, k, 1f);
        }
    }

    /// <summary>
    /// Zona de NIEBLA TÓXICA en el piso: aviso (0.75 s), se forma (cuadros 0-3), se queda desarrollada, se deshace
    /// (4-5). No daña: frena al 40 % (−60 %) mientras se pisa. El freno no se acumula entre zonas (ApplySlow toma el menor).
    /// </summary>
    internal sealed class QueenMistZone
    {
        private const float Fps = 6f;
        private enum Phase { Off, Warning, Forming, Active, Fading }
        private readonly SpriteRenderer sr;
        private readonly Sprite[] frames;
        private Phase phase;
        private float x, floorY, width, time, warning, duration, slow;

        public bool Active => phase != Phase.Off;

        public QueenMistZone(Transform parent, Sprite[] mistFrames, int order)
        {
            frames = mistFrames;
            var go = new GameObject("Niebla tóxica");
            go.transform.SetParent(parent, false);
            sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            go.SetActive(false);
        }

        public void Spawn(float centerX, float floor, float zoneWidth, float warningSeconds, float seconds, float slowMultiplier)
        {
            x = centerX;
            floorY = floor;
            width = zoneWidth;
            warning = warningSeconds;
            duration = seconds;
            slow = slowMultiplier;
            time = 0f;
            phase = Phase.Warning;
            sr.gameObject.SetActive(true);
            sr.transform.position = new Vector2(x, floorY);
            if (frames != null && frames.Length > 0)
            {
                float k = width / Mathf.Max(0.01f, frames[0].bounds.size.x);
                sr.transform.localScale = new Vector3(k, k, 1f);
                sr.sprite = frames[0];
            }
        }

        public bool Covers(float px) => Mathf.Abs(px - x) < width * 0.5f + 0.6f;

        public void Tick(float dt, PlayerController player)
        {
            if (phase == Phase.Off) return;
            time += dt;
            switch (phase)
            {
                case Phase.Warning:
                    sr.color = new Color(0.75f, 0.9f, 1f, 0.25f + 0.2f * Mathf.Abs(Mathf.Sin(time * 12f)));
                    if (time >= warning)
                    {
                        phase = Phase.Forming;
                        time = 0f;
                        sr.color = Color.white;
                        BossSfx.At(PertussisQueenBoss.Bank, "Niebla_Brota", new Vector2(x, floorY), 0.6f);
                    }
                    break;
                case Phase.Forming:
                    if (frames != null) sr.sprite = frames[Mathf.Min(3, Mathf.FloorToInt(time * Fps))];
                    if (time >= 4f / Fps) { phase = Phase.Active; time = 0f; }
                    break;
                case Phase.Active:
                    if (time >= Mathf.Max(0f, duration - 4f / Fps)) { phase = Phase.Fading; time = 0f; }
                    break;
                case Phase.Fading:
                    int i = 4 + Mathf.FloorToInt(time * Fps);
                    if (frames == null || i >= frames.Length) { Stop(); return; }
                    sr.sprite = frames[i];
                    break;
            }

            if ((phase == Phase.Forming || phase == Phase.Active) && player != null && player.Health.IsAlive)
            {
                Vector2 feet = player.Position;
                if (Mathf.Abs(feet.x - x) < width * 0.45f && feet.y < floorY + 0.4f) player.ApplySlow(slow, 0.2f);
            }
        }

        /// <summary>Se deshace ya (fin del combate).</summary>
        public void FadeOut()
        {
            if (phase == Phase.Off) return;
            if (phase == Phase.Warning) { Stop(); return; }
            phase = Phase.Fading;
            time = 0f;
        }

        public void Stop()
        {
            phase = Phase.Off;
            sr.gameObject.SetActive(false);
        }
    }
}
