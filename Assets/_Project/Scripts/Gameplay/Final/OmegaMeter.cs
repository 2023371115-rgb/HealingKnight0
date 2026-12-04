using HealingKnight.Gameplay.Level;
using TMPro;
using UnityEngine;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>
    /// Medidor de la FÓRMULA OMEGA (fase 4): cuatro casillas (una por fórmula) que se pintan al tocar cada orbe, y abajo
    /// la barra del rayo final (cuánto llevas sosteniéndolo sobre el núcleo). Va pegado a la cámara, arriba de la barra
    /// del jefe.
    /// </summary>
    public class OmegaMeter : MonoBehaviour
    {
        private readonly SpriteRenderer[] slots = new SpriteRenderer[4];
        private readonly SpriteRenderer[] slotGlow = new SpriteRenderer[4];
        private SpriteRenderer beamFill, beamBack;
        private TextMeshPro label;
        private int filled;
        private float flash;

        public static OmegaMeter Create()
        {
            Camera cam = Camera.main;
            var go = new GameObject("MedidorOmega");
            if (cam != null) go.transform.SetParent(cam.transform, false);
            float y = cam != null ? -cam.orthographicSize + 2.35f : -3f;   // justo arriba de la barra del jefe
            go.transform.localPosition = new Vector3(0f, y, 10f);
            var m = go.AddComponent<OmegaMeter>();
            m.Build();
            return m;
        }

        private void Build()
        {
            CodeSprites.Add(transform, CodeSprites.Square, new Color(0.12f, 0.03f, 0.12f, 0.8f), 960, new Vector2(0f, 0.05f), new Vector2(6.6f, 1.1f), "Fondo");
            label = WorldText.Create(transform, "FÓRMULA OMEGA", new Vector2(-1.95f, 0.18f), new Vector2(2.6f, 0.45f), new Color(1f, 0.92f, 0.7f), 963, null, 2.2f);
            label.fontStyle = FontStyles.Bold;
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = new Vector2(0.15f + i * 0.78f, 0.18f);
                slotGlow[i] = CodeSprites.Add(transform, CodeSprites.Glow, new Color(1f, 1f, 1f, 0f), 961, p, Vector2.one * 1.1f, "Brillo");
                CodeSprites.Add(transform, CodeSprites.Circle, new Color(0.04f, 0f, 0.04f), 962, p, Vector2.one * 0.56f, "Casilla");
                slots[i] = CodeSprites.Add(transform, CodeSprites.Circle, new Color(0.3f, 0.22f, 0.3f), 963, p, Vector2.one * 0.44f, "Formula");
            }
            beamBack = CodeSprites.Add(transform, CodeSprites.Square, new Color(0.04f, 0f, 0.04f), 961, new Vector2(0f, -0.3f), new Vector2(6f, 0.2f), "BarraRayo");
            beamFill = CodeSprites.Add(transform, CodeSprites.Square, Color.white, 962, new Vector2(-3f, -0.3f), new Vector2(0.001f, 0.14f), "Rayo");
            SetBeam(0f);
        }

        public void SetOrbs(int count)
        {
            count = Mathf.Clamp(count, 0, 4);
            if (count > filled) flash = 1f;
            filled = count;
            for (int i = 0; i < 4; i++)
                if (slots[i] != null) slots[i].color = i < filled ? FinalFX.Formula[i] : new Color(0.3f, 0.22f, 0.3f);
            if (label != null) label.text = filled >= 4 ? "¡FÓRMULA OMEGA!" : "FÓRMULA OMEGA";
        }

        /// <summary>0..1: cuánto falta del rayo final (0 = la barra se esconde).</summary>
        public void SetBeam(float k)
        {
            k = Mathf.Clamp01(k);
            bool show = filled >= 4;
            if (beamBack != null) beamBack.enabled = show;
            if (beamFill == null) return;
            beamFill.enabled = show;
            beamFill.transform.localScale = new Vector3(Mathf.Max(0.001f, 6f * k), 0.14f, 1f);
            beamFill.transform.localPosition = new Vector3(-3f + 3f * k, -0.3f, 0f);
            // Los cuatro colores en orden conforme avanza.
            int i = Mathf.Clamp((int)(k * 4f), 0, 3);
            beamFill.color = Color.Lerp(FinalFX.Formula[i], Color.white, 0.25f);
        }

        public void Hide() => gameObject.SetActive(false);

        private void OnDisable() => ScreenRegions.Clear(this);

        private void LateUpdate()
        {
            // Aparta su lugar en pantalla (los globos del jefe no lo tapan).
            ScreenRegions.SetCameraLocal(this, Camera.main, (Vector2)transform.localPosition + new Vector2(0f, 0.05f), new Vector2(6.8f, 1.3f));
        }

        private void Update()
        {
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 1.5f);
            for (int i = 0; i < 4; i++)
            {
                if (slotGlow[i] == null) continue;
                Color c = FinalFX.Formula[i];
                float pulse = i < filled ? 0.35f + Mathf.Sin(Time.time * 4f + i) * 0.15f + (i == filled - 1 ? flash * 0.6f : 0f) : 0f;
                c.a = pulse;
                slotGlow[i].color = c;
            }
        }
    }
}
