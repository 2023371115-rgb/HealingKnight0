using HealingKnight.Core.Damage;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// Una CÉLULA infectada por el VSR (parte del minijefe). Recibe los golpes y se los pasa al VsrBoss, que lleva la
    /// vida compartida de su grupo (FusionPool).
    /// </summary>
    public class SyncytialUnit : MonoBehaviour, IDamageable
    {
        public VsrBoss Owner { get; private set; }
        public int UnitId { get; private set; }
        public SpriteRenderer Body { get; private set; }
        public Team Team => Team.Enemy;
        public bool IsAlive => Owner != null && Owner.UnitAlive(UnitId);

        public void Bind(VsrBoss owner, int unitId, SpriteRenderer body)
        {
            Owner = owner;
            UnitId = unitId;
            Body = body;
        }

        public HitResult ApplyDamage(DamageInfo info) => Owner != null ? Owner.DamageUnit(this, info) : HitResult.Ignored;
    }
}
