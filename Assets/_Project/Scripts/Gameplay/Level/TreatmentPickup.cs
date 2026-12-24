using System;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// INTERVENCIONES ESPECIALES que no son cápsulas (se recogen como el diurético o el antiácido). Cada una hace algo
    /// concreto y limitado, y NODO explica que es una simplificación del juego:
    ///  - ANTITOXINA (difteria, tétanos): neutraliza la toxina que CIRCULA (quita la toxina y los pulsos en camino);
    ///    no mata a la bacteria.
    ///  - LÁGRIMAS ARTIFICIALES (adenovirus): limpian la vista un rato; NO curan la infección.
    ///  - SUERO ORAL (dengue): hidratación; te deja recuperarte normal un rato y seca las fugas cercanas.
    /// Los enemigos escuchan 'Taken' y reaccionan.
    /// </summary>
    public class TreatmentPickup : MonoBehaviour
    {
        public enum Kind { Antitoxina, LagrimasArtificiales, SueroOral }

        [SerializeField] private Kind kind;
        [SerializeField] private float seconds = 8f;
        [Tooltip("Se borra sola si nadie la toma (0 = nunca).")]
        [SerializeField] private float lifetime = 14f;
        private Transform visual;
        private float age;
        private static readonly float[] until = new float[3];

        /// <summary>(tipo, dónde, segundos que dura su efecto).</summary>
        public static event Action<Kind, Vector2, float> Taken;

        public Kind Type => kind;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Taken = null;
            for (int i = 0; i < until.Length; i++) until[i] = 0f;
        }

        /// <summary>¿Su efecto sigue activo?</summary>
        public static bool IsActive(Kind k) => Time.time < until[(int)k];

        public static TreatmentPickup Spawn(Kind kind, Vector2 at, float effectSeconds, float lifetime = 14f)
        {
            var go = new GameObject("Intervencion_" + kind);
            go.transform.position = at;
            TreatmentPickup p = go.AddComponent<TreatmentPickup>();
            p.kind = kind;
            p.seconds = Mathf.Max(1f, effectSeconds);
            p.lifetime = lifetime;
            return p;
        }

        public static string Label(Kind k) =>
            k == Kind.Antitoxina ? "ANTITOXINA" : k == Kind.LagrimasArtificiales ? "LÁGRIMAS" : "SUERO ORAL";

        private static Color Tint(Kind k) =>
            k == Kind.Antitoxina ? new Color(0.55f, 0.95f, 0.75f) : k == Kind.LagrimasArtificiales ? new Color(0.6f, 0.85f, 1f) : new Color(1f, 0.95f, 0.6f);

        private void Start()
        {
            Color c = Tint(kind);
            visual = new GameObject("Frasco").transform;
            visual.SetParent(transform, false);
            CodeSprites.Add(visual, CodeSprites.Glow, new Color(c.r, c.g, c.b, 0.55f), 34, Vector2.zero, Vector2.one * 1.8f, "Aura");
            if (kind == Kind.LagrimasArtificiales)
            {
                // Gotero con una gota.
                CodeSprites.Add(visual, CodeSprites.Circle, new Color(0.1f, 0.15f, 0.3f), 35, new Vector2(0f, -0.08f), new Vector2(0.56f, 0.66f), "Contorno");
                CodeSprites.Add(visual, CodeSprites.Circle, c, 36, new Vector2(0f, -0.08f), new Vector2(0.44f, 0.54f), "Gota");
                SpriteRenderer tip = CodeSprites.Add(visual, CodeSprites.Square, c, 36, new Vector2(0f, 0.2f), new Vector2(0.3f, 0.3f), "Punta");
                tip.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            else
            {
                // Frasquito (antitoxina) o sobre de suero.
                CodeSprites.Add(visual, CodeSprites.Square, new Color(0.1f, 0.12f, 0.2f), 35, Vector2.zero, new Vector2(0.56f, 0.8f), "Contorno");
                CodeSprites.Add(visual, CodeSprites.Square, c, 36, new Vector2(0f, -0.05f), new Vector2(0.44f, 0.58f), "Liquido");
                CodeSprites.Add(visual, CodeSprites.Square, Color.white, 36, new Vector2(0f, 0.33f), new Vector2(0.3f, 0.14f), "Tapa");
            }
            CodeSprites.Add(visual, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.7f), 37, new Vector2(-0.12f, 0.1f), new Vector2(0.1f, 0.22f), "Brillo");
            WorldText.Create(transform, Label(kind), new Vector2(0f, 0.85f), new Vector2(3f, 0.5f), Color.Lerp(c, Color.white, 0.4f), 38, null, 2.4f);
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (lifetime > 0f && age >= lifetime) { Destroy(gameObject); return; }
            if (visual == null) return;
            visual.localPosition = new Vector3(0f, Mathf.Sin(age * 2.2f) * 0.18f, 0f);
            PlayerController player = PlayerController.Current;
            if (player == null || !player.Health.IsAlive) return;
            if (((Vector2)visual.position - player.Motor.Center).sqrMagnitude > 1f) return;
            Take(player);
        }

        private void Take(PlayerController player)
        {
            until[(int)kind] = Time.time + seconds;
            Sfx.EffectAt("Recoger_Capsula", visual.position);
            Flight.SpeedBanner.Show("¡" + Label(kind) + "!", Tint(kind), 1.2f);
            switch (kind)
            {
                case Kind.Antitoxina:
                    PlayerAfflictions.Clear(Affliction.Toxin);
                    MotorParalysis.Clear();
                    GameplayEvents.RaiseMessage("ANTITOXINA: neutraliza la toxina que circula por tu cuerpo (no mata a la bacteria: eso lo hace el antibiótico).");
                    break;
                case Kind.LagrimasArtificiales:
                    GameplayEvents.RaiseMessage("LÁGRIMAS ARTIFICIALES: limpian y alivian el ojo un rato. NO curan la infección: aprovecha que ves bien para atacar.");
                    break;
                case Kind.SueroOral:
                    PlayerAfflictions.Clear(Affliction.ReducedRecovery);
                    GameplayEvents.RaiseMessage("SUERO ORAL: la hidratación es la base del tratamiento del dengue. Te recuperas normal un rato y se secan las fugas cercanas.");
                    break;
            }
            Taken?.Invoke(kind, transform.position, seconds);
            Destroy(gameObject);
        }
    }
}
