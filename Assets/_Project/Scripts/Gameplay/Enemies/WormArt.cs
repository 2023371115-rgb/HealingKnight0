using System.Collections.Generic;
using HealingKnight.Gameplay.Level;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// Arte nuevo de la Gran Lombriz (Resources/LombrizFinalV2), compartido por la persecución del íleon
    /// (WormChase), la pelea final (LombrizBoss) y sus disparos (WormShot).
    /// Las animaciones se cargan con el número de cuadros que haya (Cabeza_Mordida_01, _02, ...): funcionan igual con
    /// 6 que con 12 cuadros, así que basta con guardar las hojas nuevas con el mismo nombre.
    /// </summary>
    public static class WormArt
    {
        private const string Folder = "LombrizFinalV2/";
        private static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => cache.Clear();

        /// <summary>Cuadros 'prefix_01', 'prefix_02'... hasta el primero que falte. Null si no hay ninguno.</summary>
        public static Sprite[] Frames(string prefix)
        {
            if (cache.TryGetValue(prefix, out Sprite[] known)) return known;
            var list = new List<Sprite>();
            for (int i = 1; i <= 48; i++)
            {
                Sprite s = Resources.Load<Sprite>($"{Folder}{prefix}_{i:00}");
                if (s == null) break;
                list.Add(s);
            }
            Sprite[] result = list.Count > 0 ? list.ToArray() : null;
            cache[prefix] = result;
            return result;
        }

        public static Sprite One(string name) => Resources.Load<Sprite>(Folder + name);

        /// <summary>Cuadro de una animación que avanza de 0 a 1 (no se repite).</summary>
        public static Sprite At(Sprite[] frames, float progress01) =>
            frames[Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(progress01) * frames.Length), 0, frames.Length - 1)];

        /// <summary>Cuadro de un tramo [from01, to01) de la animación, en bucle a 'fps'.</summary>
        public static Sprite Loop(Sprite[] frames, float from01, float to01, float fps, float time)
        {
            int a = Mathf.Clamp(Mathf.FloorToInt(from01 * frames.Length), 0, frames.Length - 1);
            int b = Mathf.Clamp(Mathf.CeilToInt(to01 * frames.Length), a + 1, frames.Length);
            return frames[a + Mathf.FloorToInt(time * fps) % (b - a)];
        }

        /// <summary>
        /// Efecto suelto que aparece y se va solo (impacto, hoyo, charco): crece un poco, sube 'rise' y se desvanece.
        /// 'bottom' = el dibujo se apoya en ese punto (para cosas en el piso).
        /// </summary>
        public static void Pop(string name, Vector2 at, float width, float life, int order = 25, float rise = 0f, bool bottom = true)
        {
            Sprite sprite = One(name);
            if (sprite == null) return;
            var go = new GameObject(name);
            go.transform.position = at;
            SpriteRenderer sr = CodeSprites.AddArt(go.transform, sprite, width, order, Vector2.zero, name);
            if (bottom) sr.transform.localPosition = new Vector3(0f, sr.bounds.size.y * 0.5f, 0f);
            go.AddComponent<Fader>().Setup(sr, life, rise);
        }

        /// <summary>
        /// Efecto ANIMADO que aparece, corre sus cuadros 'prefix_01..' y se va solo. Con loop = false los cuadros se
        /// reparten en 'duration' (por ejemplo, la grieta se abre justo en el tiempo del aviso) y se queda en el último
        /// hasta 'life'; con loop = true los repite a 'fps'. Devuelve false si no hay dibujos (para usar otro aviso).
        /// </summary>
        public static bool Play(string prefix, Vector2 at, float width, float duration, int order = 25,
                                bool loop = false, float life = -1f, float fps = 12f, bool bottom = true)
        {
            Sprite[] frames = Frames(prefix);
            if (frames == null) return false;
            var go = new GameObject(prefix);
            go.transform.position = at;
            SpriteRenderer sr = CodeSprites.AddArt(go.transform, frames[0], width, order, Vector2.zero, prefix);
            if (bottom) sr.transform.localPosition = new Vector3(0f, sr.bounds.size.y * 0.5f, 0f);
            go.AddComponent<EffectPlayer>().Setup(sr, frames, duration, loop, life < 0f ? duration : life, fps);
            return true;
        }

        /// <summary>
        /// La GRIETA que abre la lombriz en el piso: el dibujo trae una franja de piso, así que se hunde para que la
        /// parte de arriba de esa franja quede justo en el piso. False si no hay cuadros.
        /// </summary>
        public static bool Crack(Vector2 floorPoint, float width, float duration, float life) =>
            Play("Grieta", floorPoint + Vector2.down * (width * 0.24f), width, duration, 21, life: life);

        /// <summary>El piso revienta donde sale (animado si hay cuadros de "Erupcion"; si no, el impacto fijo).</summary>
        public static void Burst(Vector2 floorPoint, float width)
        {
            if (!Play("Erupcion", floorPoint + Vector2.down * (width * 0.08f), width, 0.55f, 26, life: 0.9f))
                Pop("Impacto", floorPoint, width, 0.45f, 26, 0.6f);
        }

        /// <summary>Hace que un dibujo ya puesto (un disparo) repita sus cuadros. False si no hay cuadros.</summary>
        public static bool Animate(SpriteRenderer target, string prefix, float fps)
        {
            Sprite[] frames = Frames(prefix);
            if (target == null || frames == null) return false;
            target.sprite = frames[0];
            target.gameObject.AddComponent<Looper>().Setup(target, frames, fps);
            return true;
        }

        private class Looper : MonoBehaviour
        {
            private SpriteRenderer sr;
            private Sprite[] frames;
            private float fps, t;
            public void Setup(SpriteRenderer r, Sprite[] f, float speed) { sr = r; frames = f; fps = speed; }
            private void Update()
            {
                t += Time.deltaTime;
                if (sr != null) sr.sprite = frames[Mathf.FloorToInt(t * fps) % frames.Length];
            }
        }

        private class EffectPlayer : MonoBehaviour
        {
            private SpriteRenderer sr;
            private Sprite[] frames;
            private float duration, life, fps, age;
            private bool loop;

            public void Setup(SpriteRenderer r, Sprite[] f, float d, bool l, float lifetime, float speed)
            {
                sr = r; frames = f; duration = Mathf.Max(0.01f, d); loop = l; life = Mathf.Max(lifetime, 0.05f); fps = speed;
            }

            private void Update()
            {
                age += Time.deltaTime;
                if (age >= life) { Destroy(gameObject); return; }
                if (sr == null) return;
                sr.sprite = loop ? frames[Mathf.FloorToInt(age * fps) % frames.Length] : At(frames, age / duration);
                Color c = sr.color; c.a = Mathf.Clamp01((life - age) / 0.3f); sr.color = c;
            }
        }

        private class Fader : MonoBehaviour
        {
            private SpriteRenderer sr;
            private float life, age, rise;
            private Vector3 baseScale;

            public void Setup(SpriteRenderer renderer, float seconds, float up)
            {
                sr = renderer; life = seconds; rise = up;
                baseScale = transform.localScale;
            }

            private void Update()
            {
                age += Time.deltaTime;
                float k = age / Mathf.Max(0.01f, life);
                if (k >= 1f) { Destroy(gameObject); return; }
                transform.localScale = baseScale * (1f + Mathf.Min(k, 0.2f) * 0.5f);
                transform.position += Vector3.up * rise * Time.deltaTime;
                if (sr != null) { Color c = sr.color; c.a = Mathf.Clamp01((1f - k) / 0.35f); sr.color = c; }
            }
        }
    }
}
