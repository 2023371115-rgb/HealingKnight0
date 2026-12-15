using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Combat;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    // Dianas escalonadas: la primera intercepta el arco, las siguientes reciben perforación,
    // saltos de cadena y efectos de suelo. Nunca registran una muerte.
    public class PracticeTarget : MonoBehaviour, IDamageable
    {
        private PracticeGate gate;
        private SpriteRenderer ring;
        private float flash;
        public Team Team => Team.Enemy;
        public bool IsAlive => gate != null && gate.SuppliesBombs;

        public static void Create(PracticeGate gate, Vector2 offset)
        {
            var target = new GameObject("Diana de bomba").AddComponent<PracticeTarget>();
            target.gate = gate;
            target.transform.SetParent(gate.transform, false);
            target.transform.localPosition = offset;
            target.ring = CodeSprites.Add(target.transform, CodeSprites.Ring, Color.white, 26,
                Vector2.up * 1.9f, Vector2.one * 1.4f);
            target.gameObject.AddComponent<Hurtbox>().SetBox(Vector2.up * 1.9f, new Vector2(1.4f, 4f));
        }

        private void Update()
        {
            ring.enabled = IsAlive || Time.time < flash;
            ring.color = Time.time < flash ? Color.yellow : Color.white;
        }

        public HitResult ApplyDamage(DamageInfo info)
        {
            if (!IsAlive || !info.fromBomb || info.medication == null) return HitResult.Ignored;
            flash = Time.time + 0.5f;
            gate.BombHit(info.medication);
            return new HitResult { outcome = HitOutcome.Damaged };
        }
    }
}
