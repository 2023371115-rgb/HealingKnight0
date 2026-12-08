using System;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Hazards;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>Última oleada de la Nariz: el estornudo arranca al rinovirus del cornete.</summary>
    [RequireComponent(typeof(EnemyHealth), typeof(Hurtbox))]
    public class RinovirusCornete : MonoBehaviour
    {
        private enum State { Perch, Compress, Bounce, Spit, WaitForSneeze, Drop, Exposed, Defeated }

        private const float PerchHeight = 3.25f;
        private const float BounceHeight = 1.05f;
        private const float ExposedTime = 2.15f;
        private static readonly Color Outline = new Color(0.23f, 0.08f, 0.23f);

        private EnemyHealth health;
        private Hurtbox hurtbox;
        private SpriteRenderer art;
        private Sprite[] poses;
        private MucusCannon mucus;
        private WindBlast wind;
        private GameObject arenaProps;
        private State state;
        private float floor, left, right, age, duration;
        private bool onRight, hitDuringBounce, bossBarOpen;
        private Vector2 origin;

        private float PerchX => onRight ? right : left;
        private Vector2 Position => transform.position;

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            hurtbox = GetComponent<Hurtbox>();
        }

        private void OnEnable() => health.Died += OnDied;
        private void OnDisable() => health.Died -= OnDied;

        private void Start()
        {
            floor = transform.position.y;
            left = WalkableArea.MinX + 1.65f;
            right = WalkableArea.MaxX - 1.65f;
            onRight = Position.x >= (left + right) * 0.5f;
            transform.position = new Vector2(PerchX, floor + PerchHeight);
            BuildArt();
            BuildArenaProps();
            health.DamageScale = _ => state == State.Exposed ? 1.45f : 0.28f;
            Enter(State.Perch, 0.85f);
            GameplayEvents.RaiseBossStarted("RINOVIRUS DEL CORNETE", health);
            bossBarOpen = true;
            GameplayEvents.RaiseMessage("NODO: Salta el rebote y pisa el moco. Cuando venga el estornudo, agáchate detrás del cornete.");
        }

        private void BuildArt()
        {
            poses = Resources.LoadAll<Sprite>("RinovirusCornete/Rinovirus");
            Array.Sort(poses, (a, b) => string.CompareOrdinal(a.name, b.name));
            art = poses.Length == 6
                ? CodeSprites.AddArt(transform, poses[0], 2.65f, 28, Vector2.zero)
                : CodeSprites.Add(transform, CodeSprites.Circle, new Color(0.72f, 0.25f, 0.9f), 28,
                    Vector2.zero, new Vector2(2.4f, 2.1f));
            health.SetFlashRenderers(art);
        }

        private void BuildArenaProps()
        {
            arenaProps = new GameObject("Refugio y estornudo del cornete");
            mucus = arenaProps.AddComponent<MucusCannon>();
            mucus.SetManualFire();
            wind = arenaProps.AddComponent<WindBlast>();
            wind.ConfigureEncounterSneeze(WalkableArea.MinX, WalkableArea.MaxX);
            wind.GustStarted += OnGust;

            float x = Mathf.Lerp(left, right, 0.52f);
            var fold = new GameObject("Pliegue nasal");
            fold.transform.SetParent(arenaProps.transform, false);
            fold.transform.position = new Vector2(x, floor);
            fold.layer = PhysicsLayers.Ground;
            var box = fold.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.05f, 0.88f);
            box.offset = new Vector2(0f, 0.44f);
            CodeSprites.Add(fold.transform, CodeSprites.Circle, Outline, 2,
                new Vector2(0f, 0.43f), new Vector2(1.26f, 1.05f));
            CodeSprites.Add(fold.transform, CodeSprites.Circle, new Color(0.66f, 0.24f, 0.48f), 3,
                new Vector2(0f, 0.45f), new Vector2(1.12f, 0.91f));
            CodeSprites.Add(fold.transform, CodeSprites.Circle, new Color(0.95f, 0.5f, 0.67f), 4,
                new Vector2(0.13f, 0.62f), new Vector2(0.42f, 0.12f));

            var shelter = new GameObject("Refugio detrás del pliegue");
            shelter.transform.SetParent(arenaProps.transform, false);
            shelter.transform.position = new Vector2(x - 1.2f, floor);
            shelter.AddComponent<WindAnchor>().Configure(1.55f, 0.85f);

            foreach (float hairX in new[] { left - 0.45f, right + 0.45f })
            {
                var hair = new GameObject("Pelo nasal");
                hair.transform.SetParent(arenaProps.transform, false);
                hair.transform.position = new Vector2(hairX, floor);
                hair.AddComponent<NasalHair>().Configure(1.65f, null);
            }
        }

        private void Update()
        {
            if (state == State.Defeated) return;
            age += Time.deltaTime;
            float k = duration > 0f ? Mathf.Clamp01(age / duration) : 0f;

            switch (state)
            {
                case State.Perch:
                    transform.position = Vector2.Lerp(origin, new Vector2(PerchX, floor + PerchHeight), k);
                    if (k >= 1f)
                    {
                        Enter(State.Compress, 0.55f);
                        Sfx.EffectAt("Tos_Inhala", Position, 0.55f);
                    }
                    break;
                case State.Compress:
                    transform.position = Vector2.Lerp(origin, new Vector2(PerchX, floor + BounceHeight), k);
                    if (k >= 1f)
                    {
                        onRight = !onRight;
                        hitDuringBounce = false;
                        Enter(State.Bounce, 0.75f);
                    }
                    break;
                case State.Bounce:
                    transform.position = new Vector2(Mathf.Lerp(origin.x, PerchX, k), floor + BounceHeight + Mathf.Sin(k * Mathf.PI) * 0.5f);
                    HitOnBounce();
                    if (k >= 1f) Enter(State.Spit, 0.72f);
                    break;
                case State.Spit:
                    transform.position = Vector2.Lerp(origin, new Vector2(PerchX, floor + PerchHeight), k);
                    if (k >= 1f) SpitMucus();
                    break;
                case State.WaitForSneeze:
                    if (k >= 1f)
                    {
                        wind.TriggerSneeze();
                        duration = 0f; // el viento avisa cuándo desprenderse
                    }
                    break;
                case State.Drop:
                    Vector2 landing = new Vector2(Mathf.Lerp(left, right, onRight ? 0.66f : 0.34f), floor + 0.65f);
                    transform.position = Vector2.Lerp(origin, landing, k * k);
                    if (k >= 1f)
                    {
                        Sfx.EffectAt("Moco_Splat", Position, 0.55f);
                        Enter(State.Exposed, ExposedTime);
                    }
                    break;
                case State.Exposed:
                    if (k >= 1f) Enter(State.Perch, 0.9f);
                    break;
            }
        }

        private void Enter(State next, float seconds)
        {
            state = next;
            age = 0f;
            duration = seconds;
            origin = Position;
            int frame = next switch
            {
                State.Compress => 1,
                State.Bounce => 2,
                State.Spit => 3,
                State.Drop => 4,
                State.Exposed or State.Defeated => 5,
                _ => 0
            };
            if (poses.Length == 6) art.sprite = poses[frame];
            art.flipX = next == State.Bounce ? PerchX > Position.x : next == State.Spit && onRight;
            Vector2 size = next switch
            {
                State.Bounce => new Vector2(2.35f, 0.95f),
                State.Exposed or State.Defeated => new Vector2(2f, 0.95f),
                _ => new Vector2(1.9f, 1.55f)
            };
            hurtbox.SetBox(Vector2.zero, size);
        }

        private void HitOnBounce()
        {
            if (hitDuringBounce) return;
            PlayerController player = PlayerController.Current;
            if (player == null || !player.TryGetComponent(out Hurtbox box) || !box.IsAlive || !box.OverlapsRect(hurtbox.WorldRect)) return;
            hitDuringBounce = true;
            DamageInfo info = DamageInfo.Create(12f, DamageKind.Contact, Team.Enemy, Position);
            info.knockback = 5f;
            box.Damageable.ApplyDamage(info);
        }

        private void SpitMucus()
        {
            Vector2 from = Position + new Vector2(onRight ? -0.58f : 0.58f, 0.08f);
            PlayerController player = PlayerController.Current;
            float aim = player != null ? player.Position.x : (left + right) * 0.5f;
            for (int i = 0; i < 2; i++)
            {
                float x = Mathf.Clamp(aim + (i == 0 ? -1.7f : 1.7f), left, right);
                mucus.LaunchAt(from, new Vector2(x, floor + 0.25f));
            }
            Enter(State.WaitForSneeze, 1.45f);
        }

        private void OnGust()
        {
            if (state == State.WaitForSneeze) Enter(State.Drop, 0.4f);
        }

        private void OnDied(EnemyHealth _)
        {
            Enter(State.Defeated, 0f);
            EndEncounter();
        }

        private void OnDestroy() => EndEncounter();

        private void EndEncounter()
        {
            if (wind != null)
            {
                wind.GustStarted -= OnGust;
                wind.enabled = false;
            }
            if (arenaProps != null) Destroy(arenaProps);
            if (!bossBarOpen) return;
            bossBarOpen = false;
            GameplayEvents.RaiseBossEnded();
        }
    }
}
