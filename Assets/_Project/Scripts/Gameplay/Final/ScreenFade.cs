using UnityEngine;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>
    /// Fundido a negro de toda la pantalla (al entrar y salir de las salas de metástasis). Es un cuadro negro pegado a la
    /// cámara, encima de todo el nivel. Corre con tiempo real (funciona aunque algo pause el juego).
    /// </summary>
    public class ScreenFade : MonoBehaviour
    {
        private static ScreenFade instance;
        private SpriteRenderer quad;
        private float alpha, target, speed = 4f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        public static ScreenFade Instance
        {
            get
            {
                if (instance != null) return instance;
                Camera cam = Camera.main;
                var go = new GameObject("FundidoNegro");
                if (cam != null) go.transform.SetParent(cam.transform, false);
                go.transform.localPosition = new Vector3(0f, 0f, 2f);
                instance = go.AddComponent<ScreenFade>();
                instance.quad = CodeSprites.Add(go.transform, CodeSprites.Square, new Color(0f, 0f, 0f, 0f), 990, Vector2.zero, new Vector2(60f, 40f), "Negro");
                instance.quad.enabled = false;
                return instance;
            }
        }

        /// <summary>¿Ya llegó al negro / a transparente que se pidió?</summary>
        public bool Done => Mathf.Abs(alpha - target) < 0.001f;

        public void FadeTo(float to, float seconds)
        {
            target = Mathf.Clamp01(to);
            speed = Mathf.Abs(target - alpha) / Mathf.Max(0.01f, seconds);
            if (speed <= 0f) speed = 1f;
        }

        private void LateUpdate()
        {
            alpha = Mathf.MoveTowards(alpha, target, speed * Time.unscaledDeltaTime);
            if (quad == null) return;
            quad.enabled = alpha > 0.001f;
            quad.color = new Color(0f, 0f, 0f, alpha);
        }
    }
}
