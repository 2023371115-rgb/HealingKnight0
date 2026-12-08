using HealingKnight.Gameplay.Level;
using TMPro;
using UnityEngine;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>Palabra que sale de un golpe y sube desvaneciéndose ("¡NÚCLEO!", "¡RESISTE!", "+1 FÓRMULA").</summary>
    public class FloatingText : MonoBehaviour
    {
        private TextMeshPro text;
        private Color color;
        private float life, maxLife;

        public static FloatingText Spawn(Vector2 at, string message, Color color, float size = 1f, float seconds = 0.9f)
        {
            var go = new GameObject("TextoFlotante");
            go.transform.position = new Vector3(at.x, at.y, 0f);
            var f = go.AddComponent<FloatingText>();
            f.text = WorldText.Create(go.transform, message, Vector2.zero, new Vector2(5f * size, 1f * size), color, 955, null, 4.5f * size);
            f.text.fontStyle = FontStyles.Bold;
            f.text.outlineWidth = 0.25f;
            f.text.outlineColor = new Color32(28, 6, 22, 255);
            f.color = color;
            f.life = f.maxLife = Mathf.Max(0.2f, seconds);
            return f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            if (life <= 0f || text == null) { Destroy(gameObject); return; }
            transform.position += Vector3.up * 1.3f * dt;
            float k = life / maxLife;
            Color c = color;
            c.a = Mathf.Clamp01(k * 2.5f);
            text.color = c;
            float pop = k > 0.85f ? Mathf.Lerp(1f, 1.35f, (k - 0.85f) / 0.15f) : 1f;
            transform.localScale = Vector3.one * pop;
        }
    }
}
