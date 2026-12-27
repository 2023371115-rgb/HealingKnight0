using System.Collections.Generic;
using HealingKnight.Gameplay.Enemies;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HealingKnight.Gameplay.Audio
{
    /// <summary>
    /// SONIDOS PROPIOS DE CADA JEFE Y MINIJEFE. Cada uno tiene su carpeta en Audio/Resources/SFX con el nombre de sus datos
    /// (Jefe_Bezoar, Jefe_TosFerina...) y adentro un archivo por evento: "Rebota.ogg". Si hay "Rebota_2", "Rebota_3"...
    /// son variaciones y se escogen al azar sin repetir la anterior. Para cambiar un sonido basta con reemplazar el archivo.
    ///
    ///   private const string Bank = "Jefe_Bezoar";
    ///   sfx = BossSfx.For(this, Bank);          // una vez (Awake/Start): también lo precarga
    ///   sfx.Play("Rebota", punto);              // un golpe, en el momento exacto del evento
    ///   sfx.Charge("CargaSalto", 0.55f);        // anticipación: su punto más fuerte cae justo cuando sale el ataque
    ///   sfx.Hold("Rueda", 0.8f, tono);          // sostenido: se llama en cada cuadro y se apaga solo al dejar de llamarlo
    ///   sfx.Idle("Grunido", 4f, 8f);              // de vez en cuando mientras está en reposo
    ///   BossSfx.At(Bank, "Esfera_Choca", punto);   // desde un proyectil o una onda, que ya no son el jefe
    ///
    /// Que no se encime ni se repita: cada evento tiene un tiempo mínimo entre una vez y otra (según lo que dura), si se
    /// repite sin parar (una lluvia de piedritas, balas que rebotan) suena más bajito y más espaciado, hay un tope de voces
    /// para todos los jefes y, si están llenas, entra el más fuerte. Todo pasa por el volumen de jefes de CombatAudio y por
    /// el de efectos que eligió el jugador (AudioPrefs): en 0 no suena nada.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossSfx : MonoBehaviour
    {
        private const int MaxVoices = 10;
        private const float Pan = 0.35f;            // cuánto se va hacia el lado de la pantalla donde ocurre
        private const float ArenaReach = 34f;       // más lejos que esto del centro de la pantalla ya no es la misma pelea
        private const float Full = 0.75f;           // volumen entre todas las voces de jefe; con 1.1 llegaba a 0 dBFS y recortaba

        // ================================================================== bancos (compartidos)

        private sealed class Sound
        {
            public readonly List<AudioClip> clips = new List<AudioClip>(3);
            public int last = -1;
            private float readyAt, streak, playedAt;

            public bool Ready(float now) => now >= readyAt;
            /// <summary>Volumen según lo seguido que ha sonado: las primeras veces completo y luego baja hasta la mitad.</summary>
            public float Fresh(float now) => 1f / (1f + 0.25f * Tiring(now));
            /// <summary>Acaba de sonar: la siguiente espera 'gap' segundos (más, si lleva rato sin parar).</summary>
            public void Played(float now, float gap)
            {
                readyAt = now + gap * (1f + 0.5f * Tiring(now));
                streak = Mathf.Min(8f, Streak(now) + 1f);
                playedAt = now;
            }

            private float Streak(float now) => Mathf.Max(0f, streak - (now - playedAt) * 1.5f);   // se olvida en unos segundos
            private float Tiring(float now) => Mathf.Max(0f, Streak(now) - 4f);
        }

        private static readonly Dictionary<string, Dictionary<string, Sound>> banks = new Dictionary<string, Dictionary<string, Sound>>();
        private static readonly List<AudioSource> voices = new List<AudioSource>(MaxVoices);
        private static readonly HashSet<string> told = new HashSet<string>();
        private static Scene loadedIn;   // al cambiar de nivel se sueltan los del anterior: no se juntan los 28 en memoria

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            banks.Clear();
            voices.Clear();
            told.Clear();
        }

        /// <summary>Carga la carpeta de sonidos de un jefe (una sola vez por nivel). Lo llaman la arena y el jefe antes de pelear.</summary>
        public static void Preload(string bank) => Load(bank);

        /// <summary>¿Ese jefe tiene ese sonido?</summary>
        public static bool Has(string bank, string evento) => Find(bank, evento) != null;

        private static Dictionary<string, Sound> Load(string bank)
        {
            if (string.IsNullOrEmpty(bank)) return null;
            Scene scene = SceneManager.GetActiveScene();
            if (scene != loadedIn)
            {
                loadedIn = scene;
                banks.Clear();
            }
            if (banks.TryGetValue(bank, out Dictionary<string, Sound> sounds)) return sounds;
            sounds = new Dictionary<string, Sound>();
            foreach (AudioClip clip in Resources.LoadAll<AudioClip>($"{Sfx.ResourcesFolder}/{bank}"))
            {
                string evento = EventOf(clip.name);
                if (!sounds.TryGetValue(evento, out Sound sound)) sounds[evento] = sound = new Sound();
                sound.clips.Add(clip);
            }
            banks[bank] = sounds;
            return sounds;
        }

        /// <summary>"Rebota_2" es una variación de "Rebota".</summary>
        private static string EventOf(string file)
        {
            int cut = file.LastIndexOf('_');
            if (cut <= 0 || cut == file.Length - 1) return file;
            for (int i = cut + 1; i < file.Length; i++)
                if (!char.IsDigit(file[i])) return file;
            return file.Substring(0, cut);
        }

        private static Sound Find(string bank, string evento)
        {
            Dictionary<string, Sound> sounds = Load(bank);
            if (sounds != null && sounds.TryGetValue(evento, out Sound sound)) return sound;
            if ((Application.isEditor || Debug.isDebugBuild) && told.Add(bank + "/" + evento))
                Debug.LogWarning($"[BossSfx] Falta el sonido Audio/Resources/{Sfx.ResourcesFolder}/{bank}/{evento}.");
            return null;
        }

        private static AudioClip Next(Sound sound)
        {
            int n = sound.clips.Count;
            int pick = n < 2 ? 0 : Random.Range(0, n);
            if (n > 1 && pick == sound.last) pick = (pick + 1) % n;
            sound.last = pick;
            return sound.clips[pick];
        }

        /// <summary>
        /// Un golpe de sonido en un punto. false = no sonó (muy lejos, muy seguido, en silencio o no existe).
        /// 'pitch' cambia el tono: más agudo = más rápido o más chico; más grave = más pesado. 'atLeast' = lo menos que se oye
        /// aunque ocurra fuera de la pantalla (ver <see cref="Heard"/>).
        /// </summary>
        public static bool At(string bank, string evento, Vector2 position, float volume = 1f, float pitch = 1f, float atLeast = 0f)
        {
            Sound sound = Find(bank, evento);
            float now = Time.unscaledTime;
            if (sound == null || !sound.Ready(now)) return false;
            float level = volume * Heard(position, atLeast) * sound.Fresh(now);
            if (level < 0.02f || AudioPrefs.Effects <= 0f) return false;
            AudioSource voice = FreeVoice(level);
            if (voice == null) return false;

            voice.Stop();
            AudioClip clip = Next(sound);
            float wobble = sound.clips.Count > 1 ? 0.035f : 0.06f;
            voice.clip = clip;
            voice.pitch = Mathf.Clamp(pitch * (1f + Random.Range(-wobble, wobble)), 0.4f, 2.5f);
            voice.volume = Room(Mathf.Clamp01(level * Random.Range(0.9f, 1f) * CombatAudio.Bosses * AudioPrefs.Effects));
            voice.panStereo = PanOf(position);
            voice.Play();
            // Un sonido corto se puede repetir enseguida; uno largo (un rugido) no se encima con él mismo.
            sound.Played(now, Mathf.Clamp(clip.length * 0.3f, 0.08f, 0.6f));
            return true;
        }

        /// <summary>
        /// Varios golpes en el mismo instante (azota, tiembla y sale la onda) se tronarían: el primero suena completo y los que
        /// lo acompañan se acomodan en lo que queda, pero nunca a menos de la mitad.
        /// </summary>
        private static float Room(float volume)
        {
            float busy = 0f;
            foreach (AudioSource v in voices)
            {
                if (v == null || !v.isPlaying || v.clip == null) continue;
                float left = 1f - Mathf.Clamp01(v.time / v.clip.length);   // casi todos van apagándose
                busy += v.volume * left * left;
            }
            return Mathf.Max(volume * 0.5f, Mathf.Min(volume, Full - busy));
        }

        /// <summary>
        /// Qué tanto se oye desde la pantalla. Los golpes y proyectiles, como cualquier efecto (0 a 8 u de la orilla). Lo que
        /// hace el jefe con su cuerpo se sigue oyendo bajito en toda su arena: si no lo ves, por lo menos te avisa.
        /// </summary>
        private static float Heard(Vector2 position, float atLeast)
        {
            float k = Sfx.Audibility(position);
            if (k >= atLeast) return k;
            Camera cam = Camera.main;
            if (cam == null) return k;
            Vector2 d = position - (Vector2)cam.transform.position;
            return Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) < ArenaReach ? atLeast : k;
        }

        /// <summary>Su entrada, sus rugidos de cambio de fase y su muerte se oyen más que un ataque cualquiera.</summary>
        private static float Least(string evento) => evento == "Entra" || evento == "Enfurece" || evento == "Muere" ? 0.65f : 0.35f;

        private static float PanOf(Vector2 position)
        {
            Camera cam = Camera.main;
            if (cam == null || !cam.orthographic) return 0f;
            float side = cam.transform.InverseTransformPoint(position).x;   // (en el vuelo hacia arriba la cámara va girada)
            return Mathf.Clamp(side / Mathf.Max(0.1f, cam.orthographicSize * cam.aspect), -1f, 1f) * Pan;
        }

        /// <summary>Una voz libre; si están todas ocupadas, la que suene más bajito (si suena menos que lo nuevo).</summary>
        private static AudioSource FreeVoice(float level)
        {
            voices.RemoveAll(v => v == null);   // se borran al salir de Play
            AudioSource quietest = null;
            foreach (AudioSource v in voices)
            {
                if (!v.isPlaying) return v;
                if (quietest == null || v.volume < quietest.volume) quietest = v;
            }
            if (voices.Count < MaxVoices)
            {
                var go = new GameObject($"Voz de jefe {voices.Count}");
                DontDestroyOnLoad(go);
                AudioSource v = NewSource(go);
                voices.Add(v);
                return v;
            }
            return quietest != null && quietest.volume < level * CombatAudio.Bosses * AudioPrefs.Effects ? quietest : null;
        }

        private static AudioSource NewSource(GameObject owner)
        {
            AudioSource s = owner.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;   // 2D
            return s;
        }

        // ================================================================== el de un jefe

        /// <summary>Un sonido que se puede cortar: una carga o un sostenido.</summary>
        private sealed class Held
        {
            public AudioSource source;
            public string evento;       // null = libre
            public bool loop, leaving, paused;
            public float volume, level, startAt;
            public int frame;
        }

        private string bank;
        private EnemyHealth health;
        private readonly List<Held> held = new List<Held>();
        private float idleAt = -1f;

        /// <summary>Los sonidos de este jefe (lo agrega si no lo tenía) y los deja cargados.</summary>
        public static BossSfx For(Component owner, string bank)
        {
            if (!owner.TryGetComponent(out BossSfx sfx)) sfx = owner.gameObject.AddComponent<BossSfx>();
            sfx.bank = bank;
            Preload(bank);
            return sfx;
        }

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            if (health != null) health.Died += OnDied;
        }

        private void OnDestroy()
        {
            if (health != null) health.Died -= OnDied;
        }

        private void OnDied(EnemyHealth _) => CancelAll();

        /// <summary>Lo que hace el jefe con su cuerpo o su voz (se oye aunque esté fuera de la pantalla).</summary>
        public bool Play(string evento, float volume = 1f, float pitch = 1f) => At(bank, evento, transform.position, volume, pitch, Least(evento));
        /// <summary>Un golpe en otro punto (se apaga con la distancia).</summary>
        public bool Play(string evento, Vector2 at, float volume = 1f, float pitch = 1f) => At(bank, evento, at, volume, pitch);

        /// <summary>
        /// Anticipación: 'seconds' es lo que falta para que salga el ataque. El sonido se ajusta (un poco más rápido o más
        /// lento, o empezando más tarde) para que su final, que es lo más fuerte, caiga justo en ese momento.
        /// </summary>
        public void Charge(string evento, float seconds, float volume = 1f)
        {
            Sound sound = Find(bank, evento);
            if (sound == null || seconds <= 0f) return;
            Cancel(evento);
            Held h = Take(evento, volume, loop: false);
            AudioClip clip = Next(sound);
            float pitch = Mathf.Clamp(clip.length / seconds, 0.8f, 1.3f);
            float lasts = clip.length / pitch;
            h.source.clip = clip;
            h.source.pitch = pitch;
            h.level = volume;
            Mix(h);
            h.source.time = lasts > seconds ? Mathf.Min(clip.length * 0.95f, (lasts - seconds) * pitch) : 0f;
            h.startAt = lasts < seconds - 0.02f ? Time.time + seconds - lasts : -1f;
            if (h.startAt < 0f) h.source.Play();
        }

        /// <summary>Sostenido (bucle): llámalo en cada cuadro mientras dure; al dejar de llamarlo se apaga solo.</summary>
        public void Hold(string evento, float volume = 1f, float pitch = 1f)
        {
            Held h = null;
            foreach (Held one in held) if (one.evento == evento && one.loop && !one.leaving) { h = one; break; }
            if (h == null)
            {
                Sound sound = Find(bank, evento);
                if (sound == null) return;
                h = Take(evento, volume, loop: true);
                h.source.clip = Next(sound);
                h.source.pitch = pitch;
                h.level = 0f;
                h.source.volume = 0f;
                h.source.time = Random.Range(0f, h.source.clip.length * 0.9f);
                h.source.Play();
            }
            h.volume = volume;
            h.frame = Time.frameCount;
            h.source.pitch = Mathf.MoveTowards(h.source.pitch, Mathf.Clamp(pitch, 0.4f, 2.5f), Time.deltaTime * 4f);
        }

        /// <summary>Se llama en cada cuadro del reposo: suena de vez en cuando (cada 'min' a 'max' segundos).</summary>
        public void Idle(string evento, float min, float max, float volume = 0.6f)
        {
            if (Time.time < idleAt) return;
            if (idleAt >= 0f) Play(evento, volume);
            idleAt = Time.time + Random.Range(min, max);
        }

        /// <summary>Corta una carga o un sostenido (el ataque se canceló).</summary>
        public void Cancel(string evento)
        {
            foreach (Held h in held) if (h.evento == evento) h.leaving = true;
        }

        public void CancelAll()
        {
            foreach (Held h in held) if (h.evento != null) h.leaving = true;
        }

        private Held Take(string evento, float volume, bool loop)
        {
            Held h = null;
            foreach (Held one in held) if (one.evento == null) { h = one; break; }
            if (h == null) held.Add(h = new Held { source = NewSource(gameObject) });
            h.evento = evento;
            h.loop = h.source.loop = loop;
            h.leaving = h.paused = false;
            h.volume = volume;
            h.startAt = -1f;
            h.frame = Time.frameCount;
            return h;
        }

        private void Mix(Held h)
        {
            h.source.volume = Mathf.Clamp01(h.level * Heard(transform.position, h.loop ? 0f : 0.35f) * CombatAudio.Bosses * AudioPrefs.Effects);
            h.source.panStereo = PanOf(transform.position);
        }

        private void Update()
        {
            bool paused = Time.timeScale <= 0f;   // menú de pausa o diálogo: las cargas y los sostenidos se esperan
            foreach (Held h in held)
            {
                if (h.evento == null) continue;
                if (paused != h.paused)
                {
                    h.paused = paused;
                    if (paused) h.source.Pause();
                    else h.source.UnPause();
                }
                if (paused) continue;

                if (h.startAt >= 0f && !h.leaving)
                {
                    if (Time.time < h.startAt) continue;
                    h.startAt = -1f;
                    h.source.Play();
                }
                if (h.loop && Time.frameCount - h.frame > 1) h.leaving = true;   // ya nadie lo pide
                h.level = Mathf.MoveTowards(h.level, h.leaving ? 0f : h.volume, Time.unscaledDeltaTime * (h.leaving ? 6f : 8f));
                Mix(h);
                if (h.leaving ? h.level > 0f : h.loop || h.source.isPlaying) continue;
                h.source.Stop();
                h.evento = null;
            }
        }
    }
}
