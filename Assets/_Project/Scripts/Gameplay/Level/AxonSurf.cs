using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>Una cosa en el camino del surf (la coloca SceneSetup).</summary>
    [System.Serializable]
    public struct SurfObstacle
    {
        public enum Kind { Lesion, Germ, Discharge }
        public Kind kind;
        public float x;
        [Tooltip("Lesión: alto sobre la tabla. Germen: a qué altura flota sobre la tabla.")]
        public float height;
        [Tooltip("Descarga: segundos de un ciclo (prendida + apagada) y cuánto dura prendida.")]
        public float period, onTime, phase;
    }

    /// <summary>
    /// SURF DEL IMPULSO NERVIOSO (Médula). Súbete al impulso (un rayo que corre por el axón) y te lleva a toda
    /// velocidad sobre un hueco largo. Vas "pegado" a la tabla: saltas y caes en ella.
    ///  - → ACELERA, ← FRENA (sirve para cruzar las DESCARGAS cuando están apagadas).
    ///  - LESIONES (placas sin mielina, como en la esclerosis múltiple): sáltalas.
    ///  - GÉRMENES flotando: no saltes debajo de ellos... o dispárales.
    ///  - NEUROTRANSMISORES: recógelos (puntos; cada 5 te curan un poco). Seguidos hacen COMBO (x2, x3, x4...).
    ///  - Caer en la tabla después de un salto da un ACELERÓN (aterrizaje perfecto).
    ///  - Al final, la SINAPSIS te lanza a tierra firme.
    /// Si te caes, regresas al inicio del surf. Biología: el impulso corre por el axón; la mielina lo hace rapidísimo
    /// (hasta 120 m/s) y salta de nodo en nodo (nodos de Ranvier).
    /// </summary>
    [DefaultExecutionOrder(200)]   // después del jugador: así le "pegamos" la X a la tabla antes de la física
    public class AxonSurf : MonoBehaviour
    {
        [SerializeField] private float startX, endX, boardY, floorY;
        [SerializeField] private float cruise = 10f;
        [SerializeField] private float boardWidth = 3.2f;
        [SerializeField] private float damage = 10f;
        [SerializeField] private List<SurfObstacle> obstacles = new List<SurfObstacle>();
        [SerializeField] private List<Vector2> pickups = new List<Vector2>();   // (x, altura sobre la tabla)
        [SerializeField] private Sprite boardArt;
        [SerializeField] private Sprite[] boardFrames;
        [SerializeField] private Sprite germArt;
        [SerializeField, TextArea] private string introMessage;

        private enum State { Waiting, Starting, Riding, Done }
        private State state;
        private float boardX, speed, timer, frameTime, emit, detachedTime;
        private float offset, launchFromX, launchTime;
        private Vector3 boardSpriteScale;
        private const float LaunchDuration = 0.55f;
        private bool attached, said;
        private int collected, total, combo, bestCombo;
        private float comboTimer, airTime, boost;
        private bool wasGrounded = true;
        private Transform board;
        private SpriteRenderer boardSprite, halo;
        private LightningBolt arcTop, arcLow, legBack, legFront;
        private readonly List<SpriteRenderer> nodes = new List<SpriteRenderer>();
        private readonly List<float> nodeX = new List<float>();
        private readonly List<ObstacleView> views = new List<ObstacleView>();
        private readonly List<PickupView> orbs = new List<PickupView>();

        private class ObstacleView
        {
            public SurfObstacle data;
            public Transform root;
            public LightningBolt bolt;
            public SpriteRenderer warn;
            public bool hit, popped;
            public bool On;
        }

        private class PickupView
        {
            public Vector2 pos;
            public Transform root;
            public bool taken;
        }

        private float BoardTop => boardY;
        private float MinSpeed => cruise * 0.55f;
        private float MaxSpeed => cruise * 1.55f;
        private float StartBoardX => startX + boardWidth * 0.5f;
        private float EndBoardX => endX - boardWidth * 0.5f;

        public void Configure(float fromX, float toX, float topY, float floor, float cruiseSpeed, string message)
        {
            startX = fromX; endX = toX; boardY = topY; floorY = floor; cruise = cruiseSpeed; introMessage = message;
        }

        public void SetArt(Sprite board, Sprite[] frames, Sprite germ)
        {
            boardArt = board; boardFrames = frames; germArt = germ;
        }

        public void AddLesion(float x, float height = 1f) =>
            obstacles.Add(new SurfObstacle { kind = SurfObstacle.Kind.Lesion, x = x, height = height });

        public void AddGerm(float x, float height = 2.6f) =>
            obstacles.Add(new SurfObstacle { kind = SurfObstacle.Kind.Germ, x = x, height = height });

        public void AddDischarge(float x, float period = 2f, float onTime = 0.8f, float phase = 0f) =>
            obstacles.Add(new SurfObstacle { kind = SurfObstacle.Kind.Discharge, x = x, period = period, onTime = onTime, phase = phase });

        /// <summary>Neurotransmisores en arco entre dos X (sirven para premiar un salto).</summary>
        public void AddArc(float fromX, float toX, int count, float height)
        {
            for (int i = 0; i < count; i++)
            {
                float k = count == 1 ? 0.5f : i / (count - 1f);
                pickups.Add(new Vector2(Mathf.Lerp(fromX, toX, k), 0.9f + Mathf.Sin(k * Mathf.PI) * height));
            }
        }

        /// <summary>Neurotransmisores en línea (a la altura del pecho).</summary>
        public void AddLine(float fromX, float toX, int count)
        {
            for (int i = 0; i < count; i++) pickups.Add(new Vector2(Mathf.Lerp(fromX, toX, count == 1 ? 0.5f : i / (count - 1f)), 0.9f));
        }

        // ---------- Armado ----------

        private void Start()
        {
            BuildAxon();
            BuildBoard();
            foreach (SurfObstacle o in obstacles) views.Add(BuildObstacle(o));
            foreach (Vector2 p in pickups) orbs.Add(BuildPickup(p));
            total = orbs.Count;
            ResetRun();
        }

        private void BuildAxon()
        {
            float w = endX - startX, mid = (startX + endX) * 0.5f;
            Transform axon = new GameObject("Axon").transform;
            axon.SetParent(transform, false);
            axon.position = new Vector3(mid, BoardTop - 0.65f, 0f);
            CodeSprites.Add(axon, CodeSprites.Square, new Color(0.12f, 0.2f, 0.5f, 0.95f), -12, Vector2.zero, new Vector2(w + 1f, 0.42f), "Tubo");
            CodeSprites.Add(axon, CodeSprites.Square, new Color(0.45f, 0.8f, 1f, 0.8f), -11, new Vector2(0f, 0.08f), new Vector2(w + 1f, 0.08f), "Brillo");
            // Vainas de MIELINA (capsulas lilas) con NODOS DE RANVIER entre ellas, que se encienden al pasar el impulso.
            for (float x = startX + 1.2f; x < endX - 0.6f; x += 3.4f)
            {
                CodeSprites.Add(axon, CodeSprites.Circle, new Color(0.08f, 0.05f, 0.2f, 1f), -10, new Vector2(x - mid, 0f), new Vector2(3.05f, 0.95f), "MielinaBorde");
                CodeSprites.Add(axon, CodeSprites.Circle, new Color(0.62f, 0.5f, 0.95f, 1f), -9, new Vector2(x - mid, 0f), new Vector2(2.9f, 0.8f), "Mielina");
                CodeSprites.Add(axon, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.35f), -8, new Vector2(x - mid - 0.6f, 0.18f), new Vector2(1.1f, 0.18f), "Brillo");
                float nx = x + 1.7f;
                nodes.Add(CodeSprites.Add(axon, CodeSprites.Glow, new Color(0.6f, 0.95f, 1f, 0.25f), -7, new Vector2(nx - mid, 0f), new Vector2(0.9f, 0.9f), "NodoRanvier"));
                nodeX.Add(nx);
            }
        }

        private void BuildBoard()
        {
            board = new GameObject("Impulso").transform;
            board.SetParent(transform, false);
            board.gameObject.layer = PhysicsLayers.Ground;
            var box = board.gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(boardWidth * 0.9f, 0.3f);
            box.offset = new Vector2(0f, -0.15f);
            box.usedByEffector = true;
            var effector = board.gameObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;

            halo = CodeSprites.Add(board, CodeSprites.Glow, new Color(0.5f, 0.9f, 1f, 0.45f), -6, new Vector2(0f, -0.3f), new Vector2(boardWidth * 1.7f, 1.8f), "Halo");
            Sprite first = boardFrames != null && boardFrames.Length > 0 ? boardFrames[0] : boardArt;
            if (first != null)
            {
                boardSprite = CodeSprites.Art(board, first, boardWidth * 1.15f, -4, Vector2.zero);
                // Cuadros animados: su pivote ya está en la orilla de arriba. El dibujo suelto viene centrado.
                bool animated = boardFrames != null && boardFrames.Length > 1;
                boardSprite.transform.localPosition = new Vector3(0f, animated ? 0.06f : 0.05f - boardSprite.bounds.size.y * 0.5f, 0f);
            }
            else
            {
                CodeSprites.Add(board, CodeSprites.Circle, new Color(0.1f, 0.2f, 0.55f, 1f), -6, new Vector2(0f, -0.3f), new Vector2(boardWidth + 0.15f, 0.72f));
                boardSprite = CodeSprites.Add(board, CodeSprites.Circle, new Color(0.45f, 0.88f, 1f, 1f), -5, new Vector2(0f, -0.3f), new Vector2(boardWidth, 0.58f));
            }
            boardSpriteScale = boardSprite.transform.localScale;
            // El rayo de verdad: dos arcos que tiemblan a lo largo de la tabla y dos "patas" que tocan el axón.
            arcTop = LightningBolt.Create(transform, new Color(0.5f, 0.9f, 1f, 0.55f), -3, 8, 1, 0.22f, 0.45f, 0.07f);
            arcLow = LightningBolt.Create(transform, new Color(1f, 0.95f, 0.55f, 0.5f), -3, 7, 1, 0.18f, 0.35f, 0.05f);
            legBack = LightningBolt.Create(transform, new Color(0.5f, 0.9f, 1f, 0.45f), -3, 4, 0, 0.25f, 0.35f, 0.05f);
            legFront = LightningBolt.Create(transform, new Color(0.5f, 0.9f, 1f, 0.45f), -3, 4, 0, 0.25f, 0.35f, 0.05f);
        }

        private ObstacleView BuildObstacle(SurfObstacle o)
        {
            var v = new ObstacleView { data = o };
            v.root = new GameObject(o.kind.ToString()).transform;
            v.root.SetParent(transform, false);
            switch (o.kind)
            {
                case SurfObstacle.Kind.Lesion:
                {
                    // Placa sin mielina (lesión, como en la esclerosis múltiple): bulto gris-violeta con grietas rojas.
                    float h = Mathf.Max(0.6f, o.height);
                    v.root.position = new Vector3(o.x, BoardTop - 0.3f, 0f);
                    CodeSprites.Add(v.root, CodeSprites.Glow, new Color(1f, 0.3f, 0.35f, 0.35f), 4, new Vector2(0f, h * 0.55f), new Vector2(2.2f, h * 1.9f), "Inflamacion");
                    CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.12f, 0.06f, 0.16f, 1f), 5, new Vector2(0f, h * 0.45f), new Vector2(1.15f, h * 1.15f + 0.3f), "Borde");
                    CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.45f, 0.38f, 0.55f, 1f), 6, new Vector2(0f, h * 0.45f), new Vector2(1f, h * 1.05f + 0.2f), "Placa");
                    CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.62f, 0.55f, 0.7f, 1f), 7, new Vector2(-0.15f, h * 0.65f), new Vector2(0.45f, h * 0.45f), "Bulto");
                    for (int i = 0; i < 3; i++)
                    {
                        SpriteRenderer crack = CodeSprites.Add(v.root, CodeSprites.Square, new Color(1f, 0.3f, 0.3f, 0.9f), 8,
                            new Vector2(-0.25f + i * 0.25f, h * (0.3f + i * 0.2f)), new Vector2(0.32f, 0.06f), "Grieta");
                        crack.transform.localRotation = Quaternion.Euler(0f, 0f, 35f - i * 30f);
                    }
                    break;
                }
                case SurfObstacle.Kind.Germ:
                {
                    v.root.position = new Vector3(o.x, BoardTop + o.height, 0f);
                    CodeSprites.Add(v.root, CodeSprites.Glow, new Color(1f, 0.35f, 0.4f, 0.4f), 5, Vector2.zero, Vector2.one * 1.8f, "Aura");
                    if (germArt != null) CodeSprites.Art(v.root, germArt, 1.2f, 6, Vector2.zero);
                    else
                    {
                        CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.25f, 0.05f, 0.1f), 6, Vector2.zero, Vector2.one * 1f, "Borde");
                        CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.95f, 0.35f, 0.4f), 7, Vector2.zero, Vector2.one * 0.86f, "Germen");
                    }
                    break;
                }
                case SurfObstacle.Kind.Discharge:
                {
                    // Descarga: una columna de rayo que se prende y se apaga (con aviso). Pasa cuando esté apagada.
                    v.root.position = new Vector3(o.x, BoardTop, 0f);
                    v.warn = CodeSprites.Add(v.root, CodeSprites.Glow, new Color(1f, 0.95f, 0.4f, 0f), 4, new Vector2(0f, 2.2f), new Vector2(1.6f, 6f), "Aviso");
                    CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.9f, 0.85f, 0.3f, 0.9f), 5, new Vector2(0f, 5.2f), new Vector2(0.9f, 0.5f), "Emisor");
                    CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.9f, 0.85f, 0.3f, 0.9f), 5, new Vector2(0f, -0.55f), new Vector2(0.9f, 0.4f), "Receptor");
                    v.bolt = LightningBolt.Create(transform, new Color(1f, 0.92f, 0.45f, 0.6f), 9, 8, 2, 0.45f, 0.75f, 0.11f);
                    v.bolt.SetEnds(new Vector2(o.x, BoardTop + 5.1f), new Vector2(o.x, BoardTop - 0.5f));
                    v.bolt.Show(false);
                    break;
                }
            }
            return v;
        }

        private PickupView BuildPickup(Vector2 p)
        {
            var v = new PickupView { pos = new Vector2(p.x, BoardTop + p.y) };
            v.root = new GameObject("Neurotransmisor").transform;
            v.root.SetParent(transform, false);
            v.root.position = v.pos;
            CodeSprites.Add(v.root, CodeSprites.Glow, new Color(1f, 0.85f, 0.35f, 0.55f), 10, Vector2.zero, Vector2.one * 1.1f, "Brillo");
            CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.45f, 0.25f, 0.05f), 11, Vector2.zero, Vector2.one * 0.42f, "Borde");
            CodeSprites.Add(v.root, CodeSprites.Circle, new Color(1f, 0.85f, 0.35f), 12, Vector2.zero, Vector2.one * 0.34f, "Vesicula");
            CodeSprites.Add(v.root, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.8f), 13, new Vector2(-0.06f, 0.07f), Vector2.one * 0.1f, "Brillito");
            return v;
        }

        // ---------- Juego ----------

        private void ResetRun()
        {
            state = State.Waiting;
            attached = false;
            boardX = StartBoardX;
            speed = 0f;
            collected = 0;
            combo = bestCombo = 0;
            comboTimer = airTime = boost = 0f;
            wasGrounded = true;
            foreach (ObstacleView v in views)
            {
                v.hit = false;
                if (v.data.kind == SurfObstacle.Kind.Germ && v.popped) { v.popped = false; v.root.gameObject.SetActive(true); }
            }
            foreach (PickupView o in orbs) { o.taken = false; o.root.gameObject.SetActive(true); }
            PlaceBoard(0f);
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            PlayerController player = PlayerController.Current;
            bool alive = player != null && player.Health.IsAlive && player.Motor != null;

            switch (state)
            {
                case State.Waiting:
                    if (alive && OnBoard(player))
                    {
                        state = State.Starting;
                        timer = 0.45f;
                        Attach(player);
                        if (!said && !string.IsNullOrEmpty(introMessage)) { said = true; GameplayEvents.RaiseMessage(introMessage); }
                        SpeedBanner.Show("¡SURF!", new Color(0.5f, 0.9f, 1f), 1.1f);
                        Sfx.Effect("Neurona_Carga", 0.8f);
                    }
                    break;
                case State.Starting:
                    timer -= dt;
                    if (timer <= 0f) { state = State.Riding; speed = cruise * 0.7f; Sfx.Effect("Jugador_Dash", 0.8f); }
                    break;
                case State.Riding:
                {
                    float input = alive && player.Input != null ? player.Input.Move.x : 0f;
                    float target = input > 0.3f ? MaxSpeed : input < -0.3f ? MinSpeed : cruise;
                    if (boost > 0f) { boost -= dt; target = MaxSpeed * 1.2f; }   // acelerón del aterrizaje perfecto
                    speed = Mathf.MoveTowards(speed, target, (boost > 0f ? 30f : 14f) * dt);
                    if (comboTimer > 0f) { comboTimer -= dt; if (comboTimer <= 0f) combo = 0; }
                    boardX += speed * dt;
                    if (boardX >= EndBoardX) { boardX = EndBoardX; Finish(player); }
                    break;
                }
                case State.Done:
                    timer -= dt;
                    if (timer <= 0f && (player == null || player.Position.x < startX - 1f || player.Position.x > endX + 1f)) ResetRun();
                    break;
            }

            PlaceBoard(dt);

            if (launchTime > 0f && alive)
            {
                launchTime -= dt;
                float k = 1f - Mathf.Clamp01(launchTime / LaunchDuration);
                Rigidbody2D body = player.Motor.Body;
                body.position = new Vector2(Mathf.Lerp(launchFromX, endX + 2.5f, k), body.position.y);
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            }

            if (attached)
            {
                if (!alive) { Detach(); }
                else
                {
                    // Pegado a la tabla: la X va con el impulso (saltas derecho hacia arriba y caes en ella).
                    Rigidbody2D body = player.Motor.Body;
                    body.position = new Vector2(boardX + offset, body.position.y);
                    Vector2 v = body.linearVelocity;
                    body.linearVelocity = new Vector2(0f, v.y);
                    player.Motor.SetFacing(1);
                    if (state == State.Riding)
                    {
                        CheckLanding(player, dt);
                        CheckHazards(player);
                    }
                }
            }

            // Si te caíste del surf (o se cortó el viaje), de regreso al inicio.
            if (state == State.Riding || state == State.Starting)
            {
                if (!attached) detachedTime += dt; else detachedTime = 0f;
                if (detachedTime > 0.6f) ResetRun();
            }
            if (alive && !attached && launchTime <= 0f && player.Position.x > startX && player.Position.x < endX && player.Position.y < BoardTop - 2.4f)
            {
                DamageInfo info = DamageInfo.Create(damage, DamageKind.Environment, Team.Neutral, player.Position);
                info.blockable = false;
                player.Health.ApplyDamage(info);
                bool finished = state == State.Done;
                if (player.Health.IsAlive) player.Motor.Teleport(new Vector2(finished ? endX + 1.5f : startX - 1.2f, floorY + 0.5f));
                if (!finished)
                {
                    GameplayEvents.RaiseMessage("¡Te caíste del impulso! Súbete otra vez.");
                    ResetRun();
                }
            }
        }

        private bool OnBoard(PlayerController p)
        {
            Vector2 feet = p.Position;
            return p.Motor.IsGrounded && Mathf.Abs(feet.x - boardX) <= boardWidth * 0.5f + 0.1f && Mathf.Abs(feet.y - BoardTop) < 0.3f;
        }

        private void Attach(PlayerController p)
        {
            attached = true;
            offset = Mathf.Clamp(p.Position.x - boardX, -boardWidth * 0.5f + 0.5f, boardWidth * 0.5f - 0.5f);
        }

        private void Detach() => attached = false;

        private void Finish(PlayerController player)
        {
            state = State.Done;
            timer = 2f;
            ParticleFX.Electric(new Vector2(boardX, BoardTop), 40);
            ParticleFX.Play(ParticleFX.Kind.Burst, new Vector2(boardX + 1f, BoardTop + 0.5f), new Color(1f, 0.9f, 0.4f), 24);
            ScreenFeedback.Blast(0.4f);
            Sfx.Effect("Secuencia_Correcta", 0.8f);
            if (attached && player != null)
            {
                // ¡La sinapsis te avienta! Un salto guiado hasta tierra firme (la X la llevamos nosotros un momento).
                Detach();
                launchFromX = player.Position.x;
                launchTime = LaunchDuration;
                player.Motor.SetVelocity(new Vector2(0f, 9f));
            }
            string msg = total > 0 ? $"¡SINAPSIS! El impulso pasó a la siguiente neurona. Neurotransmisores: {collected}/{total} (mejor combo: {bestCombo})." : "¡SINAPSIS! El impulso pasó a la siguiente neurona.";
            if (total > 0 && collected == total)
            {
                msg += " ¡TODOS!";
                AddScore(500, player != null ? player.Position : (Vector2)board.position);
            }
            GameplayEvents.RaiseMessage(msg);
            SpeedBanner.Show("¡SINAPSIS!", new Color(1f, 0.9f, 0.4f), 1.2f);
        }

        private void PlaceBoard(float dt)
        {
            if (board == null) return;
            bool visible = state != State.Done;
            float bob = state == State.Riding ? Mathf.Sin(Time.time * 18f) * 0.03f : 0f;
            board.position = new Vector3(boardX, BoardTop + bob, 0f);
            board.gameObject.SetActive(visible);

            float speed01 = state == State.Riding ? Mathf.InverseLerp(MinSpeed, MaxSpeed, speed) : 0.2f;
            if (halo != null) halo.transform.localScale = new Vector3(boardWidth * (1.5f + speed01 * 0.8f), 1.6f + Mathf.Sin(Time.time * 25f) * 0.2f, 1f);

            // Cuadros del dibujo (si hay Impulso01..), y si no, el dibujo tiembla un poquito.
            if (boardSprite != null && boardFrames != null && boardFrames.Length > 1)
            {
                frameTime += dt * (10f + speed01 * 10f);
                boardSprite.sprite = boardFrames[(int)frameTime % boardFrames.Length];
            }
            else if (boardSprite != null)
                boardSprite.transform.localScale = new Vector3(boardSpriteScale.x, boardSpriteScale.y * (1f + Mathf.Sin(Time.time * 30f) * 0.05f), 1f);

            float half = boardWidth * 0.5f;
            Vector2 c = new Vector2(boardX, BoardTop - 0.25f);
            if (arcTop != null) { arcTop.Show(visible); arcTop.SetEnds(c + new Vector2(-half - 0.6f - speed01 * 1.2f, 0.05f), c + new Vector2(half + 0.3f, 0.1f)); }
            if (arcLow != null) { arcLow.Show(visible); arcLow.SetEnds(c + new Vector2(-half - 0.2f - speed01 * 2f, -0.15f), c + new Vector2(half, -0.1f)); }
            if (legBack != null) { legBack.Show(visible); legBack.SetEnds(c + new Vector2(-half * 0.6f, -0.1f), new Vector2(boardX - half * 0.8f, BoardTop - 0.65f)); }
            if (legFront != null) { legFront.Show(visible); legFront.SetEnds(c + new Vector2(half * 0.6f, -0.1f), new Vector2(boardX + half * 0.7f, BoardTop - 0.65f)); }

            // Estela de chispas y nodos de Ranvier que se encienden al pasar.
            if (state == State.Riding)
            {
                emit -= dt;
                if (emit <= 0f)
                {
                    emit = Mathf.Lerp(0.05f, 0.02f, speed01);
                    ParticleFX.Electric(new Vector2(boardX - half - 0.3f, BoardTop - 0.25f + Random.Range(-0.2f, 0.2f)), 2);
                }
            }
            for (int i = 0; i < nodes.Count; i++)
            {
                SpriteRenderer n = nodes[i];
                if (n == null) continue;
                float d = boardX - nodeX[i];
                float lit = state == State.Riding && d > -1f && d < 3f ? 1f : 0f;
                Color col = n.color;
                col.a = Mathf.MoveTowards(col.a, lit > 0f ? 1f : 0.25f, dt * 4f);
                n.color = col;
                n.transform.localScale = Vector3.one * (0.9f + col.a * 0.9f);
            }
        }

        private void Update()
        {
            // Descargas: se prenden y se apagan con su ritmo (con aviso antes de prenderse).
            float t = Time.time;
            foreach (ObstacleView v in views)
            {
                if (v.data.kind == SurfObstacle.Kind.Germ && !v.popped)
                {
                    v.root.position = new Vector3(v.data.x, BoardTop + v.data.height + Mathf.Sin(t * 3f + v.data.x) * 0.2f, 0f);
                    ShootGerm(v);
                }
                if (v.data.kind != SurfObstacle.Kind.Discharge) continue;
                float period = Mathf.Max(0.5f, v.data.period);
                float c = Mathf.Repeat(t + v.data.phase, period);
                bool on = c < v.data.onTime;
                float untilOn = period - c;
                if (on != v.On)
                {
                    v.On = on;
                    v.bolt.Show(on);
                    if (on && Mathf.Abs(boardX - v.data.x) < 14f) Sfx.EffectAt("Rayo_Cae", new Vector2(v.data.x, BoardTop + 2f), 0.35f);
                }
                if (on && Random.value < 0.3f) ParticleFX.Electric(new Vector2(v.data.x, BoardTop - 0.4f), 2);
                if (v.warn != null)
                {
                    float a = on ? 0.35f : untilOn < 0.45f ? Mathf.Abs(Mathf.Sin(t * 30f)) * 0.45f : 0f;
                    v.warn.color = new Color(1f, 0.95f, 0.4f, a);
                }
            }
            foreach (PickupView o in orbs)
                if (!o.taken) o.root.localScale = Vector3.one * (1f + Mathf.Sin(t * 6f + o.pos.x) * 0.1f);
        }

        /// <summary>Tus disparos revientan a los gérmenes flotantes.</summary>
        private void ShootGerm(ObstacleView v)
        {
            Vector2 at = v.root.position;
            for (int i = Projectile.Flying.Count - 1; i >= 0; i--)
            {
                Projectile p = Projectile.Flying[i];
                if (p == null || p.SourceTeam != Team.Player) continue;
                if ((p.Position - at).sqrMagnitude > 0.5f) continue;
                p.Consume();
                Pop(v);
                AddScore(100, at);
                return;
            }
        }

        private void Pop(ObstacleView v)
        {
            v.popped = true;
            v.root.gameObject.SetActive(false);
            ParticleFX.Play(ParticleFX.Kind.Burst, v.root.position, new Color(1f, 0.4f, 0.45f), 16);
            Sfx.EffectAt("Gas_Revienta", v.root.position, 0.6f);
        }

        private void CheckHazards(PlayerController player)
        {
            Vector2 feet = player.Position;
            var body = new Rect(feet.x - 0.35f, feet.y, 0.7f, player.IsCrouching ? 1f : 1.7f);
            foreach (ObstacleView v in views)
            {
                if (v.hit || v.popped) continue;
                bool touch = false;
                switch (v.data.kind)
                {
                    case SurfObstacle.Kind.Lesion:
                        touch = body.Overlaps(new Rect(v.data.x - 0.45f, BoardTop - 0.2f, 0.9f, Mathf.Max(0.6f, v.data.height) + 0.1f));
                        break;
                    case SurfObstacle.Kind.Germ:
                    {
                        Vector2 g = v.root.position;
                        float cx = Mathf.Clamp(g.x, body.xMin, body.xMax), cy = Mathf.Clamp(g.y, body.yMin, body.yMax);
                        touch = (new Vector2(cx, cy) - g).sqrMagnitude < 0.5f * 0.5f;
                        break;
                    }
                    case SurfObstacle.Kind.Discharge:
                        touch = v.On && Mathf.Abs(feet.x - v.data.x) < 0.6f;
                        break;
                }
                if (!touch) continue;
                v.hit = true;
                DamageInfo info = DamageInfo.Create(damage, DamageKind.Environment, Team.Neutral, new Vector2(v.data.x, feet.y + 0.8f));
                info.blockable = false;
                info.knockback = 0f;
                player.Health.ApplyDamage(info);
                ScreenFeedback.Blast(0.3f);
                ParticleFX.Electric(feet + Vector2.up * 0.8f, 14);
                combo = 0;
                comboTimer = 0f;
                boost = 0f;
                if (v.data.kind == SurfObstacle.Kind.Germ) Pop(v);
                speed = Mathf.Max(MinSpeed, speed * 0.7f);   // el golpe te frena
            }

            Vector2 center = feet + Vector2.up * 0.9f;
            foreach (PickupView o in orbs)
            {
                if (o.taken || (o.pos - center).sqrMagnitude > 0.95f * 0.95f) continue;
                o.taken = true;
                o.root.gameObject.SetActive(false);
                collected++;
                // COMBO: neurotransmisores seguidos (sin dejar pasar 1.2 s) multiplican los puntos, hasta x5.
                combo = comboTimer > 0f ? combo + 1 : 1;
                comboTimer = 1.2f;
                bestCombo = Mathf.Max(bestCombo, combo);
                int mult = Mathf.Min(5, 1 + (combo - 1) / 2);
                ParticleFX.Sparkle(o.pos, new Color(1f, 0.85f, 0.35f));
                Sfx.Effect("Recoger_Capsula", 0.35f);
                AddScore(25 * mult, o.pos);
                if (combo >= 3 && combo % 2 == 1) SpeedBanner.Show($"COMBO x{mult}", new Color(1f, 0.85f, 0.35f), 0.7f);
                if (collected % 5 == 0) { player.Health.Heal(6f); ParticleFX.Play(ParticleFX.Kind.Heal, center, new Color(0.5f, 1f, 0.6f), 10); }
            }
        }

        /// <summary>Aterrizaje perfecto: caer en la tabla después de un salto de verdad da un acelerón corto.</summary>
        private void CheckLanding(PlayerController player, float dt)
        {
            bool grounded = player.Motor.IsGrounded;
            if (!grounded) airTime += dt;
            else if (!wasGrounded)
            {
                if (airTime > 0.35f)
                {
                    boost = 0.7f;
                    ParticleFX.Electric(player.Position, 12);
                    Sfx.Effect("Jugador_Dash", 0.5f);
                }
                airTime = 0f;
            }
            wasGrounded = grounded;
        }

        private static void AddScore(int points, Vector2 at)
        {
            LevelManager lm = LevelManager.Current;
            if (lm != null && lm.Stats != null) lm.Stats.AddScoreAt(points, at);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 0.85f, 1f, 0.8f);
            Gizmos.DrawLine(new Vector3(startX, boardY, 0f), new Vector3(endX, boardY, 0f));
            foreach (SurfObstacle o in obstacles) Gizmos.DrawWireCube(new Vector3(o.x, boardY + 1f, 0f), new Vector3(0.8f, 2f, 0f));
        }
    }
}
