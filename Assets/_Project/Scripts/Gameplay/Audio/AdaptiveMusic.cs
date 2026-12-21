using System;
using System.Collections.Generic;
using System.Text;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Audio
{
    /// <summary>Estado musical (con histéresis: no "parpadea" entre uno y otro).</summary>
    public enum MusicMood { Exploracion, Peligro, Combate, CombateIntenso, Jefe, Victoria }

    /// <summary>
    /// Música ADAPTATIVA: cada nivel tiene su canción separada en 6 capas que suenan a la vez, sincronizadas al
    /// milisegundo, y el juego sube o baja cada capa según la INTENSIDAD (no es el volumen: decide qué capas suenan):
    ///
    ///   Intensidad 0   (Exploración)        → Ambiente + Armonía + Melodía suave
    ///   ~0.35          (Peligro: enemigos)   → entra el Bajo
    ///   ~0.6           (Combate)             → entra la Percusión y la Melodía completa
    ///   ~0.8 … 1       (Combate intenso/jefe) → entra la capa de Combate
    /// Cómo se calcula y todos sus números: <see cref="MusicTuning"/> (Data/Resources/MusicTuning.asset).
    ///
    ///   - ARENA limpia: remate "Victoria" del nivel en el siguiente tiempo del compás.
    ///   - ÉLITE: remate corto al revelarse ("Elite") y al vencerlo ("EliteVencido"); sube la intensidad.
    ///   - MINIJEFE: versión REDUCIDA del tema de jefe del sistema (sin la melodía principal, sin "Entrada"), al
    ///     empezar el siguiente compás; al vencerlo, "Minijefe_Victoria".
    ///   - JEFE: "Sistema_Jefe" (o su tema propio, "Sistema_NombreDelJefe", si existe) con la subida "Entrada" que
    ///     cae justo al empezar un compás; al vencerlo, su "Victoria" y luego regresa la canción del nivel.
    ///   - PACIENTE 000: una canción por fase del Homúnculo (Final_Fase1..4) y su tema previo (Final_Paciente000);
    ///     en las salas de metástasis el tema se oye lejos (filtro).
    ///   - Poca vida (35 % → 15 %): filtro "bajo el agua" y un latido que se acelera. Nadando también se filtra.
    ///   - Mientras suena un remate la canción BAJA de volumen (ducking), para que no se encimen.
    ///   - Variaciones entre vueltas del loop y reacciones de la biología (latido, respiración, contracciones,
    ///     impulsos nerviosos): todas se pueden apagar en MusicTuning.
    ///
    /// Archivos: Assets/_Project/Audio/Resources/MusicAdaptive/&lt;Clave&gt;/ (Ambiente, Armonia, Melodia, Bajo,
    /// Percusion, Combate, Victoria, Entrada, Elite, EliteVencido, Minijefe_Victoria, manifest.json). Los genera
    /// Tools/Audio/generar_musica_adaptativa.py. Si un nivel no tiene carpeta, Music usa la pista normal de siempre.
    /// Para probar: en el Editor o en una build de desarrollo, F8 abre el panel de música (<see cref="MusicDebugOverlay"/>).
    /// </summary>
    public static class AdaptiveMusic
    {
        private const string Folder = "MusicAdaptive";
        private static readonly string[] Layers = { "Ambiente", "Armonia", "Melodia", "Bajo", "Percusion", "Combate" };

        [Serializable]
        private class Manifest
        {
            public string level;
            public float bpm;
            public int bars;
            public int sampleRate;
            public int samples;
            public string[] layers;
            public int generator;   // 7 = canción compuesta (v7): usa las curvas de capas v7
        }

        /// <summary>Una canción: sus 6 capas, cuándo empezó (en el reloj de audio) y su volumen general.</summary>
        private class Song
        {
            public string key;
            public double bar;              // duración de un compás (segundos)
            public double loop;             // duración de una vuelta completa (segundos)
            public double startDsp;         // cuándo empezó a sonar (AudioSettings.dspTime)
            public double fadeOutAt = double.MaxValue;
            public float gain;              // 0..1, sube al empezar y baja al reemplazarla
            public bool mini;               // la está usando un minijefe (versión reducida)
            public bool v7;                 // compuesta (v7): el Ambiente lleva la música de explorar y se retira al pelear
            public AudioSource[] sources;
            public AudioLowPassFilter[] filters;
            public readonly float[] shape = { 1f, 1f, 1f, 1f, 1f, 1f };   // máscara/variación de cada capa (suavizada)
            public AudioClip victory, entrance, miniVictory, eliteIn, eliteOut;
            public GameObject root;
        }

        private static GameObject root;
        private static readonly List<Song> songs = new List<Song>();
        private static Song levelSong, bossSong, current;
        private static AudioSource stinger, eliteStinger, heart;
        private static float intensity, target, holdUntil, danger, duck = 1f, duckDepth = 0.22f, underwater, muffle;
        private static float accent, damageBoost, nextScan, eventFloor, eventUntil, moodSince;
        private static double duckFrom, duckUntil, victoryFrom, victoryUntil, lastVictoryDsp = -10.0;
        private static bool bossOn, miniBossOn, muffled, unloadPending;
        private static int finalPhase, waveIndex, waveTotal;
        private static MusicMood mood;
        private static PlayerHealth watchedHealth;
        private static readonly List<EnemyHealth> elites = new List<EnemyHealth>();
        private static float forcedIntensity = -1f, forcedDanger = -1f;

        /// <summary>Intensidad actual (0 calma … 1 pelea fuerte).</summary>
        public static float Intensity => intensity;
        public static float Danger => danger;
        public static MusicMood Mood => mood;
        public static bool IsActive => levelSong != null;
        /// <summary>Clave de la canción que manda ahora (para depurar).</summary>
        public static string CurrentKey => current != null ? current.key : "";

        /// <summary>
        /// Cuánto se oye el AMBIENTE según el estado (1 explorando … menos en pelea y con remates). Lo usa Ambience.
        /// </summary>
        public static float AmbienceLevel
        {
            get
            {
                if (!IsActive) return 1f;
                MusicTuning t = MusicTuning.Current;
                float k;
                switch (mood)
                {
                    case MusicMood.Peligro: k = t.ambienceDanger; break;
                    case MusicMood.Combate: k = t.ambienceCombat; break;
                    case MusicMood.CombateIntenso: k = t.ambienceIntense; break;
                    case MusicMood.Jefe: k = t.ambienceBoss; break;
                    default: k = t.ambienceExploring; break;
                }
                double now = AudioSettings.dspTime;
                if (now >= duckFrom - 0.05 && now < duckUntil) k = Mathf.Min(k, t.ambienceDuringStinger);
                return k;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            root = null;
            songs.Clear();
            levelSong = bossSong = current = null;
            stinger = eliteStinger = heart = null;
            intensity = target = holdUntil = danger = underwater = muffle = 0f;
            accent = damageBoost = nextScan = eventFloor = eventUntil = moodSince = 0f;
            duck = 1f;
            duckDepth = 0.22f;
            duckFrom = duckUntil = victoryFrom = victoryUntil = 0.0;
            lastVictoryDsp = -10.0;
            bossOn = miniBossOn = muffled = unloadPending = false;
            finalPhase = waveIndex = waveTotal = 0;
            mood = MusicMood.Exploracion;
            watchedHealth = null;
            elites.Clear();
            forcedIntensity = forcedDanger = -1f;
        }

        // ------------------------------------------------------------------ lo que llama Music

        /// <summary>Al cargar una escena. Devuelve true si esa clave tiene música adaptativa.</summary>
        public static bool TryPlayLevel(string key)
        {
            if (levelSong != null && !Alive(levelSong)) ForgetSongs();
            if (SystemOf(key) != "Final") finalPhase = 0;

            // Misma escena (por ejemplo, reaparecer tras morir): la música sigue; si estaba un jefe, vuelve la normal.
            if (levelSong != null && levelSong.key == key)
            {
                if (current != levelSong) EndBoss();
                muffled = false;
                elites.Clear();
                eventUntil = 0f;
                return true;
            }

            Stop();
            Song song = LoadSong(key);
            if (song == null) return false;

            levelSong = song;
            Start(song, AudioSettings.dspTime + 0.15);
            current = song;
            return true;
        }

        /// <summary>
        /// Empezó un jefe: su canción, justo al empezar un compás. 'bossId' es el nombre de sus datos (p. ej.
        /// "Jefe_GranTrombo"): si existe la carpeta "Sistema_GranTrombo" se usa esa; si no, "Sistema_Jefe".
        /// True si se encargó (también cuando no hay canción de jefe: entonces la del nivel sube al máximo).
        /// </summary>
        public static bool TryBoss(string bossId = null)
        {
            if (!Alive(levelSong)) return false;
            bossOn = true;
            miniBossOn = false;
            string system = SystemOf(levelSong.key);
            if (system == "Final")
            {
                SwitchToBoss("Final_Fase" + Mathf.Max(1, finalPhase), false);
                return true;
            }
            if (!string.IsNullOrEmpty(bossId))
            {
                // Tema propio del jefe: solo si su carpeta trae "Entrada" (así nunca se confunde con la de un nivel).
                string own = system + "_" + (bossId.StartsWith("Jefe_") ? bossId.Substring(5) : bossId);
                if (Resources.Load<AudioClip>($"{Folder}/{own}/Entrada") != null && SwitchToBoss(own, false)) return true;
            }
            SwitchToBoss(system + "_Jefe", false);
            return true;
        }

        /// <summary>Empezó un MINIJEFE: versión reducida del tema de jefe del sistema (sin Entrada).</summary>
        public static bool TryMiniBoss()
        {
            if (!Alive(levelSong)) return false;
            bossOn = true;
            miniBossOn = true;
            string system = SystemOf(levelSong.key);
            if (system != "Final") SwitchToBoss(system + "_Jefe", true);
            return true;
        }

        /// <summary>El jefe (o minijefe) MURIÓ: suena su remate de victoria y la canción del nivel espera a que acabe.</summary>
        public static void BossDefeated()
        {
            if (!Alive(levelSong)) return;
            Song from = Alive(bossSong) ? bossSong : current;
            if (from == null) return;
            AudioClip clip = from.mini
                ? (from.miniVictory != null ? from.miniVictory : levelSong.victory)
                : from.victory;
            PlayVictory(clip, from);
        }

        public static void EndBoss()
        {
            bossOn = false;
            miniBossOn = false;
            muffled = false;
            // Al salir de Play (o al cambiar de escena) los jefes avisan que terminaron cuando las bocinas ya no existen.
            if (!Alive(levelSong) || current == levelSong) return;
            SwitchTo(levelSong, AfterStinger(current));
        }

        /// <summary>Pelea final: empezó (o va a empezar) la fase n del Homúnculo. Cambia a su canción en el compás.</summary>
        public static void SetBossPhase(int phase)
        {
            finalPhase = Mathf.Clamp(phase, 1, 4);
            if (!bossOn || miniBossOn || !Alive(levelSong) || SystemOf(levelSong.key) != "Final") return;
            SwitchToBoss("Final_Fase" + finalPhase, false);
        }

        /// <summary>Salas de metástasis: el tema del jefe se oye lejos (filtro y melodía baja).</summary>
        public static void SetMuffled(bool on) => muffled = on;

        /// <summary>Un ÉLITE se reveló: remate corto y la intensidad sube mientras esté cerca.</summary>
        public static void EliteAppeared(EnemyHealth elite)
        {
            if (elite != null && !elites.Contains(elite)) elites.Add(elite);
            if (Alive(levelSong) && current == levelSong) PlayElite(levelSong.eliteIn);
        }

        public static void EliteDefeated(EnemyHealth elite)
        {
            elites.Remove(elite);
            if (Alive(levelSong) && current == levelSong) PlayElite(levelSong.eliteOut);
        }

        /// <summary>Acento (0..1): la percusión y el bajo suben un instante. Para latidos, contracciones, impulsos.</summary>
        public static void Accent(float strength)
        {
            if (!IsActive) return;
            accent = Mathf.Max(accent, Mathf.Clamp01(strength));
        }

        /// <summary>Evento especial: la intensidad no baja de 'level' durante 'seconds'.</summary>
        public static void HoldEvent(float level, float seconds)
        {
            if (!IsActive) return;
            if (Time.time >= eventUntil || level >= eventFloor) eventFloor = Mathf.Clamp01(level);
            eventUntil = Mathf.Max(eventUntil, Time.time + seconds);
        }

        /// <summary>Digestivo: una contracción (peristalsis, movimiento de masa) está pasando.</summary>
        public static void OnContraction(float seconds, bool accentNow)
        {
            MusicTuning t = MusicTuning.Current;
            if (!t.stomachContractions) return;
            HoldEvent(t.contraction, seconds);
            if (accentNow) Accent(1f);
        }

        /// <summary>Nervioso: pasó un impulso (nodo de Ranvier).</summary>
        public static void OnImpulse()
        {
            MusicTuning t = MusicTuning.Current;
            if (t.nerveImpulses) Accent(t.impulseAccent);
        }

        public static void Stop()
        {
            // Todo lo que suene de antes se calla YA (no al final del cuadro): canciones (también las que hayan
            // quedado sueltas), los remates y el latido. Así nunca se enciman dos canciones al cambiar de escena.
            if (root != null)
                foreach (AudioSource src in root.GetComponentsInChildren<AudioSource>(true))
                    if (src != null) { src.Stop(); if (src != heart) src.volume = 0f; }
            bool freed = false;
            foreach (Song s in songs)
                if (s != null && s.root != null) { Release(s); freed = true; }
            songs.Clear();
            if (root != null)
                foreach (Transform child in root.transform)
                    if (child.name.StartsWith("Cancion_")) UnityEngine.Object.Destroy(child.gameObject);
            if (stinger != null) stinger.clip = null;
            if (eliteStinger != null) eliteStinger.clip = null;
            levelSong = bossSong = current = null;
            bossOn = miniBossOn = muffled = false;
            elites.Clear();
            eventUntil = accent = damageBoost = 0f;
            waveIndex = waveTotal = 0;
            duckFrom = duckUntil = victoryFrom = victoryUntil = 0.0;
            if (heart != null) { heart.volume = 0f; heart.pitch = 1f; if (heart.clip != null) heart.Play(); }
            // Los clips de la canción anterior se sueltan de la memoria (en celular cada canción pesa decenas de MB).
            if (freed) unloadPending = true;
        }

        // ------------------------------------------------------------------ cargar y tocar

        private static Song LoadSong(string key)
        {
            var text = Resources.Load<TextAsset>($"{Folder}/{key}/manifest");
            if (text == null) return null;
            Manifest m = JsonUtility.FromJson<Manifest>(text.text);
            if (m == null || m.bpm <= 0f) return null;

            EnsureRoot();
            var song = new Song { key = key, bar = 60.0 / m.bpm * 4.0, sources = new AudioSource[Layers.Length], filters = new AudioLowPassFilter[Layers.Length] };
            song.loop = song.bar * Mathf.Max(1, m.bars);
            song.v7 = m.generator >= 7;
            song.root = new GameObject("Cancion_" + key);
            song.root.transform.SetParent(root.transform, false);
            for (int i = 0; i < Layers.Length; i++)
            {
                AudioClip clip = Resources.Load<AudioClip>($"{Folder}/{key}/{Layers[i]}");
                var go = new GameObject(Layers[i]);
                go.transform.SetParent(song.root.transform, false);
                AudioSource s = go.AddComponent<AudioSource>();
                s.clip = clip;
                s.loop = true;
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                s.priority = 0;
                s.volume = 0f;
                song.sources[i] = s;
                song.filters[i] = go.AddComponent<AudioLowPassFilter>();
                song.filters[i].cutoffFrequency = 22000f;
            }
            song.victory = Resources.Load<AudioClip>($"{Folder}/{key}/Victoria");
            song.entrance = Resources.Load<AudioClip>($"{Folder}/{key}/Entrada");
            song.miniVictory = Resources.Load<AudioClip>($"{Folder}/{key}/Minijefe_Victoria");
            song.eliteIn = Resources.Load<AudioClip>($"{Folder}/{key}/Elite");
            song.eliteOut = Resources.Load<AudioClip>($"{Folder}/{key}/EliteVencido");
            songs.Add(song);
            return song;
        }

        /// <summary>¿La canción todavía existe? (sus bocinas se destruyen al salir de Play o al cambiar de escena).</summary>
        private static bool Alive(Song song) => song != null && song.root != null;

        private static string SystemOf(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            int cut = key.IndexOf('_');
            return cut > 0 ? key.Substring(0, cut) : key;
        }

        /// <summary>Todas las capas empiezan en el MISMO instante del reloj de audio (así nunca se desfasan).</summary>
        private static void Start(Song song, double dspTime)
        {
            if (!Alive(song)) return;
            song.startDsp = dspTime;
            song.fadeOutAt = double.MaxValue;
            foreach (AudioSource s in song.sources)
            {
                if (s == null || s.clip == null) continue;
                s.Stop();
                s.timeSamples = 0;
                s.PlayScheduled(dspTime);
            }
        }

        private static void SwitchTo(Song next, double dspTime)
        {
            Song previous = current;
            Start(next, dspTime);
            next.gain = 0f;
            if (previous != null && previous != next) previous.fadeOutAt = dspTime;
            current = next;
        }

        /// <summary>
        /// Cambia a una canción de jefe (la carga si hace falta). Con 'mini' no hay Entrada y entra en el siguiente
        /// compás. False si esa canción no existe (entonces no cambia nada).
        /// </summary>
        private static bool SwitchToBoss(string key, bool mini)
        {
            Song song = Alive(bossSong) && bossSong.key == key ? bossSong : null;
            if (song == null)
            {
                song = LoadSong(key);
                if (song == null) return false;
                // Otra canción de jefe ya no sirve: si está callada se suelta ya; si suena, al terminar de bajar.
                if (Alive(bossSong) && bossSong != current && bossSong.gain <= 0f) Discard(bossSong);
                bossSong = song;
            }
            song.mini = mini;
            if (current == song) return true;
            if (current == null) current = levelSong;

            double now = AudioSettings.dspTime;
            double start = NextBar(current);
            if (!mini) start += current.bar;                        // un compás de subida
            if (start - now < 0.08) start += current.bar;           // muy encima: al siguiente
            if (!mini && song.entrance != null && stinger != null)
            {
                // La subida dura 1 compás y su golpe cae justo cuando empieza la canción del jefe.
                stinger.clip = song.entrance;
                stinger.volume = CombatAudio.MusicLevel;
                stinger.PlayScheduled(start - current.bar);
                Duck(start - current.bar, start, MusicTuning.Current.stingerDuck);
            }
            SwitchTo(song, start);
            return true;
        }

        private static void PlayVictory(AudioClip clip, Song timing)
        {
            if (clip == null || stinger == null || !Alive(timing)) return;
            double now = AudioSettings.dspTime;
            if (now - lastVictoryDsp < 2.0) return;   // ya sonó uno (p. ej. el jefe murió y su arena se cerró a la vez)
            double at = NextBeat(timing);
            lastVictoryDsp = at;
            if (eliteStinger != null) eliteStinger.Stop();   // la victoria manda
            stinger.clip = clip;
            stinger.volume = CombatAudio.MusicLevel;
            stinger.PlayScheduled(at);
            Duck(at, at + clip.length - 0.25, MusicTuning.Current.stingerDuck);
            victoryFrom = at;
            victoryUntil = at + clip.length;
            holdUntil = Time.time + 1f; // después del remate se calma pronto

            // Si ya venía el regreso a la canción del nivel (el jefe avisó que terminó antes de morir), que espere.
            if (current == levelSong && timing != levelSong && Alive(timing) && levelSong.startDsp > now)
            {
                double back = AfterStinger(timing);
                Start(levelSong, back);
                levelSong.gain = 0f;
                timing.fadeOutAt = back;
            }
        }

        private static void PlayElite(AudioClip clip)
        {
            if (clip == null || eliteStinger == null || current == null) return;
            double now = AudioSettings.dspTime;
            if (now < victoryUntil) return;   // no se encima con una victoria
            double at = NextBeat(current);
            eliteStinger.clip = clip;
            eliteStinger.volume = CombatAudio.MusicLevel * MusicTuning.Current.eliteStingerVolume;
            eliteStinger.PlayScheduled(at);
            Duck(at, at + clip.length - 0.2, MusicTuning.Current.eliteDuck);
        }

        /// <summary>Cuándo empieza el siguiente compás de esa canción (en el reloj de audio).</summary>
        private static double NextBar(Song song)
        {
            double now = AudioSettings.dspTime;
            if (song == null) return now + 0.1;
            double t = Math.Max(0.0, now - song.startDsp);
            return song.startDsp + Math.Ceiling(t / song.bar + 1e-6) * song.bar;
        }

        /// <summary>El primer compás que empieza después del remate que esté sonando (o el siguiente compás si no hay).</summary>
        private static double AfterStinger(Song song)
        {
            double at = NextBar(song);
            if (song == null || duckUntil <= at) return at;
            double t = Math.Max(0.0, duckUntil - song.startDsp);
            return song.startDsp + Math.Ceiling(t / song.bar - 0.25) * song.bar;
        }

        /// <summary>La canción baja a 'depth' entre 'from' y 'until'. Si ya había un remate, se queda el más fuerte.</summary>
        private static void Duck(double from, double until, float depth)
        {
            double now = AudioSettings.dspTime;
            if (now < duckUntil)
            {
                duckFrom = Math.Min(duckFrom, from);
                duckUntil = Math.Max(duckUntil, until);
                duckDepth = Mathf.Min(duckDepth, depth);
                return;
            }
            duckFrom = from;
            duckUntil = Math.Max(until, from);
            duckDepth = depth;
        }

        private static double NextBeat(Song song)
        {
            double now = AudioSettings.dspTime;
            if (song == null) return now + 0.05;
            double beat = song.bar / 4.0;
            double t = Math.Max(0.0, now - song.startDsp);
            return song.startDsp + Math.Ceiling(t / beat + 1e-6) * beat;
        }

        /// <summary>Suelta una canción que ya no se usa (sus bocinas y sus clips).</summary>
        private static void Discard(Song song)
        {
            if (song == null) return;
            Release(song);
            songs.Remove(song);
            if (bossSong == song) bossSong = null;
            unloadPending = true;
        }

        private static void Release(Song song)
        {
            if (song.sources != null)
                foreach (AudioSource s in song.sources)
                    if (s != null) { s.Stop(); s.clip = null; }
            song.victory = song.entrance = song.miniVictory = song.eliteIn = song.eliteOut = null;
            if (song.root != null) UnityEngine.Object.Destroy(song.root);
            song.root = null;
        }

        private static void ForgetSongs()
        {
            songs.Clear();
            levelSong = bossSong = current = null;
            bossOn = miniBossOn = muffled = false;
        }

        private static void EnsureRoot()
        {
            if (root != null) return;
            root = new GameObject("MusicaAdaptativa");
            UnityEngine.Object.DontDestroyOnLoad(root);
            stinger = MakeSource("Remate", false);
            eliteStinger = MakeSource("RemateElite", false);
            heart = MakeSource("Latido", true);
            heart.clip = Resources.Load<AudioClip>($"{Folder}/Latido");
            if (heart.clip != null) heart.Play();
            root.AddComponent<AdaptiveMusicDriver>();
#if UNITY_EDITOR || UNITY_ENABLE_CHECKS
            root.AddComponent<MusicDebugOverlay>();
#endif

            GameplayEvents.ArenaCleared -= OnArenaCleared;
            GameplayEvents.ArenaCleared += OnArenaCleared;
            GameplayEvents.WaveStarted -= OnWaveStarted;
            GameplayEvents.WaveStarted += OnWaveStarted;
            Heartbeat.Beat -= OnHeartbeat;
            Heartbeat.Beat += OnHeartbeat;
        }

        private static AudioSource MakeSource(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.loop = loop;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.priority = 0;
            s.volume = 0f;
            return s;
        }

        private static void OnArenaCleared(ArenaZone arena)
        {
            waveIndex = waveTotal = 0;
            // Con jefe, el remate que cuenta es el de su victoria (al morir).
            if (bossOn || !Alive(levelSong) || current == null) return;
            PlayVictory(levelSong.victory, current);
        }

        private static void OnWaveStarted(ArenaZone arena, int wave, int total)
        {
            waveIndex = wave;
            waveTotal = total;
        }

        private static void OnHeartbeat(int count)
        {
            MusicTuning t = MusicTuning.Current;
            if (t.heartAccents) Accent(t.heartAccent);
        }

        private static void OnPlayerDamaged()
        {
            MusicTuning t = MusicTuning.Current;
            damageBoost = Mathf.Min(damageBoost + t.damage, t.damage * 2f);
        }

        // ------------------------------------------------------------------ cada cuadro

        /// <summary>Lo llama AdaptiveMusicDriver: calcula la intensidad y mueve los volúmenes.</summary>
        internal static void Tick()
        {
            if (unloadPending)
            {
                // Un cuadro después de soltar los clips (Destroy ya pasó): se libera la memoria.
                unloadPending = false;
                Resources.UnloadUnusedAssets();
            }
            if (levelSong == null) return;
            MusicTuning t = MusicTuning.Current;
            float dt = Time.unscaledDeltaTime;
            WatchPlayer();
            UpdateIntensity(dt, t);
            UpdateDanger(dt, t);
            UpdateMood(t);
            accent = Mathf.MoveTowards(accent, 0f, dt / Mathf.Max(0.05f, t.accentSeconds));
            damageBoost = Mathf.MoveTowards(damageBoost, 0f, dt * t.damage / Mathf.Max(0.1f, t.damageFade));

            float master = CombatAudio.MusicLevel;
            double now = AudioSettings.dspTime;
            // Nadando (riñón) la música se oye apagada, como bajo el agua; al salir se aclara.
            underwater = Mathf.MoveTowards(underwater, Hazards.BuoyancyZone.PlayerSubmerged ? 1f : 0f, dt / 0.35f);
            muffle = Mathf.MoveTowards(muffle, muffled ? 1f : 0f, dt / 0.6f);
            float cutoff = Mathf.Min(Mathf.Lerp(22000f, t.lowHealthCutoff, danger), Mathf.Lerp(22000f, 1300f, underwater));
            cutoff = Mathf.Min(cutoff, Mathf.Lerp(22000f, t.metastasisCutoff, muffle));
            bool ducking = now >= duckFrom - 0.05 && now < duckUntil;
            duck = Mathf.MoveTowards(duck, ducking ? duckDepth : 1f, dt / (ducking ? 0.15f : 0.6f));

            // Pulmones: los pads respiran (solo la canción del nivel del respiratorio).
            bool breathe = t.lungBreath && t.lungCycle > 0.5f && levelSong.key.StartsWith("Respiratorio_");
            float breath = breathe ? 1f + t.lungDepth * Mathf.Sin(2f * Mathf.PI * Time.unscaledTime / t.lungCycle) : 1f;

            for (int k = songs.Count - 1; k >= 0; k--)
            {
                Song song = songs[k];
                if (!Alive(song)) { songs.RemoveAt(k); continue; }
                bool fading = now >= song.fadeOutAt;
                bool started = now >= song.startDsp;
                // La actual sube en cuanto empieza; la anterior sigue sonando completa hasta el compás del cambio.
                bool waitingToLeave = song != current && song.fadeOutAt < double.MaxValue && !fading;
                float goal = (song == current && started) || waitingToLeave ? 1f : 0f;
                song.gain = Mathf.MoveTowards(song.gain, goal, dt / (fading ? 0.5f : 0.3f));
                if (fading && song.gain <= 0f && song != current)
                {
                    foreach (AudioSource s in song.sources) s.Stop();
                    song.fadeOutAt = double.MaxValue;
                    // Las canciones de jefe que ya no tocan (fases pasadas del Homúnculo) se sueltan de la memoria.
                    if (song != levelSong && song != bossSong) { Discard(song); continue; }
                }
                for (int i = 0; i < song.sources.Length; i++)
                {
                    song.shape[i] = Mathf.MoveTowards(song.shape[i], Shape(song, i, now, t), dt / 1.2f);
                    float v = LayerWeight(i, intensity, song.v7) * song.shape[i] * song.gain * master * duck;
                    if (i == 3 || i == 4) v *= 1f + t.accentBoost * accent;                 // Bajo y Percusión
                    if ((i == 0 || i == 1) && song == levelSong) v *= breath;               // Ambiente y Armonía
                    song.sources[i].volume = Mathf.Clamp01(v);
                    song.filters[i].cutoffFrequency = cutoff;
                }
            }

            if (heart != null)
            {
                heart.volume = Mathf.Lerp(heart.volume, danger * t.heartVolume * master, dt * 4f);
                heart.pitch = Mathf.Lerp(1f, t.heartMaxPitch, danger);   // se acelera con el peligro
            }
            if (stinger != null) stinger.volume = master;
            if (eliteStinger != null) eliteStinger.volume = master * t.eliteStingerVolume;
        }

        /// <summary>
        /// Máscara de cada capa: minijefe (versión reducida), salas de metástasis (melodía lejos) y las variaciones
        /// entre vueltas del loop de la canción del nivel.
        /// </summary>
        private static float Shape(Song song, int layer, double now, MusicTuning t)
        {
            float s = 1f;
            if (song.mini && t.miniBossLayers != null && layer < t.miniBossLayers.Length) s *= Mathf.Clamp01(t.miniBossLayers[layer]);
            if (muffled && layer == 2) s *= t.metastasisMelody;
            if (t.variations && song == levelSong && song.loop > 0.0 && now >= song.startDsp)
            {
                double since = now - song.startDsp;
                int lap = (int)(since / song.loop);
                int barInLap = (int)((since - lap * song.loop) / song.bar);
                // Vuelta 2 de cada 3: la melodía descansa en la parte A. Vuelta 3: el bajo se aparta 4 compases.
                if (lap % 3 == 1 && barInLap < 8 && layer == 2 && mood <= MusicMood.Peligro) s *= t.melodyRest;
                if (lap % 3 == 2 && barInLap < 4 && layer == 3 && mood == MusicMood.Exploracion) s *= t.bassBreak;
            }
            return s;
        }

        private static void WatchPlayer()
        {
            PlayerController player = PlayerController.Current;
            PlayerHealth h = player != null ? player.Health : null;
            if (h == watchedHealth) return;
            if (watchedHealth != null) watchedHealth.Damaged -= OnPlayerDamaged;
            watchedHealth = h;
            if (h != null) h.Damaged += OnPlayerDamaged;
        }

        private static void UpdateIntensity(float dt, MusicTuning t)
        {
            // El objetivo se recalcula 5 veces por segundo (revisa a todos los enemigos).
            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + 0.2f;
                target = ComputeTarget(t);
            }
            float goal = forcedIntensity >= 0f ? forcedIntensity : Mathf.Clamp01(target + damageBoost);

            // Sube rápido, baja lento y espera antes de bajar: así no "parpadea".
            if (goal >= intensity)
            {
                intensity = Mathf.MoveTowards(intensity, goal, dt / Mathf.Max(0.05f, t.riseSeconds));
                if (goal > 0.05f) holdUntil = Mathf.Max(holdUntil, Time.time + t.holdSeconds);
            }
            else if (Time.time > holdUntil || forcedIntensity >= 0f)
            {
                intensity = Mathf.MoveTowards(intensity, goal, dt / Mathf.Max(0.05f, t.fallSeconds));
            }
        }

        private static float ComputeTarget(MusicTuning t)
        {
            float x = 0f, threat = 0f;
            PlayerController player = PlayerController.Current;
            if (player != null)
            {
                Vector2 p = player.Position;
                float closest = float.MaxValue, aggro = 0f;
                float r2 = t.nearRadius * t.nearRadius;
                foreach (EnemyHealth e in EnemyHealth.Active)
                {
                    if (e == null || !e.IsAlive || e.Friendly) continue;
                    float d2 = ((Vector2)e.transform.position - p).sqrMagnitude;
                    if (d2 >= r2) continue;
                    float d = Mathf.Sqrt(d2);
                    threat += Mathf.Lerp(1f, t.farWeight, Mathf.InverseLerp(t.closeRadius, t.nearRadius, d));
                    closest = Mathf.Min(closest, d);
                    EnemyBrain brain = e.GetComponent<EnemyBrain>();
                    if (brain != null)
                    {
                        int a = brain.Aggression;
                        aggro += a >= 2 ? t.attacking : a == 1 ? t.chasing : 0f;
                    }
                }
                if (threat > 0f) x = Mathf.Min(t.enemiesMax, t.firstEnemy + t.perEnemy * Mathf.Max(0f, threat - 1f));
                if (closest <= t.closeRadius) x += t.closeBonus;
                x += Mathf.Min(t.aggressionMax, aggro);

                // Élites revelados y cerca.
                float er2 = t.nearRadius * t.nearRadius * 2.25f;
                for (int i = elites.Count - 1; i >= 0; i--)
                {
                    EnemyHealth e = elites[i];
                    if (e == null || !e.IsAlive) { elites.RemoveAt(i); continue; }
                    if (((Vector2)e.transform.position - p).sqrMagnitude < er2) x = Mathf.Max(x, t.elite);
                }
            }
            if (ArenaZone.AnyRunning)
            {
                float progress = waveTotal > 1 ? Mathf.Clamp01((waveIndex - 1f) / (waveTotal - 1f)) : 0f;
                x = Mathf.Max(x, t.arena + t.waves * progress + t.arenaPerEnemy * Mathf.Min(threat, 5f));
            }
            if (Time.time < eventUntil) x = Mathf.Max(x, eventFloor);
            if (bossOn)
            {
                if (miniBossOn) x = t.miniBoss;
                else if (AxonSurf.Active != null) x = Mathf.Lerp(t.surfFirstTramo, 1f, Mathf.Clamp01((AxonSurf.Active.Tramo - 1) / 4f));
                else x = 1f;
            }
            return Mathf.Clamp01(x);
        }

        private static void UpdateDanger(float dt, MusicTuning t)
        {
            PlayerController player = PlayerController.Current;
            float goal = 0f;
            if (forcedDanger >= 0f) goal = forcedDanger;
            else if (player != null && player.Health != null && player.Health.IsAlive && player.Health.Max > 0f)
            {
                float health = player.Health.Current / player.Health.Max;
                // 0 con más de 35 % de vida, 1 con 15 % o menos.
                goal = 1f - Mathf.InverseLerp(Mathf.Min(t.lowHealthFull, t.lowHealthStart - 0.01f), t.lowHealthStart, health);
            }
            danger = Mathf.MoveTowards(danger, goal, dt / 0.8f);
        }

        private static void UpdateMood(MusicTuning t)
        {
            double now = AudioSettings.dspTime;
            MusicMood want;
            if (now >= victoryFrom && now < victoryUntil) want = MusicMood.Victoria;
            else if (bossOn) want = MusicMood.Jefe;
            else
            {
                int lvl = mood <= MusicMood.CombateIntenso ? (int)mood : 0;
                // Subir: basta cruzar el umbral. Bajar: hay que quedar el margen de histéresis abajo.
                while (lvl < 3 && intensity >= Threshold(t, lvl)) lvl++;
                while (lvl > 0 && intensity < Threshold(t, lvl - 1) - t.hysteresis) lvl--;
                want = (MusicMood)lvl;
            }
            if (want == mood) return;
            bool special = want >= MusicMood.Jefe || mood >= MusicMood.Jefe;
            if (!special && Time.unscaledTime - moodSince < t.minStateSeconds) return;
            mood = want;
            moodSince = Time.unscaledTime;
        }

        /// <summary>Umbral para pasar del estado 'level' al siguiente (0 Peligro, 1 Combate, 2 Combate intenso).</summary>
        private static float Threshold(MusicTuning t, int level) =>
            level == 0 ? t.dangerThreshold : level == 1 ? t.combatThreshold : t.intenseThreshold;

        /// <summary>
        /// Qué tan fuerte suena cada capa según la intensidad (0..1). En las canciones v7 (compuestas) el Ambiente es la
        /// música de EXPLORAR (ostinato y percusión ligera) y se retira al pelear; la Melodía se oye más al explorar.
        /// </summary>
        private static float LayerWeight(int layer, float x, bool v7)
        {
            if (v7)
            {
                switch (layer)
                {
                    case 0: return 1f - 0.7f * Ramp(0.3f, 0.9f, x);        // Ambiente (explorar)
                    case 1: return 0.8f + 0.2f * Ramp(0f, 0.5f, x);        // Armonía
                    case 2: return 0.7f + 0.3f * Ramp(0.2f, 0.6f, x);      // Melodía
                    case 3: return Ramp(0.12f, 0.4f, x);                    // Bajo
                    case 4: return Ramp(0.3f, 0.6f, x);                     // Percusión
                    default: return Ramp(0.6f, 0.92f, x);                   // Combate
                }
            }
            switch (layer)
            {
                case 0: return 1f - 0.3f * Ramp(0.6f, 1f, x);           // Ambiente
                case 1: return 0.7f + 0.3f * Ramp(0f, 0.3f, x);         // Armonía
                case 2: return 0.45f + 0.55f * Ramp(0.3f, 0.7f, x);     // Melodía
                case 3: return Ramp(0.15f, 0.45f, x);                    // Bajo
                case 4: return Ramp(0.3f, 0.6f, x);                      // Percusión
                default: return Ramp(0.65f, 0.95f, x);                   // Combate
            }
        }

        private static float Ramp(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));

        // ------------------------------------------------------------------ pruebas (panel F8)

        /// <summary>Fuerza la intensidad (0..1) para probar las capas; -1 = automática.</summary>
        public static float ForcedIntensity { get => forcedIntensity; set => forcedIntensity = value; }
        /// <summary>Fuerza el peligro (poca vida) 0..1; -1 = automático.</summary>
        public static float ForcedDanger { get => forcedDanger; set => forcedDanger = value; }

        public static void DebugVictory()
        {
            if (!Alive(levelSong) || current == null) return;
            lastVictoryDsp = -10.0;
            PlayVictory(current.mini ? current.miniVictory : current.victory, current);
        }

        public static void DebugElite(bool defeated)
        {
            if (!Alive(levelSong)) return;
            PlayElite(defeated ? levelSong.eliteOut : levelSong.eliteIn);
        }

        /// <summary>Todo lo que hace la música ahora, en texto (para el panel de pruebas).</summary>
        public static string DebugReport()
        {
            var sb = new StringBuilder();
            if (!IsActive) return "Música adaptativa: apagada (esta escena usa la pista normal o el mapa).";
            double now = AudioSettings.dspTime;
            sb.Append("Canción: ").Append(CurrentKey);
            if (current != null && current.v7) sb.Append(" (v7)");
            if (current != null && current.mini) sb.Append(" (minijefe)");
            if (levelSong != null && current != levelSong) sb.Append("   nivel: ").Append(levelSong.key);
            sb.Append('\n');
            sb.Append($"Estado: {mood}   intensidad {intensity:0.00} (objetivo {target:0.00}{(forcedIntensity >= 0f ? ", FORZADA" : "")})\n");
            sb.Append($"Peligro {danger:0.00}   agua {underwater:0.00}   metástasis {muffle:0.00}   ducking {duck:0.00}   acento {accent:0.00}\n");
            if (current != null && now >= current.startDsp)
            {
                double since = now - current.startDsp;
                int lap = current.loop > 0 ? (int)(since / current.loop) : 0;
                double inLap = since - lap * current.loop;
                int bar = (int)(inLap / current.bar);
                int beat = (int)((inLap - bar * current.bar) / (current.bar / 4.0));
                sb.Append($"Vuelta {lap + 1}   compás {bar + 1}   tiempo {beat + 1}   jefe {(bossOn ? (miniBossOn ? "MINI" : "SÍ") : "no")}   fase final {finalPhase}\n");
            }
            if (current != null)
            {
                sb.Append("Capas: ");
                for (int i = 0; i < Layers.Length; i++)
                    sb.Append(Layers[i].Substring(0, 4)).Append(' ').Append(current.sources[i].volume.ToString("0.00")).Append("  ");
                sb.Append('\n');
                sb.Append("Remates: Victoria ").Append(current.victory != null ? "sí" : "—")
                  .Append("  Entrada ").Append(current.entrance != null ? "sí" : "—")
                  .Append("  Élite ").Append(levelSong.eliteIn != null ? "sí" : "—")
                  .Append("  Minijefe ").Append(current.miniVictory != null ? "sí" : "—").Append('\n');
            }
            sb.Append($"Canciones cargadas: {songs.Count}   élites cerca: {elites.Count}   ambiente x{AmbienceLevel:0.00}");
            return sb.ToString();
        }
    }
}
