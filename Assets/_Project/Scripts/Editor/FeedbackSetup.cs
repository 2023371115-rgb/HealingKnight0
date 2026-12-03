using HealingKnight.Gameplay.Effects;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HealingKnight.EditorTools
{
    /// <summary>
    /// Pulido visual (lo usa "Regenerar proyecto base"):
    ///  - Post-procesado: un perfil de Volume (URP) por sistema con Bloom, Viñeta, Ajustes de color y Aberración
    ///    cromática (en 0; ScreenFeedback la sube al recibir daño). Cada nivel lleva un Volume global con su perfil.
    ///  - Partículas: la textura (círculo suave) y el material que usan los ParticleSystem de ParticleFX.
    /// </summary>
    public static class FeedbackSetup
    {
        public const string ProfileFolder = DataSetup.DataFolder + "/PostProcesado";
        public const string FxFolder = DataSetup.DataFolder + "/Resources/FX";

        /// <summary>Volume global del nivel con el perfil de su sistema + la reacción a golpes (ScreenFeedback).</summary>
        public static void AddLevelVolume(Camera cam, string system)
        {
            if (cam != null) cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var go = new GameObject("Post-procesado");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = ProfileFor(system);
            go.AddComponent<ScreenFeedback>();
        }

        public static VolumeProfile ProfileFor(string system)
        {
            if (string.IsNullOrEmpty(system)) system = "Digestivo";
            string path = $"{ProfileFolder}/Volumen_{system}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) return profile;

            SetupUtils.EnsureFolder(ProfileFolder);
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            // Valores por sistema: cuánto brilla, color del brillo y de la viñeta, saturación.
            float bloomIntensity = 0.6f, vignetteIntensity = 0.28f, saturation = 10f, contrast = 8f;
            Color bloomTint = Color.white, vignetteColor = new Color(0.12f, 0.02f, 0.04f);
            switch (system)
            {
                case "Respiratorio": bloomIntensity = 0.7f; bloomTint = new Color(0.8f, 0.92f, 1f); vignetteColor = new Color(0.03f, 0.06f, 0.14f); saturation = 6f; break;
                case "Nervioso": bloomIntensity = 0.95f; bloomTint = new Color(0.9f, 0.75f, 1f); vignetteColor = new Color(0.08f, 0.02f, 0.14f); vignetteIntensity = 0.32f; break;
                case "Circulatorio": bloomIntensity = 0.8f; bloomTint = new Color(1f, 0.8f, 0.8f); vignetteColor = new Color(0.16f, 0f, 0.03f); vignetteIntensity = 0.3f; break;
                // Jefe final (Paciente 000): todo un poco más morado y oscuro en las orillas.
                case "Final": bloomIntensity = 1f; bloomTint = new Color(0.95f, 0.7f, 1f); vignetteColor = new Color(0.14f, 0.02f, 0.16f); vignetteIntensity = 0.36f; saturation = 12f; break;
            }

            Bloom bloom = Add<Bloom>(profile);
            bloom.intensity.Override(bloomIntensity);
            bloom.threshold.Override(0.85f);
            bloom.scatter.Override(0.65f);
            bloom.tint.Override(bloomTint);

            Vignette vignette = Add<Vignette>(profile);
            vignette.intensity.Override(vignetteIntensity);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(vignetteColor);

            ColorAdjustments color = Add<ColorAdjustments>(profile);
            color.saturation.Override(saturation);
            color.contrast.Override(contrast);

            ChromaticAberration aberration = Add<ChromaticAberration>(profile);
            aberration.intensity.Override(0f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T component = profile.Add<T>(true);
            component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        /// <summary>Material de las partículas: círculo suave blanco (el color lo pone cada partícula).</summary>
        public static void CreateParticleMaterial()
        {
            string matPath = FxFolder + "/Particula.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(matPath) != null) return;
            SetupUtils.EnsureFolder(FxFolder);

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "ParticulaTextura";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);                 // borde suave
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            AssetDatabase.CreateAsset(tex, FxFolder + "/ParticulaTextura.asset");

            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var mat = new Material(shader) { name = "Particula" };
            mat.mainTexture = tex;
            AssetDatabase.CreateAsset(mat, matPath);
        }
    }
}
