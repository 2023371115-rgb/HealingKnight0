using UnityEditor;
using UnityEngine;

namespace HealingKnight.EditorTools
{
    /// <summary>
    /// Ajustes de importación de la música adaptativa (Audio/Resources/MusicAdaptive/...):
    ///  - "Compressed In Memory": en memoria se queda comprimido y se va descomprimiendo al sonar. Las canciones duran
    ///    unos 2 minutos: descomprimidas pesarían ~130 MB cada una y el juego se trabaría al cargar la del jefe.
    ///    Las 6 capas siguen empezando en el mismo instante (PlayScheduled); lo que sí las desfasa es "Streaming".
    ///  - Vorbis calidad 70 %.
    ///  - Precargado: listo para sonar en cuanto se carga la escena.
    ///  - En ANDROID (celular) se guarda a 32 000 Hz: pesa menos y en bocinas de celular no se nota. Las 6 capas se
    ///    convierten igual, así que siguen juntas.
    /// Se aplica solo al importar; no hay que hacer nada a mano. Al cambiar la versión (GetVersion) Unity vuelve a
    /// importar esta música una vez (tarda unos minutos).
    /// </summary>
    public class MusicAdaptiveImporter : AssetPostprocessor
    {
        public override uint GetVersion() => 3;

        private void OnPreprocessAudio()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/MusicAdaptive/")) return;
            var importer = (AudioImporter)assetImporter;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = false;

            AudioImporterSampleSettings android = settings;
            android.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
            android.sampleRateOverride = 32000;
            importer.SetOverrideSampleSettings("Android", android);
        }
    }
}
