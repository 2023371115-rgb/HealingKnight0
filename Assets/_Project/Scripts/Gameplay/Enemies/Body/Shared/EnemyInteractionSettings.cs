using System;
using System.Collections.Generic;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    public enum InteractionKind
    {
        /// <summary>El polen cercano (también el polen común del nivel) le sube la irritación al mastocito.</summary>
        MastocitoPolen,
        /// <summary>S. aureus con coagulasa arma muros de fibrina y cubre a los S. aureus comunes cercanos.</summary>
        AureusFibrina,
        /// <summary>El VSR fusiona a sus células infectadas (y, si se permite, a virus comunes cercanos).</summary>
        VsrFusion,
        /// <summary>La tuberculosis se refugia en sus estructuras de granuloma.</summary>
        TuberculosisGranuloma,
        /// <summary>La Leishmania infecta a los macrófagos aliados.</summary>
        LeishmaniaMacrofago,
        /// <summary>El dengue altera el escenario vascular (fugas en las paredes, charcos persistentes).</summary>
        DengueVascular
    }

    [Serializable]
    public class InteractionRule
    {
        public InteractionKind kind;
        public bool enabled = true;
        [Tooltip("Distancia a la que actúa.")]
        public float radius = 6f;
        [Tooltip("Qué tan fuerte (multiplica el efecto).")]
        public float strength = 1f;
        [Tooltip("Tope de cosas que puede crear o afectar a la vez (evita acumular entidades).")]
        public int maxEntities = 6;
        [Tooltip("Para VSR: también puede fusionar virus comunes cercanos.")]
        public bool includeCommonEnemies;
        [TextArea] public string description;
    }

    /// <summary>
    /// INTERACCIONES entre enemigos y escenario (opcionales, se configuran en el inspector). El asset vive en
    /// Resources/EnemyInteractions; si no existe se usan los valores por omisión. Cada regla tiene tope de entidades
    /// para que nada se acumule.
    /// </summary>
    [CreateAssetMenu(menuName = "Healing Knight/Interacciones de enemigos", fileName = "EnemyInteractions")]
    public class EnemyInteractionSettings : ScriptableObject
    {
        public const string ResourcePath = "EnemyInteractions";

        public List<InteractionRule> rules = new List<InteractionRule>();

        private static EnemyInteractionSettings current;
        private static bool loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            current = null;
            loaded = false;
        }

        public static EnemyInteractionSettings Current
        {
            get
            {
                if (!loaded)
                {
                    loaded = true;
                    if (current == null) current = Resources.Load<EnemyInteractionSettings>(ResourcePath);
                }
                return current;
            }
        }

        /// <summary>Para pruebas o modos especiales: usa estos ajustes (null = volver a los del proyecto).</summary>
        public static void Override(EnemyInteractionSettings settings)
        {
            current = settings;
            loaded = settings != null;
        }

        public static InteractionRule Get(InteractionKind kind)
        {
            EnemyInteractionSettings s = Current;
            if (s != null && s.rules != null)
                foreach (InteractionRule r in s.rules)
                    if (r != null && r.kind == kind) return r;
            return DefaultRule(kind);
        }

        public static bool Enabled(InteractionKind kind) => Get(kind).enabled;

        public static InteractionRule DefaultRule(InteractionKind kind)
        {
            switch (kind)
            {
                case InteractionKind.MastocitoPolen:
                    return new InteractionRule { kind = kind, radius = 2.2f, strength = 1f, maxEntities = 10,
                        description = "El polen que llega al mastocito le sube la irritación (también el polen común del nivel)." };
                case InteractionKind.AureusFibrina:
                    return new InteractionRule { kind = kind, radius = 7f, strength = 0.5f, maxEntities = 3,
                        description = "Muros de fibrina alrededor del élite y cubierta (mitad de daño) para los S. aureus comunes cercanos." };
                case InteractionKind.VsrFusion:
                    return new InteractionRule { kind = kind, radius = 5f, strength = 1f, maxEntities = 4, includeCommonEnemies = false,
                        description = "Las células infectadas por el VSR se fusionan en sincitios que comparten vida." };
                case InteractionKind.TuberculosisGranuloma:
                    return new InteractionRule { kind = kind, radius = 9f, strength = 1f, maxEntities = 3,
                        description = "La tuberculosis se refugia dentro de sus nódulos de granuloma." };
                case InteractionKind.LeishmaniaMacrofago:
                    return new InteractionRule { kind = kind, radius = 14f, strength = 1f, maxEntities = 4,
                        description = "La Leishmania se esconde dentro de los macrófagos aliados y los usa de refugio." };
                case InteractionKind.DengueVascular:
                    return new InteractionRule { kind = kind, radius = 9f, strength = 1f, maxEntities = 6,
                        description = "El dengue abre fugas en las paredes del vaso y deja charcos de plasma que dañan." };
                default:
                    return new InteractionRule { kind = kind };
            }
        }

        /// <summary>Llena la lista con todas las reglas por omisión (lo usa el editor al crear el asset).</summary>
        public void FillDefaults()
        {
            rules.Clear();
            foreach (InteractionKind k in Enum.GetValues(typeof(InteractionKind))) rules.Add(DefaultRule(k));
        }
    }
}
