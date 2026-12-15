using HealingKnight.Core.Damage;
using UnityEngine;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>
    /// El NÚCLEO morado del Homúnculo: su punto débil. Es un blanco aparte (con su propia zona de golpe, arriba del
    /// cuerpo) que pasa el daño a la vida del jefe, pero completo (el resto del cuerpo recibe la mitad).
    /// Lo crea y lo mueve <see cref="HomunculusBoss"/>.
    /// </summary>
    public class HomunculusCore : MonoBehaviour, IDamageable
    {
        private HomunculusBoss boss;

        public void Bind(HomunculusBoss owner) => boss = owner;

        public Team Team => Team.Enemy;
        public bool IsAlive => boss != null && boss.CoreTargetable;

        public HitResult ApplyDamage(DamageInfo info) => boss != null ? boss.HitCore(info) : HitResult.Ignored;
    }
}
