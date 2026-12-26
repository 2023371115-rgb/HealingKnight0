using System;
using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Combat2D;
using HealingKnight.Core.Damage;
using HealingKnight.Core.Flow;
using HealingKnight.Core.Pooling;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Movement;
using UnityEngine;
using HealingKnight.Gameplay.Level;

namespace HealingKnight.Gameplay.Player
{
    /// <summary>
    /// Brazo-pistola (estilo Metal Slug):
    /// - Dispara cápsulas del medicamento seleccionado en la dirección a la que apuntas.
    /// - Si al disparar hay un enemigo pegado enfrente, en lugar de disparar da un cuchillazo automático.
    /// - Cambia entre medicamentos: genéricos + la cápsula regional del sistema actual.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerShooter : MonoBehaviour
    {
        [SerializeField] private Projectile capsulePrefab;
        [SerializeField] private LayerMask groundMask = 1 << 6;

        [Tooltip("Brazo-pistola: rota hacia donde apuntas y se pinta del color del medicamento.")]
        [SerializeField] private Transform armPivot;
        [SerializeField] private SpriteRenderer tintedArm;

        [Tooltip("Piezas que se pintan del color del medicamento (ojos, cruz, rueda del casco, luz del cañón...). " +
                 "Dibújalas en BLANCO o gris claro en su propia capa: el color se multiplica encima.")]
        [SerializeField] private SpriteRenderer[] medicationColorParts;

        [Tooltip("Para probar una escena sin pasar por el mapa: cápsula regional a usar si no hay sistema actual.")]
        [SerializeField] private MedicationData fallbackRegionalMedication;

        private PlayerController controller;
        private ComponentPool<Projectile> pool;
        private readonly List<MedicationData> loadout = new List<MedicationData>();
        private readonly List<Hurtbox> meleeHits = new List<Hurtbox>();
        private int selectedIndex;
        private float fireCooldown;
        private float meleeCooldown;

        public event Action<MedicationData> MedicationChanged;
        public event Action Fired;
        public event Action Stabbed;

        public MedicationData Current => loadout.Count > 0 ? loadout[selectedIndex] : null;
        /// <summary>Multiplica el alcance de las cápsulas (en la nave llegan hasta el otro lado de la pantalla).</summary>
        public float RangeMultiplier { get; set; } = 1f;
        public IReadOnlyList<MedicationData> Loadout => loadout;
        /// <summary>TRIPLE DISPARO (power-up de la nave): cápsulas extra que salen abiertas en abanico, arriba y abajo.</summary>
        public int ExtraShots { get; set; }
        /// <summary>Ángulo entre las cápsulas del abanico.</summary>
        public float SpreadDegrees { get; set; } = 16f;
        /// <summary>No dispara ni da cuchillazos (mientras se usa la FÓRMULA OMEGA el botón de disparo es el rayo).</summary>
        public bool Suppressed { get; set; }
        /// <summary>
        /// Velocidad de lo que te lleva (la tabla del surf: AxonSurf). Las cápsulas la heredan, como en la vida real: así
        /// llegan igual de rápido y de lejos que si estuvieras parado. Sin esto se quedaban atrás y no alcanzaban a un
        /// enemigo que avanza contigo (el Poliovirus). Cero = parado (lo normal).
        /// </summary>
        public Vector2 Carrier { get; set; }
        public int SelectedIndex => selectedIndex;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
        }

        private void Start()
        {
            BuildLoadout();

            if (capsulePrefab == null)
            {
                Debug.LogError("[PlayerShooter] Falta asignar el prefab de la cápsula.", this);
                return;
            }

            int max = Mathf.Max(1, controller.Config.maxActiveCapsules);
            pool = new ComponentPool<Projectile>(capsulePrefab, max, max * 4);
        }

        private void OnDestroy()
        {
            pool?.Clear();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (fireCooldown > 0f) fireCooldown -= dt;
            if (meleeCooldown > 0f) meleeCooldown -= dt;
            UpdateArm();
        }

        private void UpdateArm()
        {
            if (armPivot == null) return;
            // El Visual está volteado cuando mira a la izquierda: el ángulo se calcula en su espacio local.
            Vector2 aim = controller.Aim;
            float angle = Mathf.Atan2(aim.y, aim.x * controller.Motor.Facing) * Mathf.Rad2Deg;
            armPivot.localRotation = Quaternion.Euler(0f, 0f, angle);

            // El brazo cuelga del cuerpo, que ya se encoge entero: aquí el hombro va a su altura normal.
            PlayerConfig c = controller.Config;
            Vector3 p = armPivot.localPosition;
            armPivot.localPosition = new Vector3(p.x, c.muzzleHeight, p.z);
        }

        // ---------------------------------------------------------------- medicamentos

        public void BuildLoadout()
        {
            loadout.Clear();
            // Si el nivel dice qué medicamentos sirven ahí, solo se traen esos (menos que recorrer = cambiar más rápido).
            Level.LevelManager level = Level.LevelManager.Current;
            if (level != null && level.LevelLoadout.Count > 0)
            {
                foreach (MedicationData m in level.LevelLoadout)
                    if (m != null && !loadout.Contains(m)) loadout.Add(m);
                selectedIndex = Mathf.Clamp(selectedIndex, 0, Mathf.Max(0, loadout.Count - 1));
                NotifyChanged();
                return;
            }

            foreach (MedicationData m in controller.Config.genericMedications)
            {
                if (m != null && !loadout.Contains(m)) loadout.Add(m);
            }

            MedicationData regional = GameSession.CurrentSystem != null
                ? GameSession.CurrentSystem.regionalMedication
                : fallbackRegionalMedication;

            if (regional != null && !loadout.Contains(regional)) loadout.Add(regional);

            // Medicamento propio del nivel: toma el lugar de un genérico que ahí no sirve.
            Level.LevelManager stage = Level.LevelManager.Current;
            if (stage != null && stage.LevelMedication != null && !loadout.Contains(stage.LevelMedication))
            {
                int slot = stage.ReplacesMedication != null ? loadout.IndexOf(stage.ReplacesMedication) : -1;
                if (slot >= 0) loadout[slot] = stage.LevelMedication;
                else loadout.Add(stage.LevelMedication);
            }

            selectedIndex = Mathf.Clamp(selectedIndex, 0, Mathf.Max(0, loadout.Count - 1));
            NotifyChanged();
        }

        public void CycleMedication(int step)
        {
            if (loadout.Count == 0) return;
            SelectMedication((selectedIndex + step + loadout.Count) % loadout.Count);
        }

        public void SelectMedication(int index)
        {
            if (index < 0 || index >= loadout.Count) return;
            if (index != selectedIndex) PracticeHistory.Used(Practice.Switch);
            selectedIndex = index;
            NotifyChanged();
        }

        private void NotifyChanged()
        {
            if (Current != null)
            {
                if (tintedArm != null) tintedArm.color = Current.color;
                if (medicationColorParts != null)
                    foreach (SpriteRenderer part in medicationColorParts)
                        if (part != null) part.color = Current.color;
            }
            MedicationChanged?.Invoke(Current);
        }

        /// <summary>Recompensa del parry: el siguiente disparo sale al instante.</summary>
        public void ResetCooldown() => fireCooldown = 0f;

        // ---------------------------------------------------------------- ataque

        /// <summary>Dispara, o da un cuchillazo si hay un enemigo pegado. 'pressed' = se acaba de presionar.</summary>
        public void TryAttack(Vector2 aim, bool crouching, bool pressed)
        {
            if (Suppressed) return;
            if (TryStab(crouching)) return;
            TryShoot(aim, crouching);
        }

        private bool TryStab(bool crouching)
        {
            if (meleeCooldown > 0f) return false;
            PlayerConfig c = controller.Config;
            CharacterMotor2D motor = controller.Motor;

            float height = crouching ? 0.5f : 0.95f;
            Vector2 center = motor.Position + new Vector2(motor.Facing * c.meleeReach * 0.5f, height);
            Rect area = HitMath.FromCenter(center, new Vector2(c.meleeReach, crouching ? 0.9f : 1.5f));

            Hurtbox.QueryRect(Team.Enemy, area, meleeHits);
            if (meleeHits.Count == 0) return false;

            foreach (Hurtbox h in meleeHits)
            {
                DamageInfo info = DamageInfo.Create(c.meleeDamage, DamageKind.Melee, Team.Player, motor.Position);
                info.knockback = c.meleeKnockback;
                HitResult result = h.Damageable.ApplyDamage(info);
                if (result.Landed && controller.Bombs != null) controller.Bombs.OnMeleeDamage(result.damageDealt);
            }

            meleeCooldown = c.meleeCooldown;
            fireCooldown = Mathf.Max(fireCooldown, c.meleeCooldown * 0.5f);
            Stabbed?.Invoke();
            return true;
        }

        public bool TryShoot(Vector2 aim, bool crouching)
        {
            if (Suppressed) return false;
            if (fireCooldown > 0f || pool == null || Current == null) return false;
            PlayerConfig c = controller.Config;
            int shots = 1 + Mathf.Max(0, ExtraShots);
            // La nave dispara DOBLE (dos cápsulas paralelas por cada dirección): 2 normal, 6 con el triple disparo.
            bool twin = controller.IsFlying;
            float fireMul = Current.fireIntervalMultiplier > 0f ? Current.fireIntervalMultiplier : 1f;
            // Las cápsulas que disparan más seguido (el chorro del mucolítico) pueden tener más en el aire.
            if (pool.CountActive >= Mathf.CeilToInt(c.maxActiveCapsules * shots * (twin ? 2 : 1) / Mathf.Clamp(fireMul, 0.3f, 1f))) return false;

            CharacterMotor2D motor = controller.Motor;
            Vector2 shoulder = motor.Position + new Vector2(0f, controller.MuzzleHeight);
            Vector2 dir = aim.sqrMagnitude > 0.01f ? aim.normalized : new Vector2(motor.Facing, 0f);
            if (MobileInput.Enabled && MobileInput.Driving && MobileSettings.Assist > 0 && !controller.IsFlying)
                dir = Assist(shoulder, dir, c.capsuleRange * RangeMultiplier * Positive(Current.rangeMultiplier));
            Vector2 origin = shoulder + dir * c.muzzleForward * controller.Size;

            LaunchBarrels(origin, dir, twin);
            // Abanico: una arriba y una abajo, luego otra más abierta de cada lado...
            for (int i = 1; i < shots; i++)
            {
                float angle = SpreadDegrees * ((i + 1) / 2) * (i % 2 == 1 ? 1f : -1f);
                LaunchBarrels(origin, (Vector2)(Quaternion.Euler(0f, 0f, angle) * dir), twin);
            }

            fireCooldown = c.fireInterval * Mathf.Max(0.2f, fireMul);
            CombatAudio sounds = CombatAudio.Instance;
            Sfx.Play(Sfx.FireSound(Current), sounds != null ? sounds.fireVolume : 0.45f, sounds != null ? sounds.pitchJitter : 0.06f);
            if (controller.IsLocked && !controller.IsFlying && (PracticeGate.Active == null || !PracticeGate.Active.Teaching(Practice.Aim)))
                PracticeHistory.Used(Practice.Aim);
            Fired?.Invoke();
            return true;
        }

        /// <summary>Una cápsula, o dos paralelas (una arriba y otra abajo de la línea de tiro) si es la nave.</summary>
        private void LaunchBarrels(Vector2 origin, Vector2 dir, bool twin)
        {
            if (!twin)
            {
                Launch(origin, dir, 1f);
                return;
            }
            Vector2 side = new Vector2(-dir.y, dir.x) * (0.22f * controller.Size);
            Launch(origin + side, dir, 1f);
            Launch(origin - side, dir, 1f);
        }

        /// <summary>Una cápsula del medicamento actual desde cualquier lugar (los linfocitos aliados de la nave la usan).</summary>
        public bool FireFrom(Vector2 origin, Vector2 dir, float damageScale)
        {
            if (pool == null || Current == null || dir.sqrMagnitude < 0.0001f) return false;
            Launch(origin, dir.normalized, damageScale);
            return true;
        }

        private void Launch(Vector2 origin, Vector2 dir, float damageScale)
        {
            PlayerConfig c = controller.Config;
            MedicationData m = Current;
            float speed = c.capsuleSpeed * Positive(m.speedMultiplier);
            float range = c.capsuleRange * RangeMultiplier * Positive(m.rangeMultiplier);
            if (Carrier != Vector2.zero)
            {
                // El alcance se mide desde la tabla: el recorrido en el mundo crece (o se acorta) en la misma proporción.
                Vector2 real = dir * speed + Carrier;
                float realSpeed = Mathf.Max(0.5f, real.magnitude);
                range *= realSpeed / Mathf.Max(0.01f, speed);
                dir = real / realSpeed;
                speed = realSpeed;
            }
            Projectile capsule = pool.Get();
            // Cada medicamento tiene su estilo (MedicationData, "Cómo dispara"): velocidad, alcance, tamaño, perfora...
            capsule.Launch(new ProjectileShot
            {
                origin = origin,
                direction = dir,
                speed = speed,
                range = range,
                damage = c.capsuleDamage * damageScale * Positive(m.damageMultiplier),
                knockback = c.capsuleKnockback * Positive(m.knockbackMultiplier),
                radius = 0.18f * Positive(m.radiusMultiplier),
                sourceTeam = Team.Player,
                targetTeam = Team.Enemy,
                medication = m,
                color = m.color,
                groundMask = groundMask,
                pierce = m.pierce,
                chain = m.chain,
                splashRadius = m.splashRadius,
                splashFactor = m.splashFactor,
                stunTime = m.stunTime
            }, p => pool.Release(p));
        }

        private Vector2 Assist(Vector2 origin, Vector2 aim, float range)
        {
            float cone = MobileSettings.Assist == 1 ? 6f : 12f;
            Vector2 chosen = aim;
            foreach (var target in Hurtbox.All)
            {
                if (!target.IsAlive || !target.TryGetComponent<HealingKnight.Gameplay.Enemies.EnemyBrain>(out _)) continue;
                Vector2 offset = target.Center - origin;
                float angle = Vector2.Angle(aim, offset);
                if (angle >= cone || offset.sqrMagnitude > range * range || Physics2D.Linecast(origin,target.Center,groundMask)) continue;
                cone = angle;
                chosen = offset.normalized;
            }
            return Vector2.Lerp(aim,chosen,MobileSettings.Assist == 1 ? .45f : .8f).normalized;
        }

        private static float Positive(float value) => value > 0f ? value : 1f;

        private void OnDrawGizmosSelected()
        {
            if (controller == null || controller.Config == null || controller.Motor == null) return;
            PlayerConfig c = controller.Config;
            Vector2 center = controller.Motor.Position + new Vector2(controller.Motor.Facing * c.meleeReach * 0.5f, 0.95f);
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.6f);
            Gizmos.DrawWireCube(center, new Vector3(c.meleeReach, 1.5f, 0f));
        }
    }
}
