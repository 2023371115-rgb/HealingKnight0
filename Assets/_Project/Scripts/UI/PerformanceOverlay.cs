using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HealingKnight.UI
{
    /// <summary>
    /// Medidor de rendimiento para el reporte del Profiler (AU 4.1). F3 lo muestra u oculta; F4 graba 60 s de
    /// muestras (una por segundo) en un CSV en la carpeta de datos del juego, para hacer la gráfica de FPS y memoria.
    /// Lee los mismos contadores que el Profiler de Unity con ProfilerRecorder:
    ///   FPS (promedio y peor cuadro del último segundo), ms del hilo principal, "Total Used Memory",
    ///   "GC Allocated In Frame" (basura por cuadro) y "Batches Count" (llamadas de dibujo).
    /// Está en todas las escenas (se crea solo) y cuando está oculto casi no cuesta nada.
    /// F5 (solo Editor y builds de desarrollo): prueba de estrés, deja 20 enemigos activos alrededor del jugador.
    /// </summary>
    public class PerformanceOverlay : MonoBehaviour
    {
        private const int RecordSeconds = 60;

        private ProfilerRecorder mainThread, totalMemory, gcPerFrame, batches;
        private bool visible;
        private float frames, worstFrame, timer, fps, worstFps;
        private string text = "";
        private GUIStyle style;

        private StringBuilder csv;
        private float recordTimer;
        private int recordedSeconds;
        private string lastFile;
        private int lastStress = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var go = new GameObject("Medidor de rendimiento (F3)");
            DontDestroyOnLoad(go);
            go.AddComponent<PerformanceOverlay>();
        }

        private void OnEnable()
        {
            mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 15);
            totalMemory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            gcPerFrame = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
        }

        private void OnDisable()
        {
            mainThread.Dispose();
            totalMemory.Dispose();
            gcPerFrame.Dispose();
            batches.Dispose();
        }

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k != null && k.f3Key.wasPressedThisFrame) visible = !visible;
            if (k != null && k.f4Key.wasPressedThisFrame) StartRecording();
            if (k != null && k.f5Key.wasPressedThisFrame && Debug.isDebugBuild)
            {
                lastStress = HealingKnight.Gameplay.Enemies.StressTest.Spawn(20);   // prueba de estrés (solo desarrollo)
                visible = true;
                Refresh();
            }

            float dt = Time.unscaledDeltaTime;
            frames++;
            worstFrame = Mathf.Max(worstFrame, dt);
            timer += dt;
            if (timer >= 1f)
            {
                fps = frames / timer;
                worstFps = worstFrame > 0f ? 1f / worstFrame : 0f;
                frames = 0f; timer = 0f; worstFrame = 0f;
                if (csv != null) Sample();
                if (visible) Refresh();
            }
        }

        private static double Mb(long bytes) => bytes / (1024.0 * 1024.0);

        private double MainThreadMs()
        {
            if (!mainThread.Valid || mainThread.Count == 0) return Time.unscaledDeltaTime * 1000.0;
            double sum = 0;
            int n = mainThread.Count;
            for (int i = 0; i < n; i++) sum += mainThread.GetSample(i).Value;
            return sum / n / 1e6;   // nanosegundos -> ms
        }

        private void Refresh()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"FPS {fps:0}  (peor {worstFps:0})");
            sb.AppendLine($"Hilo principal {MainThreadMs():0.0} ms");
            if (totalMemory.Valid) sb.AppendLine($"Memoria total {Mb(totalMemory.LastValue):0} MB");
            if (gcPerFrame.Valid) sb.AppendLine($"GC por cuadro {gcPerFrame.LastValue / 1024.0:0.0} KB");
            if (batches.Valid) sb.AppendLine($"Batches {batches.LastValue}");
            sb.AppendLine($"Enemigos activos {HealingKnight.Gameplay.Enemies.EnemyHealth.Active.Count}");
            if (csv != null) sb.AppendLine($"<color=#ff7070>GRABANDO {recordedSeconds}/{RecordSeconds} s</color>");
            else if (lastFile != null) sb.AppendLine($"Guardado: {Path.GetFileName(lastFile)}");
            if (lastStress >= 0) sb.AppendLine($"Estrés: +{lastStress} enemigos");
            sb.Append(Debug.isDebugBuild ? "F3 ocultar · F4 grabar 60 s · F5 estrés" : "F3 ocultar · F4 grabar 60 s");
            text = sb.ToString();
        }

        private void StartRecording()
        {
            if (csv != null) return;
            csv = new StringBuilder("segundo;escena;fps;peor_fps;hilo_principal_ms;memoria_total_mb;gc_por_cuadro_kb;batches;enemigos\n");
            recordedSeconds = 0;
            visible = true;
            Refresh();
        }

        private void Sample()
        {
            recordedSeconds++;
            csv.AppendLine(string.Join(";",
                recordedSeconds,
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                fps.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),
                worstFps.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),
                MainThreadMs().ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                (totalMemory.Valid ? Mb(totalMemory.LastValue) : 0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),
                (gcPerFrame.Valid ? gcPerFrame.LastValue / 1024.0 : 0).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                batches.Valid ? batches.LastValue : 0,
                HealingKnight.Gameplay.Enemies.EnemyHealth.Active.Count));
            if (recordedSeconds < RecordSeconds) return;
            try
            {
                lastFile = Path.Combine(Application.persistentDataPath, $"rendimiento_{System.DateTime.Now:yyyyMMdd_HHmmss}.csv");
                File.WriteAllText(lastFile, csv.ToString());
                Debug.Log($"[Rendimiento] Muestras guardadas en {lastFile}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[Rendimiento] No se pudo guardar el CSV: {e.Message}");
            }
            csv = null;
        }

        private void OnGUI()
        {
            if (!visible) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = Mathf.RoundToInt(Screen.height / 50f), richText = true };
                style.normal.textColor = Color.white;
            }
            if (string.IsNullOrEmpty(text)) Refresh();
            float w = Screen.height * 0.36f, h = Screen.height * 0.26f;
            GUI.Box(new Rect(Screen.width - w - 12f, Screen.height * 0.2f, w, h), text, style);
        }
    }
}
