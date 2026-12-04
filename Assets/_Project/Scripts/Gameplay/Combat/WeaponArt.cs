using System.Collections.Generic;
using HealingKnight.Core.Combat;
using UnityEngine;

namespace HealingKnight.Gameplay.Combat
{
    /// <summary>
    /// DIBUJOS de las bombas, los misiles y los íconos de cada medicamento. Se buscan en este orden:
    ///  1. El sprite puesto en el MedicationData (bombSprite, missileSprite, icon), si lo pusiste a mano.
    ///  2. Uno con el nombre del medicamento en una carpeta Resources:
    ///     Armas/Bomba_&lt;asset&gt;, Armas/Misil_&lt;asset&gt; (Art/Armas/Resources/Armas) y Medicamentos/Icono_&lt;asset&gt;
    ///     (Art/UI/Resources/Medicamentos). &lt;asset&gt; es el nombre del archivo del medicamento: Antibiotico, Antiviral...
    ///  3. El genérico (Armas/Bomba, Armas/Misil, Medicamentos/Icono_Medicamento) PINTADO del color del medicamento.
    /// Para cambiar un dibujo basta con reemplazar el PNG (mismo nombre): no hay que regenerar nada.
    /// </summary>
    public static class WeaponArt
    {
        private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => cache.Clear();

        /// <summary>Un sprite de Resources (recuerda también los que no existen, para no buscarlos cada vez).</summary>
        public static Sprite Load(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (!cache.TryGetValue(path, out Sprite s))
            {
                s = Resources.Load<Sprite>(path);
                cache[path] = s;
            }
            return s;
        }

        /// <summary>Dibujo de la bomba y el color con que se pinta (blanco si el dibujo ya trae sus colores).</summary>
        public static Sprite Bomb(MedicationData med, out Color tint) =>
            Find(med, med != null ? med.bombSprite : null, "Armas/Bomba", "Armas/Bomba", out tint);

        /// <summary>Dibujo del misil de la nave (apunta a la derecha) y su color.</summary>
        public static Sprite Missile(MedicationData med, out Color tint) =>
            Find(med, med != null ? med.missileSprite : null, "Armas/Misil", "Armas/Misil", out tint);

        /// <summary>Ícono redondo del medicamento para el HUD y su color.</summary>
        public static Sprite Icon(MedicationData med, out Color tint) =>
            Find(med, med != null ? med.icon : null, "Medicamentos/Icono", "Medicamentos/Icono_Medicamento", out tint);

        private static Sprite Find(MedicationData med, Sprite own, string prefix, string generic, out Color tint)
        {
            tint = Color.white;
            if (own != null) return own;
            if (med != null && !string.IsNullOrEmpty(med.name))
            {
                Sprite s = Load(prefix + "_" + med.name);
                if (s != null) return s;
            }
            Sprite g = Load(generic);
            if (g != null && med != null) tint = med.color;
            return g;
        }
    }
}
