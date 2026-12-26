using UnityEngine;

namespace HealingKnight.Gameplay.Player
{
    /// <summary>
    /// Parálisis criotóxica de Knight (aliento de la Reina de la Tosferina): el bloqueo de acciones lo hace
    /// PlayerController.Paralyze; este componente solo DIBUJA los cristales y lleva la INMUNIDAD posterior.
    ///  - Al empezar: los cristales crecen desde los pies (hijo visual del jugador, semitransparente: Knight se sigue viendo).
    ///  - Durante: se queda el último cuadro (no se repite la formación).
    ///  - Al terminar: se rompen (ruptura) y empieza la inmunidad (no puede volver a paralizarse; el daño normal sí aplica).
    /// La inmunidad es independiente de la invulnerabilidad por daño. Todo avanza con Time.deltaTime (respeta la pausa).
    /// Se agrega solo al jugador la primera vez que hace falta.
    /// </summary>
    public sealed class PlayerCryoParalysis : MonoBehaviour
    {
        private const float FormFps = 12f, ShatterFps = 12f;

        private PlayerController player;
        private SpriteRenderer crystal;
        private Sprite[] form, shatter;
        private Object source;
        private float immunity, immunityLeft, animTime, height = 1.6f;
        private bool active, shattering;
        private string soundBank;   // carpeta de sonidos del jefe que lo congeló (BossSfx): "RompeHielo"

        /// <summary>¿No puede paralizarse ahora (paralizado o en su inmunidad)?</summary>
        public bool Protected => active || immunityLeft > 0f;

        /// <summary>
        /// Intenta paralizar al jugador. No reinicia una parálisis en curso ni la inmunidad. 'owner' = quien la causa
        /// (para soltarla si el jefe muere o se va).
        /// </summary>
        public static bool TryParalyze(PlayerController target, float seconds, float immunitySeconds,
            Sprite[] formFrames, Sprite[] shatterFrames, float crystalHeight, Object owner, string soundBank = null)
        {
            if (target == null || !target.Health.IsAlive) return false;
            if (!target.TryGetComponent(out PlayerCryoParalysis cryo)) cryo = target.gameObject.AddComponent<PlayerCryoParalysis>();
            if (cryo.Protected || !target.Paralyze(seconds)) return false;
            cryo.Begin(immunitySeconds, formFrames, shatterFrames, crystalHeight, owner);
            cryo.soundBank = soundBank;
            return true;
        }

        /// <summary>Suelta al jugador si lo paralizó 'owner' (el jefe murió o se reinició el encuentro).</summary>
        public static void ReleaseFrom(Object owner)
        {
            PlayerController p = PlayerController.Current;
            if (p == null || !p.TryGetComponent(out PlayerCryoParalysis cryo) || !cryo.active || cryo.source != owner) return;
            p.ReleaseParalysis();   // el Update siguiente rompe los cristales
        }

        private void Awake() => player = GetComponent<PlayerController>();

        private void Begin(float immunitySeconds, Sprite[] formFrames, Sprite[] shatterFrames, float crystalHeight, Object owner)
        {
            form = formFrames;
            shatter = shatterFrames;
            immunity = immunitySeconds;
            height = crystalHeight;
            source = owner;
            active = true;
            shattering = false;
            animTime = 0f;
            EnsureRenderer();
            crystal.enabled = form != null && form.Length > 0;
            if (crystal.enabled) SetSprite(form[0]);
        }

        private void EnsureRenderer()
        {
            if (crystal != null) return;
            var go = new GameObject("Cristales criotóxicos");
            go.transform.SetParent(transform, false);
            crystal = go.AddComponent<SpriteRenderer>();
            crystal.sortingOrder = 20;
            crystal.color = new Color(1f, 1f, 1f, 0.62f);   // se ve la silueta de Knight adentro
        }

        private void SetSprite(Sprite s)
        {
            crystal.sprite = s;
            if (s == null) return;
            float k = height / Mathf.Max(0.01f, s.bounds.size.y);
            crystal.transform.localScale = new Vector3(k, k, 1f);
            crystal.transform.localPosition = Vector3.zero;   // el origen del jugador está en sus pies
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (immunityLeft > 0f && !active) immunityLeft -= dt;
            if (!active && !shattering) return;

            animTime += dt;
            if (player == null || player.CurrentState == PlayerController.State.Dead)
            {
                // Murió paralizado: sin ruptura, todo limpio para cuando reaparezca.
                active = shattering = false;
                if (crystal != null) crystal.enabled = false;
                return;
            }

            if (active)
            {
                if (form != null && form.Length > 0)
                    SetSprite(form[Mathf.Min(form.Length - 1, Mathf.FloorToInt(animTime * FormFps))]);   // crece y se queda
                if (player.IsParalyzed) return;
                // Terminó: ruptura e inmunidad.
                active = false;
                shattering = true;
                animTime = 0f;
                immunityLeft = immunity;
                if (soundBank == null || !Audio.BossSfx.At(soundBank, "RompeHielo", transform.position, 0.9f))
                    Audio.Sfx.EffectAt("Placa_Rompe", transform.position, 0.6f);
            }

            int i = Mathf.FloorToInt(animTime * ShatterFps);
            if (shatter == null || i >= shatter.Length)
            {
                shattering = false;
                if (crystal != null) crystal.enabled = false;
                return;
            }
            crystal.enabled = true;
            SetSprite(shatter[i]);
        }

        private void OnDisable()
        {
            active = shattering = false;
            if (crystal != null) crystal.enabled = false;
        }
    }
}
