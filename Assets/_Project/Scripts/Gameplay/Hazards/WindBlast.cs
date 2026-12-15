using System;
using System.Collections.Generic;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.CameraSystem;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Hazards
{
    /// <summary>
    /// RÁFAGA de aire que avienta al jugador: el ESTORNUDO de la nariz o la TOS de la tráquea.
    /// - Modo estornudo (useMeter): una barra de "comezón" se llena sola y más rápido con cada polen vivo cerca
    ///   (el polen irrita la nariz). Al llenarse: aviso ("¡A... a...!") y luego ¡ACHÚ!
    /// - Modo tos: pasa cada cierto tiempo.
    /// Durante la ráfaga el jugador sale volando en 'direction', salvo que esté resguardado (WindAnchor: pelos nasales,
    /// anillos de cartílago) o agachado detrás de algo. Solo afecta dentro de [minX, maxX].
    /// </summary>
    public class WindBlast : MonoBehaviour
    {
        [SerializeField] private float minX;
        [SerializeField] private float maxX = 100f;
        [SerializeField] private bool useMeter = true;
        [SerializeField] private float baseRate = 0.035f;       // por segundo
        [SerializeField] private float perPollen = 0.05f;       // por segundo y por polen vivo
        [SerializeField] private EnemyData pollen;
        [SerializeField] private float interval = 7f;           // modo tos
        [SerializeField] private float warning = 1.6f;
        [SerializeField] private float duration = 1.1f;
        [SerializeField] private float windSpeed = 10f;
        [SerializeField] private int direction = -1;
        [SerializeField, TextArea] private string warnMessage = "¡A... a... aaa...!";
        [SerializeField, TextArea] private string blastMessage = "¡¡ACHÚ!! Agárrate de los pelos de la nariz.";
        [SerializeField] private Color meterColor = new Color(1f, 0.85f, 0.3f, 1f);

        private enum State { Charging, Warning, Blowing }
        private State state = State.Charging;
        private float meter, timer;
        private Transform hud, hudFill;
        private Transform[] streaks;
        private bool explained, explainedUse;
        private bool manualSneeze;

        public event Action GustStarted;

        public void Configure(float from, float to, bool sneeze, EnemyData pollenData, float period, int dir, string warnText, string blastText)
        {
            minX = from;
            maxX = to;
            useMeter = sneeze;
            pollen = pollenData;
            interval = period;
            direction = dir;
            warnMessage = warnText;
            blastMessage = blastText;
        }

        public void ConfigureEncounterSneeze(float from, float to)
        {
            Configure(from, to, false, null, interval, -1,
                "NODO: ¡Va a estornudar! Agáchate detrás del cornete.",
                "¡ACHÚ! El rinovirus cayó. ¡Antiviral!");
            manualSneeze = true;
        }

        public void TriggerSneeze()
        {
            if (manualSneeze && state == State.Charging) StartWarning();
        }

        /// <summary>El jefe ajusta los tiempos y textos de SU estornudo (aviso y duración del viento).</summary>
        public void SetEncounterTiming(float warningSeconds, float blowSeconds, string warnText, string blastText)
        {
            warning = Mathf.Max(0.2f, warningSeconds);
            duration = Mathf.Max(0.2f, blowSeconds);
            warnMessage = warnText;
            blastMessage = blastText;
        }

        /// <summary>¿Está avisando o soplando? (el jefe no empieza otro estornudo mientras tanto).</summary>
        public bool IsBusy => state != State.Charging;

        /// <summary>Dirección del viento (-1 = hacia la izquierda).</summary>
        public int Direction => direction;

        /// <summary>Corta el estornudo (el jefe murió o se reinició el encuentro).</summary>
        public void CancelSneeze()
        {
            if (state == State.Blowing) Blowing = Mathf.Max(0, Blowing - 1);
            state = State.Charging;
            meter = 0f;
            timer = interval;
        }

        private bool Sneeze => useMeter || manualSneeze;

        private void Start() => timer = interval;

        /// <summary>¿Hay una ráfaga soplando ahora? (para que los pelos se doblen).</summary>
        public static int Blowing { get; private set; }

        private void OnDisable()
        {
            if (state == State.Blowing) Blowing = Mathf.Max(0, Blowing - 1);
            state = State.Charging;
            meter = 0f;
            timer = interval;
            if (hud != null) hud.gameObject.SetActive(false);
            if (streaks != null)
                foreach (Transform streak in streaks)
                    if (streak != null) streak.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (hud != null) Destroy(hud.gameObject);
            if (streaks != null)
                foreach (Transform streak in streaks)
                    if (streak != null) Destroy(streak.gameObject);
        }

        private bool PlayerInside(PlayerController p) => p != null && p.Health.IsAlive && p.Position.x >= minX && p.Position.x <= maxX;

        private void Update()
        {
            float dt = Time.deltaTime;
            PlayerController player = PlayerController.Current;
            bool inside = PlayerInside(player);
            EnsureVisuals();
            hud.gameObject.SetActive(inside && useMeter);

            switch (state)
            {
                case State.Charging:
                    if (manualSneeze || !inside) break;
                    if (useMeter)
                    {
                        int count = 0;
                        if (pollen != null)
                            foreach (EnemyHealth e in EnemyHealth.Active)
                                if (e != null && e.IsAlive && e.Data == pollen && Mathf.Abs(e.transform.position.x - player.Position.x) < 16f) count++;
                        meter += (baseRate + perPollen * count) * dt;
                        if (meter >= 1f) StartWarning();
                    }
                    else
                    {
                        timer -= dt;
                        if (timer <= 0f) StartWarning();
                    }
                    break;

                case State.Warning:
                    timer -= dt;
                    if (timer <= 0f)
                    {
                        state = State.Blowing;
                        Blowing++;
                        timer = duration;
                        if (!string.IsNullOrEmpty(blastMessage) && (manualSneeze || !explained))
                        {
                            explained = true;
                            GameplayEvents.RaiseMessage(blastMessage);
                        }
                        Sfx.Effect(Sneeze ? "Estornudo" : "Tos_Rafaga", 1f);
                        Shake(0.3f, duration);
                        // En el encuentro el viento suelta al jefe y deja los escalones para aprovechar la apertura.
                        if (!manualSneeze) BlowEverything(player);
                        GustStarted?.Invoke();
                    }
                    break;

                case State.Blowing:
                    timer -= dt;
                    if (timer <= 0f)
                    {
                        Blowing = Mathf.Max(0, Blowing - 1);
                        state = State.Charging;
                        meter = 0f;
                        timer = interval;
                    }
                    break;
            }

            if (hudFill != null)
            {
                float k = state == State.Charging ? meter : 1f;
                hudFill.localScale = new Vector3(Mathf.Max(0.001f, k) * 3.8f, 0.22f, 1f);
                hudFill.localPosition = new Vector3(-1.9f + k * 1.9f, 0f, 0f);
                hud.localPosition = new Vector3(0f, HudY() + (state == State.Warning ? Mathf.Sin(Time.time * 40f) * 0.05f : 0f), 10f);
            }
            UpdateStreaks(dt);
        }

        /// <summary>
        /// El ¡ACHÚ! (y la tos) también sirve: avienta y lastima a los gérmenes cercanos (al polen casi lo saca de la
        /// nariz: para eso estornudamos) y revienta las bolas de moco. Los jefes no se mueven.
        /// </summary>
        private void BlowEverything(PlayerController player)
        {
            if (player == null) return;
            float cx = player.Position.x;
            float from = Mathf.Max(minX, cx - 16f), to = Mathf.Min(maxX, cx + 16f);
            int hit = 0;
            var targets = new List<EnemyHealth>();
            foreach (EnemyHealth e in EnemyHealth.Active)
                if (e != null && e.IsAlive && e.Data != null && !e.Data.name.StartsWith("Jefe")
                    && e.transform.position.x >= from && e.transform.position.x <= to) targets.Add(e);
            foreach (EnemyHealth e in targets)
            {
                Vector2 at = e.transform.position;
                float amount = pollen != null && e.Data == pollen ? 40f : 10f;
                var info = HealingKnight.Core.Damage.DamageInfo.Create(amount, HealingKnight.Core.Damage.DamageKind.Environment,
                    HealingKnight.Core.Damage.Team.Player, at - new Vector2(direction * 2f, 0f));
                info.knockback = 11f;
                e.ApplyDamage(info);
                Effects.ParticleFX.Play(Effects.ParticleFX.Kind.Burst, at, new Color(0.85f, 0.95f, 1f), 6);
                hit++;
            }
            hit += MucusCannon.BlowAway(from, to);
            if (hit > 0 && !explainedUse)
            {
                explainedUse = true;
                GameplayEvents.RaiseMessage(useMeter
                    ? "¡El ACHÚ también avienta a los gérmenes (el polen casi sale volando) y revienta el moco! Úsalo a tu favor."
                    : "¡La tos también avienta a los gérmenes y revienta el moco! Para eso tosemos.");
            }
        }

        private void StartWarning()
        {
            state = State.Warning;
            timer = warning;
            if (!string.IsNullOrEmpty(warnMessage)) GameplayEvents.RaiseMessage(warnMessage);
            Sfx.Effect(Sneeze ? "Estornudo_Aviso" : "Tos_Aviso", 0.8f);
            Shake(0.06f, warning);
        }

        private void FixedUpdate()
        {
            if (state != State.Blowing) return;
            PlayerController player = PlayerController.Current;
            if (!PlayerInside(player) || player.Motor == null) return;
            if (WindAnchor.IsSheltered(player.Position) && (!manualSneeze || player.IsCrouching)) return;
            float k = Mathf.Clamp01(timer / duration);
            float force = windSpeed * (0.4f + 0.6f * k);
            player.Motor.Body.position += new Vector2(direction * force * Time.fixedDeltaTime, 0f);
        }

        // ---------- dibujo ----------

        private float HudY()
        {
            Camera cam = Camera.main;
            return cam != null ? cam.orthographicSize - 1.1f : 4f;
        }

        private void EnsureVisuals()
        {
            if (hud != null) return;
            Camera cam = Camera.main;
            Transform parent = cam != null ? cam.transform : transform;
            hud = new GameObject("BarraComezon").transform;
            hud.SetParent(parent, false);
            Sprite sq = CodeSprites.Square, c = CodeSprites.Circle;
            CodeSprites.Add(hud, sq, new Color(0.15f, 0.04f, 0.1f, 0.85f), 300, Vector2.zero, new Vector2(4.1f, 0.42f));
            hudFill = CodeSprites.Add(hud, sq, meterColor, 301, Vector2.zero, new Vector2(0.01f, 0.22f)).transform;
            CodeSprites.Add(hud, c, new Color(0.15f, 0.04f, 0.1f, 1f), 302, new Vector2(-2.35f, 0f), new Vector2(0.7f, 0.7f));
            CodeSprites.Add(hud, c, new Color(1f, 0.6f, 0.7f, 1f), 303, new Vector2(-2.35f, 0f), new Vector2(0.56f, 0.5f));   // nariz
            CodeSprites.Add(hud, c, new Color(0.4f, 0.12f, 0.2f, 1f), 304, new Vector2(-2.45f, -0.08f), new Vector2(0.12f, 0.1f));
            CodeSprites.Add(hud, c, new Color(0.4f, 0.12f, 0.2f, 1f), 304, new Vector2(-2.25f, -0.08f), new Vector2(0.12f, 0.1f));
            hud.gameObject.SetActive(false);

            streaks = new Transform[14];
            for (int i = 0; i < streaks.Length; i++)
            {
                streaks[i] = CodeSprites.Add(parent, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.5f), 299, Vector2.zero, new Vector2(2.4f, 0.08f), "Rafaga").transform;
                streaks[i].gameObject.SetActive(false);
            }
        }

        private void UpdateStreaks(float dt)
        {
            if (streaks == null) return;
            Camera cam = Camera.main;
            float h = cam != null ? cam.orthographicSize : 5f, w = cam != null ? h * cam.aspect : 9f;
            bool on = state == State.Blowing && PlayerInside(PlayerController.Current);
            for (int i = 0; i < streaks.Length; i++)
            {
                Transform s = streaks[i];
                if (s.gameObject.activeSelf != on) s.gameObject.SetActive(on);
                if (!on) continue;
                float y = -h + (i + 0.5f) * 2f * h / streaks.Length;
                float x = Mathf.Repeat(Time.time * 40f * -direction + i * 7.3f, 2f * w + 6f) - w - 3f;
                s.localPosition = new Vector3(-x * direction * -1f, y + Mathf.Sin(i * 3.1f) * 0.3f, 10f);
            }
        }

        private static void Shake(float strength, float time)
        {
            Camera cam = Camera.main;
            if (cam != null && cam.TryGetComponent(out GameCamera gameCamera)) gameCamera.Shake(strength, time);
        }
    }
}
