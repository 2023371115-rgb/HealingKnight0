using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>
    /// CLON de la MITOSIS del Homúnculo: una bolita de sus células con patitas. Sale volando de un lado del jefe, cae y
    /// camina de REGRESO a la masa; si llega, el jefe se cura un poco. Hay que reventarlos antes (2 cápsulas).
    /// Sin jefe (en el pasillo de entrada o en la sala de las amígdalas) es un "cazador": camina hacia ti y muerde.
    /// El dibujo (Art/Jefes/Homunculo/Clon_*.png) mira a la derecha.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class HomunculusClone : MonoBehaviour
    {
        private static readonly List<HomunculusClone> all = new List<HomunculusClone>();
        public static int Count => all.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => all.Clear();

        /// <summary>Quita todos los clones de golpe (el jefe se va a la metástasis o el jugador reaparece).</summary>
        public static void ClearAll()
        {
            for (int i = all.Count - 1; i >= 0; i--)
                if (all[i] != null) Destroy(all[i].gameObject);
            all.Clear();
        }

        [SerializeField] private SpriteRenderer art;
        [SerializeField] private Sprite walk1, walk2, hurt, pop;
        [SerializeField] private float speed = 1.7f;
        [SerializeField] private float contactDamage = 6f;

        private EnemyHealth health;
        private HomunculusBoss boss;
        private bool hunter, flying, started;
        private float floorY, speedMul = 1f, hurtTimer, contactCooldown, walkTime;
        private Vector2 flyFrom, flyTo;
        private float flyT, flyTime = 0.7f;
        private int facing = 1;

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            health.Hit += OnHit;
            health.Died += OnDied;
        }

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        private void OnDestroy()
        {
            if (health == null) return;
            health.Hit -= OnHit;
            health.Died -= OnDied;
        }

        /// <summary>Sale disparado de 'from' y cae en 'landX'; luego camina hacia el jefe. 'speedMultiplier' 2 = fase 2.</summary>
        public void Launch(HomunculusBoss owner, Vector2 from, float landX, float floor, float speedMultiplier)
        {
            boss = owner;
            hunter = owner == null;
            floorY = floor;
            speedMul = speedMultiplier;
            flyFrom = from;
            flyTo = new Vector2(landX, floor);
            flyT = 0f;
            flying = true;
            started = true;
            transform.position = new Vector3(from.x, from.y, 0f);
        }

        /// <summary>Cazador (sin jefe): camina hacia el jugador y muerde.</summary>
        public void Hunt(float floor, float speedMultiplier = 1f)
        {
            boss = null;
            hunter = true;
            floorY = floor;
            speedMul = speedMultiplier;
            started = true;
        }

        private void Start()
        {
            if (started) return;
            // Puesto a mano en la escena (pasillo de entrada): cazador sobre el piso donde está.
            Hunt(transform.position.y);
        }

        private void Update()
        {
            if (health == null || !health.IsAlive) return;
            float dt = Time.deltaTime;
            if (contactCooldown > 0f) contactCooldown -= dt;
            if (hurtTimer > 0f) hurtTimer -= dt;
            Vector2 pos = transform.position;

            if (flying)
            {
                flyT += dt / flyTime;
                float k = Mathf.Clamp01(flyT);
                pos = Vector2.Lerp(flyFrom, flyTo, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 2.4f;
                facing = flyTo.x >= flyFrom.x ? 1 : -1;
                if (k >= 1f)
                {
                    flying = false;
                    pos = flyTo;
                    ParticleFX.Play(ParticleFX.Kind.Burst, pos + Vector2.up * 0.2f, FinalFX.Flesh, 6);
                    BossSfx.At(HomunculusBoss.Bank, "Clon_Cae", pos, 0.6f);
                }
            }
            else
            {
                bool toBoss = !hunter && boss != null && boss.AcceptsClones;
                PlayerController player = FinalFX.AlivePlayer;
                float targetX = toBoss ? boss.transform.position.x : player != null ? player.Position.x : pos.x;
                float dx = targetX - pos.x;
                if (Mathf.Abs(dx) > 0.15f)
                {
                    facing = dx > 0f ? 1 : -1;
                    pos.x += facing * speed * speedMul * dt;
                    walkTime += dt * speedMul;
                }
                pos.y = floorY;
                if (toBoss && Mathf.Abs(pos.x - targetX) <= boss.AbsorbRadius)
                {
                    transform.position = pos;
                    boss.AbsorbClone(this);
                    return;
                }
                pos.x = Mathf.Clamp(pos.x, WalkableArea.MinX + 0.3f, WalkableArea.MaxX - 0.3f);
            }

            transform.position = new Vector3(pos.x, pos.y, 0f);
            Animate();
            TryBite(pos);
        }

        private void Animate()
        {
            if (art == null) return;
            art.transform.localScale = new Vector3(facing, 1f, 1f);
            Sprite s = hurtTimer > 0f && hurt != null ? hurt : ((int)(walkTime * 7f) % 2 == 0 ? walk1 : walk2);
            if (s != null && art.sprite != s) art.sprite = s;
        }

        private void TryBite(Vector2 pos)
        {
            if (contactCooldown > 0f || flying) return;
            if (FinalFX.HitPlayerCircle(pos + Vector2.up * 0.5f, 0.45f, contactDamage, 4f, DamageKind.Contact))
                contactCooldown = 0.9f;
        }

        private void OnHit(DamageInfo info, HitResult result)
        {
            if (result.Landed) hurtTimer = 0.18f;
        }

        private void OnDied(EnemyHealth _)
        {
            flying = false;
            health.DeathAnimTime = 0.12f;
            if (art != null && pop != null) art.sprite = pop;
            ParticleFX.Play(ParticleFX.Kind.Burst, (Vector2)transform.position + Vector2.up * 0.4f, FinalFX.Flesh, 10);
        }
    }
}
