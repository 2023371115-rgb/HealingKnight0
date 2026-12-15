using HealingKnight.Gameplay.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HealingKnight.Gameplay.Effects
{
    /// <summary>
    /// Post-procesado del nivel (URP Volume): el perfil del sistema (bloom, viñeta, color) lo crea
    /// "Regenerar proyecto base". En juego reacciona a lo que pasa:
    ///  - te dañan: la viñeta se pone roja y se cierra un momento, con aberración cromática;
    ///  - explota una bomba o un misil: destello de bloom y aberración.
    /// Trabaja sobre una COPIA del perfil (volume.profile), así el asset no cambia al jugar.
    /// </summary>
    [RequireComponent(typeof(Volume))]
    public class ScreenFeedback : MonoBehaviour
    {
        [SerializeField] private Color hurtColor = new Color(0.85f, 0.05f, 0.12f);
        [SerializeField] private float hurtVignette = 0.5f;
        [SerializeField] private float hurtAberration = 0.6f;
        [SerializeField] private float blastBloom = 1.6f;

        private static ScreenFeedback current;

        private Vignette vignette;
        private ChromaticAberration aberration;
        private Bloom bloom;
        private float baseVignette, baseAberration, baseBloom;
        private Color baseVignetteColor;
        private float hurt, blast;
        private PlayerHealth boundHealth;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => current = null;

        /// <summary>Destello de una explosión (0..1). Lo llaman las bombas y los misiles.</summary>
        public static void Blast(float strength = 1f)
        {
            if (current != null) current.blast = Mathf.Max(current.blast, Mathf.Clamp01(strength));
        }

        private void Awake()
        {
            current = this;
            VolumeProfile profile = GetComponent<Volume>().profile;   // copia para este nivel
            if (profile == null) return;
            if (profile.TryGet(out vignette)) { baseVignette = vignette.intensity.value; baseVignetteColor = vignette.color.value; }
            if (profile.TryGet(out bloom)) baseBloom = bloom.intensity.value;
            if (!profile.TryGet(out aberration)) aberration = profile.Add<ChromaticAberration>(true);
            baseAberration = aberration.intensity.value;
        }

        private void OnEnable() => PlayerController.Spawned += Bind;

        private void OnDisable()
        {
            PlayerController.Spawned -= Bind;
            Unbind();
            if (current == this) current = null;
        }

        private void Start()
        {
            if (PlayerController.Current != null) Bind(PlayerController.Current);
        }

        private void Bind(PlayerController player)
        {
            Unbind();
            if (player == null || player.Health == null) return;
            boundHealth = player.Health;
            boundHealth.Damaged += OnDamaged;
        }

        private void Unbind()
        {
            if (boundHealth != null) boundHealth.Damaged -= OnDamaged;
            boundHealth = null;
        }

        private void OnDamaged() => hurt = 1f;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            hurt = Mathf.Max(0f, hurt - dt * 2.2f);
            blast = Mathf.Max(0f, blast - dt * 3f);

            if (vignette != null)
            {
                vignette.intensity.Override(Mathf.Lerp(baseVignette, hurtVignette, hurt));
                vignette.color.Override(Color.Lerp(baseVignetteColor, hurtColor, hurt));
            }
            if (aberration != null) aberration.intensity.Override(Mathf.Max(baseAberration, Mathf.Max(hurt * hurtAberration, blast * 0.5f)));
            if (bloom != null) bloom.intensity.Override(baseBloom + blast * blastBloom);
        }
    }
}
