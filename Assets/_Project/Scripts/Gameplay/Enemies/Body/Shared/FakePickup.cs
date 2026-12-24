using System;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// CORAZÓN FALSO (falsos objetos de curación del herpes de la memoria, colonias del S. pyogenes imitador).
    /// Se ve casi igual al corazón de premio, pero con DIFERENCIAS SUTILES para quien se fija: no brilla con destellos,
    /// late a destiempo y cada tanto parpadea con otro tono ('tell'). Tocarlo no cura: hace lo que diga 'OnTouched'.
    /// Se revienta de un disparo.
    /// </summary>
    public class FakePickup : MonoBehaviour, IDamageable
    {
        private Transform art;
        private SpriteRenderer[] fills;
        private Color tellColor;
        private float age, tellEvery = 1.7f, life;
        private bool popped;
        private Action<PlayerController> touched;
        private Action<FakePickup> onPopped;

        public Team Team => Team.Enemy;
        public bool IsAlive => !popped;

        public static FakePickup Spawn(Vector2 at, Color tell, float lifetime, Action<PlayerController> onTouched)
        {
            var go = new GameObject("CorazonFalso");
            go.transform.position = at;
            FakePickup f = go.AddComponent<FakePickup>();
            f.tellColor = tell;
            f.life = lifetime;
            f.touched = onTouched;
            f.BuildArt();
            Hurtbox box = go.AddComponent<Hurtbox>();
            box.SetBox(Vector2.zero, new Vector2(0.9f, 0.9f));
            return f;
        }

        public FakePickup OnPopped(Action<FakePickup> callback) { onPopped = callback; return this; }
        public FakePickup TellEvery(float seconds) { tellEvery = Mathf.Max(0.4f, seconds); return this; }

        private void BuildArt()
        {
            // Misma silueta que el corazón de premio (EliteEnemy.SpawnReward), un poquito más oscuro y sin destellos.
            art = new GameObject("Dibujo").transform;
            art.SetParent(transform, false);
            Color line = new Color(0.25f, 0.02f, 0.08f);
            Color red = new Color(0.93f, 0.22f, 0.33f);
            CodeSprites.Add(art, CodeSprites.Glow, new Color(1f, 0.45f, 0.55f, 0.4f), 18, Vector2.zero, new Vector2(1.8f, 1.8f), "Brillo");
            CodeSprites.Add(art, CodeSprites.Circle, line, 19, new Vector2(-0.2f, 0.12f), new Vector2(0.56f, 0.56f), "BordeIzq");
            CodeSprites.Add(art, CodeSprites.Circle, line, 19, new Vector2(0.2f, 0.12f), new Vector2(0.56f, 0.56f), "BordeDer");
            SpriteRenderer tip = CodeSprites.Add(art, CodeSprites.Square, line, 19, new Vector2(0f, -0.1f), new Vector2(0.58f, 0.58f), "BordePunta");
            tip.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            SpriteRenderer l = CodeSprites.Add(art, CodeSprites.Circle, red, 20, new Vector2(-0.2f, 0.12f), new Vector2(0.46f, 0.46f), "Izq");
            SpriteRenderer r = CodeSprites.Add(art, CodeSprites.Circle, red, 20, new Vector2(0.2f, 0.12f), new Vector2(0.46f, 0.46f), "Der");
            SpriteRenderer p = CodeSprites.Add(art, CodeSprites.Square, red, 20, new Vector2(0f, -0.1f), new Vector2(0.48f, 0.48f), "Punta");
            p.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            fills = new[] { l, r, p };
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (life > 0f && age >= life) { Destroy(gameObject); return; }
            if (art == null) return;
            // Late a destiempo (el de verdad flota parejo) y cada tanto parpadea con su color verdadero.
            float bob = Mathf.Sin(age * 2f) * 0.15f + Mathf.Sin(age * 5.3f) * 0.04f;
            art.localPosition = new Vector3(0f, bob, 0f);
            bool tell = Mathf.Repeat(age, tellEvery) < 0.18f;
            Color red = new Color(0.93f, 0.22f, 0.33f);
            foreach (SpriteRenderer s in fills) if (s != null) s.color = tell ? tellColor : red;
            PlayerController player = PlayerController.Current;
            if (player == null || !player.Health.IsAlive) return;
            if (((Vector2)art.position - player.Motor.Center).sqrMagnitude > 0.9f) return;
            touched?.Invoke(player);
            Pop();
        }

        public void Pop()
        {
            if (popped) return;
            popped = true;
            ParticleFX.Play(ParticleFX.Kind.Burst, transform.position, tellColor, 10);
            onPopped?.Invoke(this);
            Destroy(gameObject);
        }

        public HitResult ApplyDamage(DamageInfo info)
        {
            if (popped || info.sourceTeam != Team.Player) return HitResult.Ignored;
            Pop();
            return new HitResult { outcome = HitOutcome.Killed, effectiveness = Effectiveness.Effective, damageDealt = info.amount };
        }
    }
}
