using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// CORAZÓN de vida en las peleas contra jefes: cuando el jefe baja al 66% y al 33% de su vida (los cambios de fase),
    /// aparece un corazón flotando entre tú y el jefe. Cura un poco y desaparece si no lo agarras a tiempo:
    /// ir por él es un riesgo que tú decides.
    /// Se agrega solo a cualquier jefe que avise que empezó su pelea (GameplayEvents.BossStarted).
    /// Dibujo: Resources/Items/Corazon_Vida (si existe); si no, el corazón del HUD.
    /// </summary>
    public class BossHeart : MonoBehaviour
    {
        private const float Heal = 25f;
        private const float Lifetime = 9f;
        private static readonly float[] Thresholds = { 0.66f, 0.33f };
        private static BossHeart active;

        private EnemyHealth boss;
        private int next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            active = null;
            GameplayEvents.BossStarted += OnBossStarted;
        }

        private static void OnBossStarted(string bossName, EnemyHealth health)
        {
            if (health == null || health.Data == null) return;
            // Un solo vigilante por pelea (la Rabia, por ejemplo, avisa por cada virión).
            if (active != null && active.boss != null && active.boss.IsAlive) return;
            if (!health.TryGetComponent(out active)) active = health.gameObject.AddComponent<BossHeart>();
            active.boss = health;
        }

        private void Update()
        {
            if (boss == null || !boss.IsAlive || next >= Thresholds.Length) return;
            if (boss.Health01 > Thresholds[next]) return;
            next++;
            Spawn();
        }

        private void Spawn()
        {
            PlayerController player = PlayerController.Current;
            if (player == null || !player.Health.IsAlive) return;
            Vector2 from = player.Position;
            float x = Mathf.Lerp(from.x, boss.transform.position.x, 0.55f);
            x = Mathf.Clamp(x, WalkableArea.MinX + 1f, WalkableArea.MaxX - 1f);
            Vector2 at = new Vector2(x, from.y + (player.IsFlying ? 0f : 2.3f));

            var go = new GameObject("Corazón de vida");
            go.transform.position = at;
            var art = new GameObject("Dibujo").transform;
            art.SetParent(go.transform, false);
            Sprite sprite = WeaponArt.Load("Items/Corazon_Vida");
            if (sprite == null) sprite = WeaponArt.Load("HUD/Icono_Corazon");
            if (sprite != null) CodeSprites.AddArt(art, sprite, 0.95f, 60, Vector2.zero, "Corazón");
            CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(1f, 0.35f, 0.45f, 0.28f), 59, Vector2.zero, Vector2.one * 1.5f, "Brillo");
            go.AddComponent<HealPickup>().Configure(art, Heal, 0, "NODO: ¡Un corazón! +Vida");
            go.AddComponent<Fade>();
            Effects.ParticleFX.Heal(at);
            Audio.Sfx.Effect("Recoger_Vida", 0.5f);
        }

        /// <summary>Parpadea al final y se va si nadie lo agarró.</summary>
        private class Fade : MonoBehaviour
        {
            private float age;
            private SpriteRenderer[] renderers;

            private void Start() => renderers = GetComponentsInChildren<SpriteRenderer>();

            private void Update()
            {
                age += Time.deltaTime;
                if (age >= Lifetime) { Destroy(gameObject); return; }
                bool show = age < Lifetime - 2.5f || Mathf.Repeat(age * 8f, 1f) < 0.6f;
                foreach (SpriteRenderer r in renderers) if (r != null) r.enabled = show;
            }
        }
    }
}
