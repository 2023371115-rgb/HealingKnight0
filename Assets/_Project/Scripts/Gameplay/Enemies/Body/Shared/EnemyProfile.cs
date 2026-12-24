using System;
using System.Collections.Generic;
using HealingKnight.Core.Combat;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    public enum EnemyRank { Elite, MiniBoss }
    public enum BodySystem { Digestivo, Respiratorio, Nervioso, Circulatorio }

    /// <summary>
    /// Qué hace un medicamento con este enemigo ADEMÁS del daño. El daño sigue saliendo del sistema de siempre
    /// (EnemyData.weaknesses + EffectivenessTable): esto solo agrega efectos que no son "quitar vida".
    /// </summary>
    public enum MedicationResponse
    {
        /// <summary>Solo el daño normal.</summary>
        DamageOnly,
        /// <summary>Le baja la resistencia (armadura, cápsula, membrana).</summary>
        ReduceResistance,
        /// <summary>Corta lo que está haciendo.</summary>
        Interrupt,
        /// <summary>Apaga sus efectos un rato (el antihistamínico bloquea la histamina del mastocito).</summary>
        DisableEffects,
        /// <summary>Su defensa queda más débil un rato.</summary>
        WeakenDefense,
        /// <summary>Bloquea una habilidad (el anticonvulsivo bloquea las convulsiones).</summary>
        BlockAbility,
        /// <summary>Frena la propagación (el oseltamivir deja salir menos virus; el antiviral frena la fusión del VSR).</summary>
        ReduceSpread,
        /// <summary>Le cambia un estado (el antiinflamatorio baja la inflamación).</summary>
        ModifyState,
        /// <summary>Cuenta como dosis de un tratamiento que hay que completar (tuberculosis).</summary>
        CompleteTreatment,
        /// <summary>NO se debe usar con este enemigo (dengue: aspirina e ibuprofeno). Lo empeora.</summary>
        Contraindicated
    }

    [Serializable]
    public class MedicationEffect
    {
        public MedicationData medication;
        public MedicationResponse response = MedicationResponse.DamageOnly;
        [Tooltip("Qué tanto (depende de la respuesta: segundos extra, cuánto baja, etc.).")]
        public float strength = 1f;
        [Tooltip("Segundos que dura el efecto.")]
        public float duration = 5f;
        [TextArea] public string note;
    }

    /// <summary>Un ataque con sus valores editables (cada comportamiento lo busca por 'id').</summary>
    [Serializable]
    public class AttackSpec
    {
        public string id;
        public string displayName;
        public float damage = 10f;
        public float cooldown = 4f;
        [Tooltip("Segundos de aviso antes de que pegue.")]
        public float windup = 0.7f;
        [Tooltip("Proyectiles, nubes, invocaciones... (según el ataque).")]
        public int count = 1;
        [TextArea] public string description;
    }

    /// <summary>Valores de dificultad del enemigo (todos editables en el inspector).</summary>
    [Serializable]
    public class EnemyTuning
    {
        [Tooltip("Daño base de sus golpes (cada ataque puede tener el suyo en 'attacks').")]
        public float damage = 10f;
        [Tooltip("× su velocidad de movimiento (la base viene de EnemyData.moveSpeed).")]
        public float speedMultiplier = 1f;
        [Tooltip("Segundos entre ataques.")]
        public float attackInterval = 2.8f;
        [Tooltip("Segundos de aviso antes de cada ataque.")]
        public float windup = 0.7f;
        [Tooltip("Cuánto duran sus efectos (nubes, parálisis, HUD oculto...).")]
        public float effectDuration = 4f;
        [Tooltip("Segundos que se queda vulnerable después de atacar.")]
        public float recovery = 1.2f;
        [Tooltip("Vida de su defensa especial (armadura, cápsula, membrana, medidor).")]
        public float resistance = 60f;
        public int projectileCount = 5;
        public int summonCount = 2;
        [Tooltip("Distancia a la que se activa.")]
        public float aggroRange = 14f;

        public static EnemyTuning Default => new EnemyTuning();
    }

    /// <summary>Colores y dibujos opcionales: si se asigna un sprite se usa en lugar de la figura provisional.</summary>
    [Serializable]
    public class VisualSpec
    {
        public Color color = Color.white;
        public Color accent = Color.white;
        public float scale = 1f;
        [Tooltip("Dibujo final del cuerpo (vacío = figuras provisionales).")]
        public Sprite bodySprite;
        [Tooltip("Dibujo de la defensa (cubierta, cápsula, quiste, granuloma).")]
        public Sprite shieldSprite;
        public Sprite projectileSprite;
        [Tooltip("Dibujo de sus estructuras (placas, nódulos, anclas).")]
        public Sprite structureSprite;
    }

    [Serializable]
    public class RewardSpec
    {
        public float heal = 20f;
        public int bombs = 1;
        [TextArea] public string message;
    }

    /// <summary>Lo implementan los élites y minijefes con perfil (el editor junta sus medicamentos para el nivel).</summary>
    public interface IProfiledEnemy
    {
        EnemyProfile Profile { get; }
    }

    /// <summary>
    /// PERFIL de un élite o minijefe de respiratorio, nervioso y circulatorio: id, tipo, sistema, nivel, su EnemyData
    /// (vida, velocidad y debilidades de siempre), estados, ataques, cómo reacciona a cada medicamento, premio, dibujo
    /// y dificultad. Todo editable en el inspector; los comportamientos leen sus valores de aquí (con valores por
    /// omisión si falta). Así el arte final se cambia sin tocar la lógica.
    /// </summary>
    [CreateAssetMenu(menuName = "Healing Knight/Perfil de enemigo (élite o minijefe)", fileName = "Perfil")]
    public class EnemyProfile : ScriptableObject
    {
        [Header("Identidad")]
        public string id = "X-00";
        public string displayName;
        public EnemyRank rank;
        public BodySystem system;
        public string level;
        [Tooltip("Vida, velocidad, amenaza y debilidades (el sistema de siempre).")]
        public EnemyData data;
        [Header("Comportamiento")]
        public string[] states = new string[0];
        public AttackSpec[] attacks = new AttackSpec[0];
        [Header("Medicamentos (además del daño de EnemyData)")]
        public List<MedicationEffect> medications = new List<MedicationEffect>();
        public string[] weaknesses = new string[0];
        public string[] resistances = new string[0];
        [Header("Premio, dibujo y dificultad")]
        public RewardSpec reward = new RewardSpec();
        public VisualSpec visual = new VisualSpec();
        public EnemyTuning tuning = new EnemyTuning();
        [Header("Textos (NODO)")]
        [TextArea] public string intro;
        [TextArea] public string lesson;
        [TextArea] public string defeatMessage;

        public string DisplayName => !string.IsNullOrEmpty(displayName) ? displayName : data != null ? data.displayName : name;

        /// <summary>Cómo reacciona a ese medicamento (null = solo el daño normal).</summary>
        public MedicationEffect Response(MedicationData med)
        {
            if (med == null || medications == null) return null;
            foreach (MedicationEffect m in medications)
                if (m != null && m.medication == med) return m;
            return null;
        }

        public bool Responds(MedicationData med, MedicationResponse response)
        {
            MedicationEffect m = Response(med);
            return m != null && m.response == response;
        }

        /// <summary>¿Está CONTRAINDICADO? (con el motivo, para que NODO lo explique).</summary>
        public bool IsContraindicated(MedicationData med, out string reason)
        {
            MedicationEffect m = Response(med);
            bool contra = m != null && m.response == MedicationResponse.Contraindicated;
            reason = contra ? m.note : null;
            return contra;
        }

        /// <summary>Los medicamentos que sirven contra él (sin los contraindicados): el nivel debe traerlos.</summary>
        public List<MedicationData> UsefulMedications()
        {
            var list = new List<MedicationData>();
            if (medications == null) return list;
            foreach (MedicationEffect m in medications)
                if (m != null && m.medication != null && m.response != MedicationResponse.Contraindicated && !list.Contains(m.medication))
                    list.Add(m.medication);
            return list;
        }

        public AttackSpec Attack(string attackId)
        {
            if (attacks == null || string.IsNullOrEmpty(attackId)) return null;
            foreach (AttackSpec a in attacks) if (a != null && a.id == attackId) return a;
            return null;
        }

        public float AttackDamage(string attackId, float fallback) => Attack(attackId)?.damage ?? fallback;
        public float AttackCooldown(string attackId, float fallback) => Attack(attackId)?.cooldown ?? fallback;
        public float AttackWindup(string attackId, float fallback) => Attack(attackId)?.windup ?? fallback;
        public int AttackCount(string attackId, int fallback) => Attack(attackId)?.count ?? fallback;
    }
}
