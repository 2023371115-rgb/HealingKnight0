using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.UI
{
    public class MobileSafeArea : MonoBehaviour
    {
        public static Transform Content(Canvas canvas)
        {
            if (!MobileInput.Enabled) return canvas.transform;
            var existing = canvas.transform.Find("Área segura");
            if (existing != null) return existing;
            var go = new GameObject("Área segura", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            go.AddComponent<MobileSafeArea>().Fit();
            return go.transform;
        }

        private void Update() => Fit();
        private void Fit()
        {
            var size = new Vector2(Screen.width, Screen.height);
            if (size.x < 1 || size.y < 1) return;
            Rect safe = Screen.safeArea;
            var rect = (RectTransform)transform;
            Vector2 min = safe.min / size, max = safe.max / size;
            if (rect.anchorMin != min || rect.anchorMax != max || rect.sizeDelta != Vector2.zero)
            {
                rect.anchorMin = min;
                rect.anchorMax = max;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
        }
    }
}
