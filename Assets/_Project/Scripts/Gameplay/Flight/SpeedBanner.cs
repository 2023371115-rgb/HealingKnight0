using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Dialogue;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using TMPro;
using UnityEngine;

namespace HealingKnight.Gameplay.Flight
{
    /// <summary>
    /// Letrero grande que aparece un momento arriba de la pantalla ("¡MÁS RÁPIDO!", "¡ADRENALINA!"...). Va pegado a
    /// la cámara; se crea solo la primera vez. Si el globo de NODO (u otra cosa del HUD) está en ese lugar, se baja lo
    /// justo para no encimarse (ScreenRegions), y mientras hay una conversación en el cuadro de abajo no se ve.
    /// </summary>
    public class SpeedBanner : MonoBehaviour
    {
        private static SpeedBanner instance;
        private static readonly Rect ScreenArea = new Rect(0.02f, 0.2f, 0.96f, 0.78f);
        private TextMeshPro text;
        private float timer, life, baseY, shift;
        private Vector2 size;          // lo que mide lo escrito (no la caja entera de 12 x 1.6)
        private Color color;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        public static void Show(string message, Color tint, float seconds = 1.6f)
        {
            if (instance == null)
            {
                Camera cam = Camera.main;
                if (cam == null) return;
                var go = new GameObject("LetreroVelocidad");
                go.transform.SetParent(cam.transform, false);
                instance = go.AddComponent<SpeedBanner>();
                instance.baseY = cam.orthographicSize * 0.62f;
                go.transform.localPosition = new Vector3(0f, instance.baseY, 5f);
                instance.text = WorldText.Create(go.transform, "", Vector2.zero, new Vector2(12f, 1.6f), Color.white, 950, null, 9f);
                instance.text.outlineWidth = 0.25f;
                instance.text.outlineColor = new Color32(20, 6, 12, 255);
            }
            bool wasShowing = instance.gameObject.activeSelf && instance.timer > 0f;
            instance.text.text = message;
            Vector2 pref = instance.text.GetPreferredValues(message ?? "", 12f, 1.6f);
            instance.size = new Vector2(Mathf.Min(12f, pref.x) + 0.4f, Mathf.Min(1.6f, pref.y) + 0.3f);
            instance.color = tint;
            instance.timer = instance.life = seconds;
            instance.gameObject.SetActive(true);
            instance.Place(!wasShowing);
        }

        private void OnDisable() => ScreenRegions.Clear(this);

        private void Update()
        {
            if (text == null) return;
            timer -= Time.deltaTime;
            if (timer <= 0f) { gameObject.SetActive(false); return; }
            float age = life - timer;
            // Entra con un "pop" y se desvanece al final.
            float pop = age < 0.15f ? Mathf.Lerp(1.5f, 1f, age / 0.15f) : 1f;
            text.transform.localScale = Vector3.one * pop;
            Color c = color;
            c.a = DialogueEvents.IsBlocking ? 0f : Mathf.Clamp01(timer / 0.35f);   // con una conversación abierta, no estorba
            text.color = c;
        }

        private void LateUpdate()
        {
            if (text != null && timer > 0f) Place(false);
        }

        /// <summary>Lo baja (o sube) lo necesario para no taparse con NODO, el HUD o el aviso del bestiario.</summary>
        private void Place(bool instant)
        {
            Camera cam = Camera.main;
            if (cam == null || text == null) return;
            // Va pegado a la cámara: su lugar en pantalla sale directo de su posición local (aunque la cámara gire).
            float halfW = cam.orthographicSize * cam.aspect, halfH = cam.orthographicSize;
            float vw = size.x / (halfW * 2f), vh = size.y / (halfH * 2f);
            Rect wanted = new Rect(0.5f - vw * 0.5f, 0.5f + baseY / (halfH * 2f) - vh * 0.5f, vw, vh);
            Rect free = ScreenRegions.Avoid(wanted, ScreenRegions.Banner, this, ScreenArea);
            Vector2 target = new Vector2((free.x - wanted.x) * halfW * 2f, (free.y - wanted.y) * halfH * 2f);
            float k = instant ? 1f : 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
            shift = Mathf.Lerp(shift, target.y, k);
            float sideways = Mathf.Lerp(transform.localPosition.x, target.x, k);
            transform.localPosition = new Vector3(sideways, baseY + shift, 5f);
            ScreenRegions.Set(this, new Rect(wanted.x + sideways / (halfW * 2f), wanted.y + shift / (halfH * 2f), wanted.width, wanted.height),
                ScreenRegions.Banner);
        }
    }
}
