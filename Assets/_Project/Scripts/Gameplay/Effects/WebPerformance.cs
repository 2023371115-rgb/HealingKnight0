using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace HealingKnight.Gameplay.Effects
{
    /// <summary>
    /// Ajustes SOLO para la versión Web (WebGL), donde el navegador usa un solo núcleo y la gráfica rinde menos.
    /// El .exe y el Editor no cambian.
    ///  - Sin post-procesado (Bloom, viñeta, aberración): es lo que más pesa en una laptop.
    ///  - En pantallas grandes, dibuja a menor resolución interna (renderScale) y sin antialiasing MSAA.
    ///  - La mitad de partículas por efecto (ParticleFX) y un NavMesh más grueso (LevelNavMesh): menos tirones.
    /// </summary>
    public static class WebPerformance
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        public const bool IsWeb = true;
#else
        public const bool IsWeb = false;
#endif

        /// <summary>Cuántas partículas sacar de 'count' (en Web, la mitad).</summary>
        public static int Particles(int count) => IsWeb ? Mathf.Max(1, (count + 1) / 2) : count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
#pragma warning disable CS0162 // IsWeb es constante: fuera de la web lo de abajo no corre, a propósito
            if (!IsWeb) return;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.msaaSampleCount = 1;
                // Pantalla grande (o con zoom de Windows): se dibuja más chico y se estira; casi no se nota.
                urp.renderScale = Screen.width > 1600 ? 0.7f : Screen.width > 1100 ? 0.85f : 1f;
            }
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
#pragma warning restore CS0162
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
#pragma warning disable CS0618
            foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
#pragma warning restore CS0618
            {
                var data = cam.GetComponent<UniversalAdditionalCameraData>();
                if (data != null) data.renderPostProcessing = false;
            }
#pragma warning disable CS0618
            foreach (Volume v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) v.enabled = false;
#pragma warning restore CS0618
        }
    }
}
