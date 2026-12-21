#if UNITY_EDITOR || UNITY_ENABLE_CHECKS
using UnityEngine;
using UnityEngine.InputSystem;

namespace HealingKnight.Gameplay.Audio
{
    /// <summary>
    /// PANEL DE PRUEBAS de la música (solo en el Editor y en builds de desarrollo; en el juego final no existe).
    ///   F8  muestra u oculta el panel (canción, estado, intensidad, capas, compás, remates).
    ///   F9  fuerza la intensidad: automática → 0 → 0.35 → 0.6 → 0.85 → 1 → automática.
    ///   F10 fuerza poca vida (filtro + latido): automática → 0.5 → 1 → automática.
    ///   F11 remate de victoria (el de la canción que suena).
    ///   F7  remate de élite (Shift+F7: élite vencido).
    /// Así se puede revisar cada canción sin jugar el nivel completo (ver LEEME, "Probar la música").
    /// </summary>
    public class MusicDebugOverlay : MonoBehaviour
    {
        private static readonly float[] IntensitySteps = { -1f, 0f, 0.35f, 0.6f, 0.85f, 1f };
        private static readonly float[] DangerSteps = { -1f, 0.5f, 1f };

        private bool visible;
        private int intensityStep, dangerStep;
        private GUIStyle style;
        private string text = "";
        private float nextText;

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.f8Key.wasPressedThisFrame) visible = !visible;
            if (k.f9Key.wasPressedThisFrame)
            {
                intensityStep = (intensityStep + 1) % IntensitySteps.Length;
                AdaptiveMusic.ForcedIntensity = IntensitySteps[intensityStep];
                visible = true;
            }
            if (k.f10Key.wasPressedThisFrame)
            {
                dangerStep = (dangerStep + 1) % DangerSteps.Length;
                AdaptiveMusic.ForcedDanger = DangerSteps[dangerStep];
                visible = true;
            }
            if (k.f11Key.wasPressedThisFrame) AdaptiveMusic.DebugVictory();
            if (k.f7Key.wasPressedThisFrame) AdaptiveMusic.DebugElite(k.shiftKey.isPressed);
            if (visible && Time.unscaledTime >= nextText)
            {
                nextText = Time.unscaledTime + 0.1f;
                text = AdaptiveMusic.DebugReport() +
                       "\n[F8] panel  [F9] intensidad  [F10] poca vida  [F11] victoria  [F7] élite (Shift: vencido)";
            }
        }

        private void OnGUI()
        {
            if (!visible) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = Mathf.Max(12, Screen.height / 60), wordWrap = false };
                style.normal.textColor = Color.white;
            }
            var content = new GUIContent(text);
            Vector2 size = style.CalcSize(content);
            GUI.Box(new Rect(10f, 10f, size.x + 16f, size.y + 12f), content, style);
        }
    }
}
#endif
