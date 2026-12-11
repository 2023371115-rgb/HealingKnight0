using System;
using System.Collections;
using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Core.Flow;
using HealingKnight.Core.Progression;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HealingKnight.Gameplay.Dialogue
{
    /// <summary>
    /// DIRECTOR DE DIÁLOGOS (uno por escena, se crea solo). Escucha las peleas y decide qué se dice:
    ///  - Al empezar un jefe (GameplayEvents.BossStarted) busca su personaje por el EnemyData y dice su
    ///    PRESENTACIÓN (cuadro que pausa; la primera vez completa, después solo su última frase en un globo).
    ///    Si ya perdiste contra él en esta sesión dice lo de "regresa".
    ///  - Fases por vida (fase2 / final, según el JSON), y la DERROTA al morir.
    ///  - Diálogos REACTIVOS mientras peleas: bomba, escudo, medicamento equivocado, golpes que rebotan,
    ///    muchos disparos fallados, quedarte quieto, poca vida, mucho tiempo sin que te peguen y cambiar de
    ///    medicamento a cada rato. Cada uno con tiempo de espera y un máximo por pelea.
    ///  - Lo que cada jefe avisa con DialogueEvents.Raise(health, "evento").
    /// Las conversaciones que pausan van al cuadro de diálogo (DialogueEvents.Presenter); las demás, en globos
    /// encima del personaje (y las líneas de NODO, en su globo de siempre).
    /// </summary>
    public class DialogueDirector : MonoBehaviour
    {
        private static DialogueDirector instance;
        private static readonly Dictionary<string, int> deaths = new Dictionary<string, int>();   // escena|personaje → muertes
        private static readonly Dictionary<string, string> voiceOverride = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> portraitOverride = new Dictionary<string, string>();

        // Pelea en curso.
        private SpeakerProfile speaker;
        private EnemyHealth boss;
        private Transform anchor;
        private Sprite bossSprite;
        private bool fighting, genericPhases, saidPhase2, saidPhase3, lowHealthSaid;
        private float lastHurt, stillSince, windowStart, switchWindowStart;
        private int windowShots, windowHits, switches;
        private Vector2 stillFrom;
        private string lastMedication;
        private readonly Dictionary<string, int> timesThisFight = new Dictionary<string, int>();
        private readonly Dictionary<string, float> lastTime = new Dictionary<string, float>();
        private PlayerController hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            deaths.Clear();
            voiceOverride.Clear();
            portraitOverride.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single)
            {
                voiceOverride.Clear();
                portraitOverride.Clear();
            }
            Ensure();
        }

        public static DialogueDirector Ensure()
        {
            if (instance != null) return instance;
            var go = new GameObject("DirectorDeDialogos");
            instance = go.AddComponent<DialogueDirector>();
            return instance;
        }

        /// <summary>Desde ahora ese personaje habla con otra voz y otros retratos (el Homúnculo cambia en cada fase).</summary>
        public static void SetLook(string speakerId, string voiceId, string portraitId)
        {
            if (string.IsNullOrEmpty(speakerId)) return;
            if (string.IsNullOrEmpty(voiceId)) voiceOverride.Remove(speakerId); else voiceOverride[speakerId] = voiceId;
            if (string.IsNullOrEmpty(portraitId)) portraitOverride.Remove(speakerId); else portraitOverride[speakerId] = portraitId;
        }

        private static string SceneName => SceneManager.GetActiveScene().name;

        private void OnEnable()
        {
            GameplayEvents.BossStarted += OnBossStarted;
            GameplayEvents.PlayerDefeated += OnPlayerDefeated;
            MedicineBomb.HitTarget += OnBombHit;
            Projectile.AnyHit += OnAnyProjectileHit;
        }

        private void OnDisable()
        {
            GameplayEvents.BossStarted -= OnBossStarted;
            GameplayEvents.PlayerDefeated -= OnPlayerDefeated;
            MedicineBomb.HitTarget -= OnBombHit;
            Projectile.AnyHit -= OnAnyProjectileHit;
            EndFight();
            HookPlayer(null);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        // ================================================================== peleas

        private void OnBossStarted(string bossName, EnemyHealth health)
        {
            SpeakerProfile s = DialogueLibrary.SpeakerForEnemy(health != null ? health.Data : null);
            if (s == null) return;
            BeginFight(s, health, health.transform, true);
            bool retry = deaths.TryGetValue(SceneName + "|" + s.id, out int d) && d > 0;
            Conversation intro = DialogueLibrary.Find(s.id, "presentacion", SceneName);
            bool introSeen = intro == null || !intro.unaVez || HasSeen(intro.id);
            if (retry && introSeen && RaiseSpeaker(s.id, "regresa", anchor, false, Vector2.zero, null)) return;
            RaiseSpeaker(s.id, "presentacion", anchor, false, Vector2.zero, null);
        }

        /// <summary>Empieza a seguir una pelea (para fases, derrota y diálogos reactivos).</summary>
        public void BeginFight(SpeakerProfile who, EnemyHealth health, Transform where, bool phasesByHealth)
        {
            EndFight();
            if (who == null || health == null) return;
            speaker = who;
            boss = health;
            anchor = where != null ? where : health.transform;
            genericPhases = phasesByHealth;
            fighting = true;
            saidPhase2 = saidPhase3 = lowHealthSaid = false;
            float now = Time.time;
            lastHurt = stillSince = windowStart = switchWindowStart = now;
            windowShots = windowHits = switches = 0;
            stillFrom = PlayerController.Current != null ? PlayerController.Current.Position : Vector2.zero;
            timesThisFight.Clear();
            bossSprite = BossSprite(anchor);
            boss.Hit += OnBossHit;
            boss.Deflected += OnBossDeflected;
            boss.Died += OnBossDied;
        }

        private void EndFight()
        {
            if (boss != null)
            {
                boss.Hit -= OnBossHit;
                boss.Deflected -= OnBossDeflected;
                boss.Died -= OnBossDied;
            }
            fighting = false;
            boss = null;
        }

        private void OnBossHit(DamageInfo info, HitResult result)
        {
            if (!fighting || info.sourceTeam != Team.Player) return;
            windowHits++;
            if (result.outcome != HitOutcome.Resisted) return;
            if (boss != null && boss.Shelled) { RaiseCurrent("bloqueado"); return; }
            if (info.medication != null && result.effectiveness == Effectiveness.Ineffective)
            {
                lastMedication = info.medication.displayName;
                RaiseCurrent("medicamento_incorrecto");
                return;
            }
            RaiseCurrent("bloqueado");   // rebotó por otra cosa (armadura, escudo, un momento en que no le entra nada)
        }

        /// <summary>Le pegaste mientras era invulnerable (el sarro con sus placas, por ejemplo).</summary>
        private void OnBossDeflected(DamageInfo info)
        {
            if (fighting) RaiseCurrent("bloqueado");
        }

        private void OnAnyProjectileHit(Projectile p, HitResult result)
        {
            if (fighting && p != null && p.SourceTeam == Team.Player && result.outcome != HitOutcome.Ignored) windowHits++;
        }

        private void OnBombHit(Hurtbox box)
        {
            if (!fighting || box == null || boss == null) return;
            EnemyHealth target = box.GetComponentInParent<EnemyHealth>();
            if (target == boss) RaiseCurrent("bomba");
        }

        private void OnBossDied(EnemyHealth health)
        {
            if (speaker == null) return;
            SpeakerProfile who = speaker;
            Vector2 last = anchor != null ? (Vector2)anchor.position + Vector2.up * TopOf(anchor) : CameraTop();
            Sprite live = BossSprite(anchor);
            if (live != null) bossSprite = live;
            EndFight();
            StartCoroutine(Defeat(who, last));
        }

        private IEnumerator Defeat(SpeakerProfile who, Vector2 where)
        {
            yield return new WaitForSecondsRealtime(1f);   // que se vea la explosión primero
            RaiseSpeaker(who.id, "derrota", null, true, where, null);
        }

        private void OnPlayerDefeated()
        {
            if (!fighting || speaker == null) return;
            string key = SceneName + "|" + speaker.id;
            deaths.TryGetValue(key, out int d);
            deaths[key] = d + 1;
        }

        // ================================================================== cada cuadro: fases y reacciones

        private void Update()
        {
            PlayerController p = PlayerController.Current;
            if (p != hooked) HookPlayer(p);
            if (!fighting) return;
            if (boss == null || !boss.IsAlive) { if (boss == null) EndFight(); return; }
            if (DialogueEvents.IsBlocking || Time.timeScale <= 0f) return;
            float now = Time.time;

            if (genericPhases && speaker != null)
            {
                float h = boss.Health01;
                if (!saidPhase2 && speaker.fase2 > 0f && h <= speaker.fase2) { saidPhase2 = true; RaiseCurrent("fase2"); }
                if (!saidPhase3 && speaker.fase3 > 0f && h <= speaker.fase3) { saidPhase3 = true; RaiseCurrent("final"); }
            }

            if (p == null || !p.Health.IsAlive) return;

            // Quieto mucho rato.
            if ((p.Position - stillFrom).sqrMagnitude > 0.5f) { stillFrom = p.Position; stillSince = now; }
            else if (now - stillSince > 7f) { stillSince = now; RaiseCurrent("quieto"); }

            // Poca vida (una vez, hasta que te cures).
            if (!lowHealthSaid && p.Health.Health01 <= 0.3f) { lowHealthSaid = true; RaiseCurrent("poca_vida"); }
            else if (p.Health.Health01 >= 0.6f) lowHealthSaid = false;

            // Mucho tiempo sin que te peguen.
            if (now - lastHurt > 35f) { lastHurt = now; RaiseCurrent("sin_dano"); }

            // Muchos disparos y ninguno le pega a nada.
            if (now - windowStart > 9f)
            {
                if (windowShots >= 14 && windowHits == 0) RaiseCurrent("fallos");
                windowStart = now;
                windowShots = windowHits = 0;
            }
        }

        private void HookPlayer(PlayerController p)
        {
            if (hooked != null)
            {
                if (hooked.Shooter != null) { hooked.Shooter.Fired -= OnFired; hooked.Shooter.MedicationChanged -= OnMedicationChanged; }
                if (hooked.Shield != null) hooked.Shield.Blocked -= OnShieldBlocked;
                if (hooked.Health != null) hooked.Health.Damaged -= OnPlayerHurt;
            }
            hooked = p;
            if (hooked == null) return;
            if (hooked.Shooter != null) { hooked.Shooter.Fired += OnFired; hooked.Shooter.MedicationChanged += OnMedicationChanged; }
            if (hooked.Shield != null) hooked.Shield.Blocked += OnShieldBlocked;
            if (hooked.Health != null) hooked.Health.Damaged += OnPlayerHurt;
        }

        private void OnFired() { if (fighting) windowShots++; }
        private void OnPlayerHurt() => lastHurt = Time.time;
        private void OnShieldBlocked() { if (fighting) RaiseCurrent("escudo"); }

        private void OnMedicationChanged(MedicationData med)
        {
            if (!fighting) return;
            float now = Time.time;
            if (now - switchWindowStart > 10f) { switchWindowStart = now; switches = 0; }
            switches++;
            if (switches >= 5)
            {
                switches = 0;
                switchWindowStart = now;
                RaiseCurrent("cambia_arma");
            }
        }

        private void RaiseCurrent(string evento)
        {
            if (speaker == null) return;
            RaiseSpeaker(speaker.id, evento, anchor, false, Vector2.zero, null);
        }

        // ================================================================== decir algo

        /// <summary>Lo de un jefe por su EnemyHealth (lo llaman sus scripts). 'follow' = otro punto que seguir (una cabeza).</summary>
        public bool RaiseForBoss(EnemyHealth health, string evento, bool useAt, Vector2 at, Transform follow = null)
        {
            if (health == null) return false;
            SpeakerProfile s = health == boss && speaker != null ? speaker : DialogueLibrary.SpeakerForEnemy(health.Data);
            if (s == null) return false;
            Transform where = follow != null ? follow : health == boss && anchor != null ? anchor : health.transform;
            return RaiseSpeaker(s.id, evento, useAt ? null : where, useAt, at, null);
        }

        /// <summary>
        /// Busca la conversación de ese personaje para ese evento y la muestra (cuadro que pausa o globos).
        /// Devuelve false si no hay nada que decir (o le toca esperar); 'onDone' se llama siempre.
        /// </summary>
        public bool RaiseSpeaker(string speakerId, string evento, Transform where, bool useAt, Vector2 at, Action onDone)
        {
            Conversation c = DialogueLibrary.Find(speakerId, evento, SceneName);
            if (c == null) { onDone?.Invoke(); return false; }

            float now = Time.unscaledTime;
            if (!c.pausa)
            {
                timesThisFight.TryGetValue(c.id, out int times);
                if (c.maxPorPelea > 0 && times >= c.maxPorPelea) { onDone?.Invoke(); return false; }
                if (lastTime.TryGetValue(c.id, out float last) && now - last < Mathf.Max(0f, c.espera)) { onDone?.Invoke(); return false; }
            }

            if (c.unaVez && HasSeen(c.id))
            {
                string again = string.IsNullOrEmpty(c.alRepetir) ? "ultima" : c.alRepetir;
                if (again != "ultima") { onDone?.Invoke(); return false; }
                DialogueLine closing = LastLineOf(c);
                if (closing == null) { onDone?.Invoke(); return false; }
                MarkUsed(c.id, now);
                StartCoroutine(Bubbles(c, new[] { closing }, where, useAt, at, onDone));
                return true;
            }

            MarkUsed(c.id, now);
            if (c.pausa && DialogueEvents.Presenter != null)
            {
                var run = new DialogueRun { conversation = c, pause = true };
                foreach (DialogueLine l in c.lineas) if (l != null) run.lines.Add(Resolve(l, c, where));
                string id = c.id;
                bool once = c.unaVez;
                run.onDone = () =>
                {
                    if (once) MarkSeen(id);
                    onDone?.Invoke();
                };
                DialogueEvents.Presenter.Present(run);
                return true;
            }

            if (c.unaVez) MarkSeen(c.id);
            StartCoroutine(Bubbles(c, c.lineas, where, useAt, at, onDone));
            return true;
        }

        private void MarkUsed(string id, float now)
        {
            timesThisFight.TryGetValue(id, out int times);
            timesThisFight[id] = times + 1;
            lastTime[id] = now;
        }

        /// <summary>La última línea del dueño de la conversación (lo que repite si ya la viste).</summary>
        private static DialogueLine LastLineOf(Conversation c)
        {
            for (int i = c.lineas.Length - 1; i >= 0; i--)
            {
                DialogueLine l = c.lineas[i];
                if (l == null) continue;
                string who = string.IsNullOrEmpty(l.quien) ? c.personaje : l.quien;
                if (who == c.personaje && (!string.IsNullOrEmpty(l.texto) || l.sonidos > 0)) return l;
            }
            return null;
        }

        /// <summary>Las líneas en globos, una tras otra (NODO habla en su globo de arriba).</summary>
        private IEnumerator Bubbles(Conversation c, DialogueLine[] lines, Transform where, bool useAt, Vector2 at, Action onDone)
        {
            foreach (DialogueLine l in lines)
            {
                if (l == null) continue;
                SpokenLine s = Resolve(l, c, where);
                if (s.isNodo)
                {
                    if (!string.IsNullOrEmpty(s.text)) GameplayEvents.RaiseMessage("NODO: " + s.text);
                    yield return new WaitForSeconds(Mathf.Min(3.5f, DialogueSettings.ReadingTime(s.text != null ? s.text.Length : 0)));
                    continue;
                }
                if (string.IsNullOrEmpty(s.text))
                {
                    yield return StartCoroutine(BabbleRoutine(s.voice, Mathf.Max(1, s.sounds)));
                    continue;
                }
                if (MobileInput.Enabled)
                {
                    DialogueEvents.SayOnHud(s);
                    yield return new WaitForSeconds(DialogueSettings.ReadingTime(s.text.Length));
                    continue;
                }
                Transform who = s.speakerId == "caballero" && PlayerController.Current != null ? PlayerController.Current.transform : where;
                // Cada punto tiene su globo: dos cabezas de la rabia pueden discutir al mismo tiempo.
                // (RuntimeHelpers.GetHashCode: un número por objeto sin usar GetInstanceID, que Unity 6.5+ ya no compila).
                string key = s.speakerId + (who != null ? "#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(who)
                    : useAt ? "@" + Mathf.RoundToInt(at.x) : "");
                SpeechBubble b = who != null
                    ? SpeechBubble.Say(key, who, Vector2.up * TopOf(who), s)
                    : SpeechBubble.Say(key, null, useAt ? at : CameraTop(), s);
                float wait = b != null ? b.Duration : 2f;
                if (lines.Length > 1) wait = Mathf.Max(0.8f, wait - 0.6f);   // la siguiente entra mientras se desvanece
                yield return new WaitForSeconds(wait);
            }
            onDone?.Invoke();
        }

        /// <summary>Unos sonidos de una voz, sin texto.</summary>
        public void Babble(VoiceProfile voice, int count)
        {
            if (voice != null && count > 0) StartCoroutine(BabbleRoutine(voice, count));
        }

        private static IEnumerator BabbleRoutine(VoiceProfile voice, int count)
        {
            float gap = voice != null ? Mathf.Clamp(voice.duracion / 1000f * 1.35f, 0.06f, 0.45f) : 0.15f;
            for (int i = 0; i < count; i++)
            {
                VoicePlayer.Blip(voice);
                yield return new WaitForSecondsRealtime(gap);
            }
        }

        // ================================================================== armar cada línea

        private SpokenLine Resolve(DialogueLine l, Conversation c, Transform where)
        {
            string id = string.IsNullOrEmpty(l.quien) ? c.personaje : l.quien;
            SpeakerProfile sp = DialogueLibrary.Speaker(id);
            string voiceId = !string.IsNullOrEmpty(l.voz) ? l.voz
                : voiceOverride.TryGetValue(id, out string ov) ? ov
                : sp != null ? sp.voz : null;
            var s = new SpokenLine
            {
                speakerId = id,
                name = sp != null && !string.IsNullOrEmpty(sp.nombre) ? sp.nombre : id.ToUpperInvariant(),
                subtitle = sp != null ? sp.apodo : null,
                voice = DialogueLibrary.Voice(voiceId),
                text = Fill(l.texto),
                emotion = string.IsNullOrEmpty(l.emocion) ? "neutral" : l.emocion,
                effect = TextFx.Parse(!string.IsNullOrEmpty(l.efecto) ? l.efecto : sp != null ? sp.efecto : null),
                speed = l.velocidad > 0f ? l.velocidad : sp != null && sp.velocidad > 0f ? sp.velocidad : 30f,
                sounds = l.sonidos,
                isNodo = id == "nodo"
            };
            if (sp != null && ColorUtility.TryParseHtmlString(sp.color, out Color col)) s.color = col;
            string look = !string.IsNullOrEmpty(l.retrato) ? l.retrato
                : portraitOverride.TryGetValue(id, out string po) ? po : id;
            s.portrait = Portrait(id, look, s.emotion, where, out bool fromBoss);
            s.portraitFromBoss = fromBoss;
            if (!fromBoss && !s.isNodo) s.portraitTalk = Resources.Load<Sprite>($"Retratos/{look}_{PortraitEmotion(s.emotion)}_habla");
            return s;
        }

        private string Fill(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return text.Replace("{medicamento}", string.IsNullOrEmpty(lastMedication) ? "Esa medicina" : lastMedication);
        }

        /// <summary>
        /// Las 6 caras que se dibujan de cada jefe (neutral, sonriente, enojado, sorprendido, herido, derrotado): las demás
        /// emociones del guion usan la más parecida. El texto y la animación sí usan la emoción exacta.
        /// </summary>
        public static string PortraitEmotion(string emotion)
        {
            switch (emotion)
            {
                case "feliz": case "burlon": case "orgulloso": return "sonriente";
                case "furioso": return "enojado";
                case "asustado": case "confundido": return "sorprendido";
                case "dolor": return "herido";
                case "triste": return "derrotado";
                case "inocente": case "": case null: return "neutral";
                default: return emotion;
            }
        }

        /// <summary>
        /// Retrato: un dibujo hecho a propósito (Art/Retratos/Resources/Retratos/&lt;retrato&gt;_&lt;emoción&gt;.png, o el
        /// _neutral, o &lt;retrato&gt;.png); si no hay, el dibujo del jefe en la pelea; NODO usa sus caras de siempre.
        /// </summary>
        private Sprite Portrait(string id, string look, string emotion, Transform where, out bool fromBoss)
        {
            fromBoss = false;
            string face = PortraitEmotion(emotion);
            Sprite s = Resources.Load<Sprite>($"Retratos/{look}_{face}");
            if (s == null && face != "neutral") s = Resources.Load<Sprite>($"Retratos/{look}_neutral");
            if (s == null) s = Resources.Load<Sprite>($"Retratos/{look}");
            if (s != null) return s;
            if (id == "nodo")
            {
                string nodoFace = face == "sonriente" ? "Nodo_Feliz"
                    : emotion == "alerta" || face == "enojado" || face == "sorprendido" || face == "herido" ? "Nodo_Alerta" : "Nodo_Normal";
                return Resources.Load<Sprite>("Nodo/" + nodoFace);
            }
            if (speaker != null && id == speaker.id)
            {
                Sprite live = BossSprite(anchor);
                fromBoss = true;
                return live != null ? live : bossSprite;
            }
            if (where != null && id != "caballero")
            {
                Sprite there = BossSprite(where);
                if (there != null) { fromBoss = true; return there; }
            }
            return null;
        }

        /// <summary>El dibujo actual del jefe (su "Dibujo" o el sprite más grande que tenga).</summary>
        private static Sprite BossSprite(Transform root)
        {
            if (root == null) return null;
            if (root.TryGetComponent(out Enemies.IBossPortrait face) && face.Portrait != null) return face.Portrait;
            SpriteRenderer best = null;
            float bestArea = 0f;
            foreach (SpriteRenderer r in root.GetComponentsInChildren<SpriteRenderer>())
            {
                if (r == null || r.sprite == null || !r.enabled) continue;
                if (r.gameObject.name == "Dibujo") return r.sprite;
                float area = r.bounds.size.x * r.bounds.size.y;
                if (area > bestArea) { bestArea = area; best = r; }
            }
            // Jefes que se esconden (Toxoplasma en su quiste, la Lombriz bajo tierra...): su "Dibujo" está apagado y lo más
            // grande que se ve es un quiste o el escenario. Se usa su dibujo aunque esté oculto, para que el diálogo tenga su cara.
            foreach (SpriteRenderer r in root.GetComponentsInChildren<SpriteRenderer>(true))
                if (r != null && r.sprite != null && r.gameObject.name == "Dibujo") return r.sprite;
            return best != null ? best.sprite : null;
        }

        /// <summary>Qué tan arriba de él va el globo: lo que diga su DialogueAnchor, o lo más alto de su dibujo + un poco.</summary>
        private static float TopOf(Transform t)
        {
            if (t == null) return 3f;
            DialogueAnchor a = t.GetComponent<DialogueAnchor>();
            if (a != null) return a.height;
            float max = float.MinValue;
            foreach (SpriteRenderer r in t.GetComponentsInChildren<SpriteRenderer>())
                if (r != null && r.enabled && r.sprite != null) max = Mathf.Max(max, r.bounds.max.y);
            return max > float.MinValue ? Mathf.Clamp(max - t.position.y + 0.95f, 1.6f, 8f) : 3f;
        }

        private static Vector2 CameraTop()
        {
            Camera cam = Camera.main;
            return cam != null ? (Vector2)cam.transform.position + Vector2.up * (cam.orthographicSize - 2.2f) : Vector2.zero;
        }

        // ================================================================== lo ya visto

        private static bool HasSeen(string id) => GameSession.Save != null && GameSession.Save.HasSeenDialogue(id);

        private static void MarkSeen(string id)
        {
            SaveData save = GameSession.Save;
            if (save != null && save.MarkDialogueSeen(id)) SaveSystem.Write(save);
        }
    }
}
