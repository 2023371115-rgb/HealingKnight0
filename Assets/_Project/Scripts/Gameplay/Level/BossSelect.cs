using System.Collections;
using HealingKnight.Core.Flow;
using HealingKnight.Core.Progression;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// SALA DE JEFES (solo para pruebas): escoges un jefe y te lleva directo a su pelea.
    /// Abre con F9 en cualquier momento, o con el botón "Jefes" en el menú principal y en el mapa del cuerpo.
    /// Solo existe en el Editor y en compilaciones de desarrollo ("Development Build"); en el juego final no aparece.
    ///
    /// Cómo llega: carga el nivel del jefe, da por superadas las arenas anteriores y te pone justo antes de la arena
    /// del jefe (o, en los vuelos, unos metros antes del jefe). El punto de regreso queda ahí: si mueres, reintentas.
    /// </summary>
    public class BossSelect : MonoBehaviour
    {
        private struct Entry
        {
            public string group, label, scene, data, component;
            public Entry(string group, string label, string scene, string data, string component = null)
            { this.group = group; this.label = label; this.scene = scene; this.data = data; this.component = component; }
        }

        private static readonly Entry[] Bosses =
        {
            new Entry("Digestivo", "Sarro", "Digestivo_Boca", "Jefe_Sarro"),
            new Entry("Digestivo", "Minijefe: Candida", "Digestivo_Boca", "Jefe_Candida", "MiniBoss"),
            new Entry("Digestivo", "Minijefe: H. pylori madre", "Digestivo_Estomago", "Jefe_HPyloriMadre", "MiniBoss"),
            new Entry("Digestivo", "Minijefe: colonia C. difficile", "Digestivo_IntestinoGrueso", "Jefe_CDifficile", "MiniBoss"),
            new Entry("Digestivo", "Bezoar", "Digestivo_Estomago", "Jefe_Bezoar"),
            new Entry("Digestivo", "Tenia", "Digestivo_IntestinoDelgado", "Jefe_Tenia"),
            new Entry("Digestivo", "Lombriz", "Digestivo_IntestinoGrueso", "Jefe_Lombriz"),
            new Entry("Respiratorio", "Rinovirus", "Respiratorio_Nariz", "Jefe_RinovirusCornete"),
            new Entry("Respiratorio", "Absceso", "Respiratorio_Amigdalas", "Jefe_Absceso"),
            new Entry("Respiratorio", "Tos ferina", "Respiratorio_Traquea", "Jefe_TosFerina"),
            new Entry("Respiratorio", "Colmena", "Respiratorio_Pulmones", "Jefe_Colmena"),
            new Entry("Respiratorio", "Minijefe: mastocito", "Respiratorio_Nariz", "Jefe_Mastocito", "MiniBoss"),
            new Entry("Respiratorio", "Minijefe: difteria", "Respiratorio_Traquea", "Jefe_Difteria", "MiniBoss"),
            new Entry("Respiratorio", "Minijefe: VSR", "Respiratorio_Pulmones", "Jefe_VSR", "MiniBoss"),
            new Entry("Nervioso", "Poliovirus (carrera completa)", "Nervioso_Medula", "Jefe_Poliovirus", "PolioRace"),
            new Entry("Nervioso", "Poliovirus (solo pelea final)", "Nervioso_Medula", "Jefe_Poliovirus", "PolioArena"),
            new Entry("Nervioso", "Toxoplasma", "Nervioso_Ojo", "Jefe_Toxoplasma"),
            new Entry("Nervioso", "Rabia", "Nervioso_Hipocampo", "Jefe_Rabia"),
            new Entry("Nervioso", "Minijefe: cisticerco", "Nervioso_Cerebro", "Jefe_Cisticerco", "MiniBoss"),
            new Entry("Circulatorio", "Ateroma (vuelo)", "Circulatorio_ArteriasVenas", "Jefe_Ateroma", "AtheromaBoss"),
            new Entry("Circulatorio", "Plasmodium (vuelo)", "Circulatorio_ArteriasVenas", "Jefe_Plasmodium", "PlasmodiumBoss"),
            new Entry("Circulatorio", "Gran Trombo (vuelo)", "Circulatorio_ArteriasVenas", "Jefe_GranTrombo", "GreatThrombusBoss"),
            new Entry("Circulatorio", "T. cruzi", "Circulatorio_Corazon", "Jefe_TCruzi"),
            new Entry("Circulatorio", "Epstein-Barr", "Circulatorio_Bazo", "Jefe_EpsteinBarr"),
            new Entry("Circulatorio", "Cálculo", "Circulatorio_Rinon", "Jefe_Calculo"),
            new Entry("Circulatorio", "Proteus", "Circulatorio_Rinon", "Jefe_ProteusColonia"),
            new Entry("Final", "Homúnculo", "Final_Homunculo", "Jefe_Homunculo", "HomunculusFight"),
        };

        private static BossSelect instance;
        private bool open;
        private Vector2 scroll;
        private string status;

        public static bool Available => Application.isEditor || Debug.isDebugBuild;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (!Available || instance != null) return;
            var go = new GameObject("Sala de jefes (pruebas)");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<BossSelect>();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame) open = !open;
        }

        private static bool InMenu
        {
            get
            {
                string scene = SceneManager.GetActiveScene().name;
                return scene == SceneNames.MainMenu || scene == SceneNames.BodyMap;
            }
        }

        private void OnGUI()
        {
            float scale = Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale, h = Screen.height / scale;
            GUI.depth = -1000;

            if (!open)
            {
                if (InMenu && GUI.Button(new Rect(w - 130f, 10f, 120f, 34f), "Jefes (F9)")) open = true;
                return;
            }

            var area = new Rect(w * 0.5f - 210f, 30f, 420f, h - 60f);
            GUI.Box(area, "SALA DE JEFES (solo pruebas)");
            GUILayout.BeginArea(new Rect(area.x + 10f, area.y + 28f, area.width - 20f, area.height - 38f));
            if (!string.IsNullOrEmpty(status)) GUILayout.Label(status);
            scroll = GUILayout.BeginScrollView(scroll);
            string group = null;
            foreach (Entry e in Bosses)
            {
                if (e.group != group)
                {
                    group = e.group;
                    GUILayout.Label("— " + group + " —");
                }
                if (GUILayout.Button(e.label, GUILayout.Height(30f))) Go(e);
            }
            GUILayout.EndScrollView();
            if (GUILayout.Button("Cerrar (F9)", GUILayout.Height(30f))) open = false;
            GUILayout.EndArea();
        }

        private void Go(Entry e)
        {
            open = false;
            status = null;
            Time.timeScale = 1f;
            LevelData level = GameSession.Catalog != null ? GameSession.Catalog.FindLevelByScene(e.scene) : null;
            if (level != null) GameSession.StartLevel(level);
            else SceneManager.LoadScene(e.scene);
            StartCoroutine(JumpWhenReady(e));
        }

        private IEnumerator JumpWhenReady(Entry e)
        {
            // Espera a que la escena nueva tenga jugador y LevelManager.
            yield return null;
            float wait = 0f;
            while ((PlayerController.Current == null || LevelManager.Current == null) && wait < 5f)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return null;
            LevelManager level = LevelManager.Current;
            if (level == null || PlayerController.Current == null) { status = "No encontré el jugador en " + e.scene; open = true; yield break; }

            // Poliovirus: la carrera empieza al inicio del nivel; la pelea final, antes del tronco encefálico.
            if (e.component == "PolioRace") yield break;
            if (e.component == "PolioArena")
            {
                PolioBoss polio = FindAnyObjectByType<PolioBoss>();
                if (polio != null) { level.DebugJumpTo(polio.ArenaStartX - 3f, polio.FloorY); yield break; }
            }

            // Minijefes (MiniBossBase): justo antes de su arena.
            if (e.component == "MiniBoss")
            {
                foreach (MiniBossBase mini in FindObjectsByType<MiniBossBase>())
                {
                    EnemyHealth h = mini.GetComponent<EnemyHealth>();
                    if (h == null || h.Data == null || h.Data.name != e.data) continue;
                    level.DebugJumpTo(mini.ArenaFrom - 2.5f, mini.Floor);
                    yield break;
                }
            }

            // 1) Jefe dentro de una arena: justo antes de que empiece.
            foreach (ArenaZone arena in level.Arenas)
            {
                if (arena == null || !HasBoss(arena, e.data)) continue;
                float x = Mathf.Min(arena.triggerX, arena.RespawnX) - 1.5f;
                level.DebugJumpTo(x, arena.floorY, arena);
                yield break;
            }

            // 2) Jefe puesto en el nivel (los del vuelo, el Homúnculo...): unos metros antes de él.
            Transform boss = FindBoss(e);
            if (boss != null)
            {
                FlightRoute route = FlightRoute.Current;
                if (route != null)
                {
                    route.DebugPrepareSkip(boss.position);
                    level.DebugJumpTo(boss.position.x - route.HalfWidth * 2.2f, float.NaN);
                }
                else level.DebugJumpTo(boss.position.x - 7f, boss.position.y);
                yield break;
            }

            status = e.label + ": no lo encontré en la escena; empiezas desde el inicio del nivel.";
        }

        private static bool HasBoss(ArenaZone arena, string dataName)
        {
            foreach (Wave wave in arena.waves)
                foreach (SpawnEntry s in wave.entries)
                    if (s != null && s.data != null && s.data.name == dataName) return true;
            return false;
        }

#pragma warning disable CS0618 // La API cambia entre versiones de Unity 6; esta sigue funcionando.
        private static Transform FindBoss(Entry e)
        {
            if (!string.IsNullOrEmpty(e.component))
                foreach (MonoBehaviour m in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (m != null && m.GetType().Name == e.component) return m.transform;
            foreach (EnemyHealth h in FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (h != null && h.Data != null && h.Data.name == e.data) return h.transform;
            return null;
        }
#pragma warning restore CS0618
    }
}
