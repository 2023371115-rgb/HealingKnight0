using HealingKnight.Gameplay.Level;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HealingKnight.Gameplay.Audio
{
    /// <summary>
    /// Música de cada nivel, elegida por el nombre de la escena (igual que el ambiente):
    ///   "Digestivo_Estomago" → Musica_Digestivo_Estomago si existe, si no Musica_Digestivo.
    /// Al empezar un jefe cambia (con fundido) a la misma con "_Jefe" (Musica_Digestivo_Jefe) y al terminar regresa.
    /// Los archivos van en Assets/_Project/Audio/Resources/Music. Si no hay archivo, no suena nada.
    /// Al morir y recargar la escena, la música sigue sin reiniciarse.
    /// Si el nivel tiene música ADAPTATIVA (Resources/MusicAdaptive/&lt;escena&gt;), se usa esa (ver AdaptiveMusic).
    /// El menú y el mapa usan Musica_Mapa (o la del digestivo si no existe).
    /// Con música adaptativa: los MINIJEFES usan la versión reducida del tema de jefe y, al MORIR un jefe o
    /// minijefe (su vida llega a cero), suena su remate de victoria.
    /// </summary>
    public static class Music
    {
        private const string Folder = "Music";
        private const float FadeSeconds = 1.2f;

        private static AudioSource a, b;      // dos fuentes para mezclar una con otra
        private static AudioSource current;
        private static AudioClip levelTrack;
        private static string baseName;
        private static Enemies.EnemyHealth watchedBoss;   // para oír cuándo muere (remate de victoria)

        /// <summary>Canción adaptativa de la pelea final (Paciente 000). Si no existe, se usa la del Ojo, como antes.</summary>
        public const string FinalMusicKey = "Final_Paciente000";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            a = b = current = null;
            levelTrack = null;
            baseName = null;
            watchedBoss = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            GameplayEvents.BossStarted -= OnBossStarted;
            GameplayEvents.BossStarted += OnBossStarted;
            GameplayEvents.BossEnded -= OnBossEnded;
            GameplayEvents.BossEnded += OnBossEnded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static AudioClip Load(string name) =>
            string.IsNullOrEmpty(name) ? null : Resources.Load<AudioClip>($"{Folder}/{name}");

        /// <summary>
        /// El jefe final (escena "Final_...") no es de ningún sistema: usa el sonido del OJO (inquietante) y, al empezar
        /// la pelea, la canción de jefe del Sistema Nervioso. Las demás escenas se quedan con su nombre.
        /// </summary>
        public static string AudioSceneFor(string sceneName) =>
            sceneName != null && sceneName.StartsWith("Final_") ? "Nervioso_Ojo" : sceneName;

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive) return;
            WatchBoss(null);
            string name = AudioSceneFor(scene.name ?? "");
            int cut = name.IndexOf('_');
            string system = cut > 0 ? name.Substring(0, cut) : name;

            // El menú principal y el mapa no son de un sistema: usan su pista (Musica_Mapa si existe; si no, la del
            // digestivo, idea del equipo). ANTES se apaga la canción del nivel de donde vienes: si no, al salir al mapa
            // (y en el final del juego, que sale en el mapa) se oían las dos encimadas.
            if (name == "MainMenu" || name == "BodyMap")
            {
                AdaptiveMusic.Stop();
                AudioClip map = Load("Musica_Mapa");
                baseName = map != null ? "Musica_Mapa" : "Musica_Digestivo";
                levelTrack = map != null ? map : Load(baseName);
                PlayTrack(levelTrack);
                return;
            }

            // Si el nivel tiene música adaptativa (por capas), esa manda y la pista normal se apaga de inmediato
            // (con fundido se oían las dos un momento). La pelea final tiene la suya (si falta, la del Ojo).
            bool final = scene.name != null && scene.name.StartsWith("Final_");
            if ((final && AdaptiveMusic.TryPlayLevel(FinalMusicKey)) || AdaptiveMusic.TryPlayLevel(name))
            {
                StopAll();
                return;
            }

            AudioClip specific = Load("Musica_" + name);
            baseName = specific != null ? "Musica_" + name : "Musica_" + system;
            levelTrack = specific != null ? specific : Load(baseName);
            // El mundo secreto no tenía música (se oía en silencio): usa la pista del mapa, misteriosa.
            if (levelTrack == null && system == "Secreto")
            {
                baseName = "Musica_Mapa";
                levelTrack = Load(baseName);
            }
            PlayTrack(levelTrack);
        }

        private static void OnBossStarted(string bossName, Enemies.EnemyHealth health)
        {
            WatchBoss(health);
            bool mini = health != null && health.GetComponent<Enemies.MiniBossBase>() != null;
            string id = health != null && health.Data != null ? health.Data.name : null;
            if (mini ? AdaptiveMusic.TryMiniBoss() : AdaptiveMusic.TryBoss(id)) return;
            AudioClip boss = Load(baseName + "_Jefe");
            if (boss == null && baseName != null)
            {
                // "Musica_Respiratorio_Pulmones_Jefe" no existe → prueba "Musica_Respiratorio_Jefe".
                int cut = baseName.IndexOf('_', "Musica_".Length);
                if (cut > 0) boss = Load(baseName.Substring(0, cut) + "_Jefe");
            }
            if (boss != null) PlayTrack(boss);
        }

        /// <summary>Escucha la muerte del jefe que empezó (solo uno a la vez).</summary>
        private static void WatchBoss(Enemies.EnemyHealth health)
        {
            if (watchedBoss != null) watchedBoss.Died -= OnBossDied;
            watchedBoss = health;
            if (health != null) health.Died += OnBossDied;
        }

        private static void OnBossDied(Enemies.EnemyHealth health)
        {
            WatchBoss(null);
            if (AdaptiveMusic.IsActive) AdaptiveMusic.BossDefeated();
        }

        private static void OnBossEnded()
        {
            if (AdaptiveMusic.IsActive)
            {
                AdaptiveMusic.EndBoss();
                return;
            }
            PlayTrack(levelTrack);
        }

        private static void PlayTrack(AudioClip clip)
        {
            EnsureSources();
            if (clip != null && current != null && current.clip == clip && current.isPlaying) return; // ya suena

            AudioSource next = current == a ? b : a;
            if (clip != null)
            {
                next.clip = clip;
                next.volume = 0f;
                next.Play();
            }
            else next.Stop();
            current = clip != null ? next : null;
        }

        /// <summary>
        /// SILENCIO ABSOLUTO ya, sin fundido (el final del Homúnculo): se callan la canción, la música adaptativa y el
        /// ambiente. La siguiente escena pone su música como siempre.
        /// </summary>
        public static void SilenceNow()
        {
            AdaptiveMusic.Stop();
            StopAll();
            levelTrack = null;
            Ambience.Silence();
        }

        private static void StopAll()
        {
            if (a == null) return;
            foreach (AudioSource s in new[] { a, b }) { s.Stop(); s.volume = 0f; }
            current = null;
        }

        private static void EnsureSources()
        {
            if (a != null) return;
            var go = new GameObject("Musica");
            Object.DontDestroyOnLoad(go);
            a = go.AddComponent<AudioSource>();
            b = go.AddComponent<AudioSource>();
            foreach (AudioSource s in new[] { a, b })
            {
                s.loop = true;
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                s.priority = 0; // la música nunca se corta por falta de voces
            }
            go.AddComponent<MusicFader>();
        }

        /// <summary>Lo llama MusicFader cada cuadro: sube la pista actual y baja la otra.</summary>
        internal static void Tick()
        {
            if (a == null) return;
            float step = Time.unscaledDeltaTime / FadeSeconds;
            float target = CombatAudio.MusicLevel;
            foreach (AudioSource s in new[] { a, b })
            {
                float goal = s == current ? target : 0f;
                s.volume = Mathf.MoveTowards(s.volume, goal, step * Mathf.Max(target, 0.1f));
                if (s != current && s.volume <= 0f && s.isPlaying) s.Stop();
            }
        }
    }
}
