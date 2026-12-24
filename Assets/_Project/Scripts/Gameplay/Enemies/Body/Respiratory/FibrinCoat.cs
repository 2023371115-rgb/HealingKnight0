using System;
using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Level;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// CUBIERTA DE FIBRINA prestada (interacción AureusFibrina): el S. aureus con coagulasa envuelve a los S. aureus
    /// comunes cercanos. Mientras dure, reciben menos daño. Se quita sola, o cuando el élite muere.
    /// Encadena el DamageScale que ya tuviera el enemigo y lo devuelve al quitarse.
    /// </summary>
    public class FibrinCoat : MonoBehaviour
    {
        private static readonly List<FibrinCoat> active = new List<FibrinCoat>();
        private EnemyHealth health;
        private Func<DamageInfo, float> previous;
        private float left, scale = 0.5f;
        private SpriteRenderer ring;

        public object Owner { get; private set; }
        public float DamageMultiplier => scale;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => active.Clear();

        public static int CountFrom(object owner)
        {
            int n = 0;
            foreach (FibrinCoat c in active) if (c != null && c.Owner == owner) n++;
            return n;
        }

        /// <summary>Cubre a 'target' (o le renueva la cubierta). Devuelve null si no se pudo.</summary>
        public static FibrinCoat Apply(EnemyHealth target, object owner, float damageMultiplier, float seconds)
        {
            if (target == null || !target.IsAlive) return null;
            FibrinCoat coat = target.GetComponent<FibrinCoat>();
            if (coat == null)
            {
                coat = target.gameObject.AddComponent<FibrinCoat>();
                coat.health = target;
                coat.previous = target.DamageScale;
                coat.scale = Mathf.Clamp(damageMultiplier, 0.05f, 1f);
                target.DamageScale = coat.Scale;
                Transform t = target.transform;
                coat.ring = CodeSprites.Add(t, CodeSprites.Ring, new Color(0.95f, 0.92f, 0.8f, 0.85f), 40, new Vector2(0f, 0.6f), Vector2.one * 1.7f, "CubiertaFibrina");
            }
            coat.Owner = owner;
            coat.left = Mathf.Max(coat.left, seconds);
            return coat;
        }

        /// <summary>Quita todas las cubiertas que puso ese dueño.</summary>
        public static void RemoveFrom(object owner)
        {
            for (int i = active.Count - 1; i >= 0; i--)
                if (active[i] != null && active[i].Owner == owner) active[i].Remove();
        }

        private float Scale(DamageInfo info) => (previous != null ? previous(info) : 1f) * scale;

        private void OnEnable() => active.Add(this);

        private void OnDisable()
        {
            active.Remove(this);
            if (health != null && health.DamageScale == (Func<DamageInfo, float>)Scale) health.DamageScale = previous;
        }

        public void Remove()
        {
            if (ring != null) Destroy(ring.gameObject);
            Destroy(this);
        }

        private void Update()
        {
            left -= Time.deltaTime;
            if (left <= 0f || health == null || !health.IsAlive) { Remove(); return; }
            if (ring != null) ring.transform.localScale = Vector3.one * (1.7f + Mathf.Sin(Time.time * 4f) * 0.06f);
        }
    }
}
