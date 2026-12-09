using System.Collections;
using HealingKnight.Core.Flow;
using HealingKnight.Core.Progression;
using HealingKnight.Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HealingKnight.UI
{
    /// <summary>
    /// GAME OVER: cuando se acaban las vidas (el asset RunStats lo avisa por su canal "gameOver") congela el juego y
    /// ofrece reintentar el nivel (con las vidas completas y el puntaje en 0) o volver al mapa del cuerpo.
    /// La agrega el HUD; no conoce al LevelManager.
    /// </summary>
    public class GameOverScreen : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => IsOpen = false;

        private RunStats stats;
        private GameObject root;
        private TextMeshProUGUI scoreText;
        private Button retryButton;

        private void Awake()
        {
            Canvas canvas = UIFactory.CreateCanvas("GameOver Canvas", 60, transform);
            Image overlay = UIFactory.Panel(MobileSafeArea.Content(canvas), "Overlay", new Color(0.05f, 0f, 0.02f, 0.8f));
            UIFactory.Stretch(overlay.rectTransform);
            root = overlay.gameObject;

            Image card = CartoonUI.Blob(root.transform, "Tarjeta", new Color(0.3f, 0.05f, 0.1f, 1f), new Vector2(1000f, 640f), 10f, 1.2f);
            UIFactory.Place((RectTransform)card.transform.parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 640f));

            TextMeshProUGUI title = CartoonUI.Text(card.transform, "GAME OVER", 110f, CartoonUI.Pink, true, TextAlignmentOptions.Center, 0.28f);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(900f, 140f));
            title.gameObject.AddComponent<UIBob>().height = 6f;

            TextMeshProUGUI sub = CartoonUI.Text(card.transform, "NODO: Te quedaste sin vidas. La infección sigue... ¡inténtalo otra vez!", 28f,
                CartoonUI.Cream, false, TextAlignmentOptions.Center, 0f);
            UIFactory.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -195f), new Vector2(880f, 80f));

            scoreText = CartoonUI.Text(card.transform, "", 36f, CartoonUI.Yellow, true, TextAlignmentOptions.Center, 0.15f);
            UIFactory.Place(scoreText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -285f), new Vector2(880f, 90f));

            var row = new GameObject("Botones", typeof(RectTransform));
            row.transform.SetParent(card.transform, false);
            UIFactory.Place(UIFactory.Rect(row), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(900f, 110f));
            UIFactory.HorizontalLayout(row, 40f);
            retryButton = CartoonUI.Button(row.transform, "Reintentar nivel", GameSession.ReloadCurrentScene, new Vector2(420f, 100f), CartoonUI.Red, 36f);
            CartoonUI.Button(row.transform, "Mapa del cuerpo", GameSession.GoToBodyMap, new Vector2(400f, 100f), new Color(0.35f, 0.62f, 0.82f), 34f);

            root.SetActive(false);
        }

        private void OnEnable()
        {
            stats = GameSession.Stats;
            if (stats != null && stats.gameOver != null) stats.gameOver.Raised += OnGameOver;
        }

        private void OnDisable()
        {
            if (stats != null && stats.gameOver != null) stats.gameOver.Raised -= OnGameOver;
        }

        private void OnDestroy()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Time.timeScale = 1f;
        }

        private void OnGameOver() => StartCoroutine(Show());

        private IEnumerator Show()
        {
            IsOpen = true;
            yield return new WaitForSecondsRealtime(1.3f);   // que se vea la muerte antes del letrero
            if (PlayerController.Current != null) PlayerController.Current.Input.Blocked = true;
            Time.timeScale = 0f;

            LevelData level = GameSession.CurrentLevel;
            int best = level != null ? GameSession.Save.BestScore(level.id) : 0;
            scoreText.text = $"PUNTAJE  {(stats != null ? stats.Score : 0):000000}" + (best > 0 ? $"\n<size=70%>Récord del nivel: {best:000000}</size>" : "");
            root.SetActive(true);
            UIFactory.Select(retryButton);
        }
    }
}
