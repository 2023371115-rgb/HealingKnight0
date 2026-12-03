using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using TMPro;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// RETO MENTAL del cerebro: una pizarra hace una pregunta y hay 3 repisas con respuestas. Para contestar, PÁRATE
    /// en la repisa (medio segundo). Hay que acertar 'rounds' veces para abrir la compuerta; cada pregunta es nueva y al
    /// azar (no se puede memorizar). Si fallas: un toque, pierdes un acierto y te dice cuál era.
    ///  - STROOP (lóbulo frontal, control): la palabra "ROJO" pintada de azul... ¿qué te preguntan, el COLOR o la PALABRA?
    ///  - NÚMEROS (lóbulo parietal): cuentas rápidas y series ("2, 4, 6, ?").
    ///  - MEMORIA (hipocampo): se muestran colores en fila, se tapan, y te pregunta uno.
    /// </summary>
    public class MindPuzzle : MonoBehaviour
    {
        public enum Mode { Stroop, Numbers, Memory }

        [SerializeField] private Mode mode;
        [SerializeField] private float centerX, floorY, gateX;
        [SerializeField] private int rounds = 3;
        [SerializeField] private float padHeight = 1.6f;
        [SerializeField] private float padSpacing = 3.4f;
        [SerializeField] private float padWidth = 2.2f;
        [SerializeField, TextArea] private string intro;
        [SerializeField] private Font font;

        private enum State { Waiting, Showing, Asking, Feedback, Solved }
        private State state;
        private float timer, hold;
        private int progress, correct, standing = -1, mistakes;
        private bool mustLeave, said;

        private readonly List<Transform> pads = new List<Transform>();
        private readonly List<SpriteRenderer> padGlow = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> padSwatch = new List<SpriteRenderer>();
        private readonly List<TextMeshPro> padText = new List<TextMeshPro>();
        private readonly List<SpriteRenderer> padFill = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> memoryDots = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> progressDots = new List<SpriteRenderer>();
        private TextMeshPro question, big, hint;
        private GameObject gate;
        private SpriteRenderer gateGlow;
        private string explain;
        private int[] options = new int[3];

        private static readonly string[] ColorNames = { "ROJO", "AZUL", "VERDE", "AMARILLO", "MORADO" };
        private static readonly Color[] Colors =
        {
            new Color(1f, 0.28f, 0.28f), new Color(0.3f, 0.55f, 1f), new Color(0.3f, 0.9f, 0.4f),
            new Color(1f, 0.88f, 0.2f), new Color(0.75f, 0.4f, 1f)
        };
        private static readonly Color PadIdle = new Color(0.35f, 0.5f, 1f, 0.35f);
        private static readonly Color Good = new Color(0.45f, 1f, 0.55f, 0.85f);
        private static readonly Color Bad = new Color(1f, 0.3f, 0.3f, 0.85f);

        public void Configure(Mode puzzleMode, float x, float floor, float wallX, int count, string message, Font textFont)
        {
            mode = puzzleMode; centerX = x; floorY = floor; gateX = wallX; rounds = Mathf.Max(1, count); intro = message; font = textFont;
        }

        // ---------- Armado ----------

        private void Start()
        {
            BuildBoard();
            for (int i = 0; i < 3; i++) BuildPad(i);
            BuildGate();
            ShowIdle();
        }

        private void BuildBoard()
        {
            Transform b = new GameObject("Pizarra").transform;
            b.SetParent(transform, false);
            b.position = new Vector3(centerX, floorY + 6.9f, 0f);
            CodeSprites.Add(b, CodeSprites.Glow, new Color(0.5f, 0.6f, 1f, 0.3f), -30, Vector2.zero, new Vector2(11f, 4.2f), "Halo");
            CodeSprites.Add(b, CodeSprites.Square, new Color(0.35f, 0.55f, 1f, 1f), -29, Vector2.zero, new Vector2(9.2f, 3f), "Borde");
            CodeSprites.Add(b, CodeSprites.Square, new Color(0.06f, 0.04f, 0.16f, 0.96f), -28, Vector2.zero, new Vector2(9f, 2.8f), "Fondo");
            question = WorldText.Create(b, "", new Vector2(0f, 0.95f), new Vector2(8.6f, 0.6f), new Color(0.8f, 0.85f, 1f), -27, font, 3f);
            big = WorldText.Create(b, "", new Vector2(0f, -0.05f), new Vector2(8.4f, 1.3f), Color.white, -27, font, 8f);
            hint = WorldText.Create(b, "", new Vector2(0f, -1.9f), new Vector2(9f, 0.45f), new Color(1f, 0.9f, 0.45f), -27, font, 2.2f);
            for (int i = 0; i < 4; i++)
                memoryDots.Add(CodeSprites.Add(b, CodeSprites.Circle, Color.white, -26, new Vector2(-2.4f + i * 1.6f, -0.05f), Vector2.one * 0.95f, "Recuerdo" + i));
            for (int i = 0; i < rounds; i++)
                progressDots.Add(CodeSprites.Add(b, CodeSprites.Circle, new Color(0.3f, 0.3f, 0.45f), -26,
                    new Vector2((i - (rounds - 1) * 0.5f) * 0.55f, -1.1f), Vector2.one * 0.32f, "Acierto" + i));
            SetMemoryDots(false);
        }

        private void BuildPad(int i)
        {
            Transform p = new GameObject("Repisa" + i).transform;
            p.SetParent(transform, false);
            float x = centerX + (i - 1) * padSpacing, top = floorY + padHeight;
            p.position = new Vector3(x, top, 0f);
            p.gameObject.layer = PhysicsLayers.Ground;
            var box = p.gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(padWidth, 0.3f);
            box.offset = new Vector2(0f, -0.15f);
            box.usedByEffector = true;
            var eff = p.gameObject.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;
            CodeSprites.Add(p, CodeSprites.Square, new Color(0.07f, 0.04f, 0.18f, 1f), -6, new Vector2(0f, -0.25f), new Vector2(padWidth + 0.14f, 0.54f), "Borde");
            CodeSprites.Add(p, CodeSprites.Square, new Color(0.28f, 0.2f, 0.55f, 1f), -5, new Vector2(0f, -0.25f), new Vector2(padWidth, 0.4f), "Repisa");
            padFill.Add(CodeSprites.Add(p, CodeSprites.Square, new Color(1f, 0.95f, 0.5f, 0.9f), -4, new Vector2(-padWidth * 0.5f, -0.06f), new Vector2(0.01f, 0.08f), "Carga"));
            padGlow.Add(CodeSprites.Add(p, CodeSprites.Glow, PadIdle, -7, new Vector2(0f, 0.4f), new Vector2(padWidth * 1.4f, 2.2f), "Brillo"));
            // Respuesta: muestra de color (Stroop/Memoria) y/o texto (números o el nombre del color).
            padSwatch.Add(CodeSprites.Add(p, CodeSprites.Circle, Color.white, -3, new Vector2(0f, 1.35f), Vector2.one * 0.8f, "Color"));
            padText.Add(WorldText.Create(p, "", new Vector2(0f, mode == Mode.Numbers ? 1.3f : 0.7f), new Vector2(padWidth, mode == Mode.Numbers ? 1f : 0.45f), Color.white, -2, font, mode == Mode.Numbers ? 6f : 2.4f));
            pads.Add(p);
        }

        private void BuildGate()
        {
            gate = new GameObject("CompuertaMental");
            gate.transform.SetParent(transform, false);
            gate.transform.position = new Vector3(gateX, floorY, 0f);
            gate.layer = PhysicsLayers.Ground;
            const float h = 9f;
            var box = gate.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.2f, h);
            box.offset = new Vector2(0f, h * 0.5f);
            CodeSprites.Add(gate.transform, CodeSprites.Square, new Color(0.06f, 0.03f, 0.15f, 1f), 3, new Vector2(0f, h * 0.5f), new Vector2(1.34f, h));
            CodeSprites.Add(gate.transform, CodeSprites.Square, new Color(0.28f, 0.16f, 0.5f, 1f), 4, new Vector2(0f, h * 0.5f), new Vector2(1.1f, h));
            gateGlow = CodeSprites.Add(gate.transform, CodeSprites.Square, new Color(0.5f, 0.8f, 1f, 0.5f), 5, new Vector2(0f, h * 0.5f), new Vector2(0.18f, h));
        }

        // ---------- Juego ----------

        private void Update()
        {
            float dt = Time.deltaTime;
            PlayerController player = PlayerController.Current;
            if (state == State.Solved || player == null) return;
            if (gateGlow != null) gateGlow.color = new Color(0.5f, 0.8f, 1f, 0.3f + 0.25f * Mathf.Sin(Time.time * 4f));

            switch (state)
            {
                case State.Waiting:
                    if (Mathf.Abs(player.Position.x - centerX) < padSpacing + 4.5f)
                    {
                        if (!said && !string.IsNullOrEmpty(intro)) { said = true; GameplayEvents.RaiseMessage(intro); }
                        NextQuestion();
                    }
                    break;
                case State.Showing:
                    timer -= dt;
                    if (timer <= 0f) AskMemory();
                    break;
                case State.Asking:
                    UpdateStanding(player, dt);
                    break;
                case State.Feedback:
                    timer -= dt;
                    if (timer <= 0f)
                    {
                        if (progress >= rounds) Solve();
                        else NextQuestion();
                    }
                    break;
            }
        }

        private int PadUnder(PlayerController p)
        {
            if (!p.Motor.IsGrounded) return -1;
            Vector2 feet = p.Position;
            for (int i = 0; i < pads.Count; i++)
            {
                Vector2 c = pads[i].position;
                if (Mathf.Abs(feet.x - c.x) <= padWidth * 0.5f + 0.1f && Mathf.Abs(feet.y - c.y) < 0.3f) return i;
            }
            return -1;
        }

        private void UpdateStanding(PlayerController player, float dt)
        {
            int on = PadUnder(player);
            if (mustLeave)
            {
                hint.text = on >= 0 ? "Bájate de la repisa y vuelve a subir para contestar" : "";
                if (on < 0) mustLeave = false;
                on = -1;
            }
            if (on != standing) { standing = on; hold = 0f; }
            for (int i = 0; i < pads.Count; i++)
            {
                float k = i == standing ? Mathf.Clamp01(hold / 0.5f) : 0f;
                padFill[i].transform.localScale = new Vector3(Mathf.Max(0.01f, padWidth * k), 0.08f, 1f);
                padFill[i].transform.localPosition = new Vector3(-padWidth * 0.5f + padWidth * k * 0.5f, -0.06f, 0f);
            }
            if (standing < 0) return;
            hold += dt;
            if (hold >= 0.5f) Answer(standing, player);
        }

        private void Answer(int pad, PlayerController player)
        {
            state = State.Feedback;
            mustLeave = true;
            hold = 0f;
            standing = -1;
            foreach (SpriteRenderer f in padFill) f.transform.localScale = new Vector3(0.01f, 0.08f, 1f);
            if (pad == correct)
            {
                progress++;
                padGlow[pad].color = Good;
                Sfx.PlayAt(Sfx.LoadFirst("Secuencia_Nota_" + (progress % 5), "Neurona_Carga"), pads[pad].position, CombatAudio.Effects * 0.9f, 0f);
                ParticleFX.Sparkle(pads[pad].position + Vector3.up * 0.6f, new Color(0.6f, 1f, 0.7f));
                big.text = "¡BIEN!";
                big.color = new Color(0.55f, 1f, 0.6f);
                timer = 0.9f;
            }
            else
            {
                mistakes++;
                progress = Mathf.Max(0, progress - 1);
                padGlow[pad].color = Bad;
                padGlow[correct].color = Good;
                Sfx.Effect("Secuencia_Error", 0.7f);
                DamageInfo info = DamageInfo.Create(5f, DamageKind.Contact, Team.Enemy, pads[pad].position);
                info.knockback = 4f;
                player.Health.ApplyDamage(info);
                big.text = "¡NO!";
                big.color = new Color(1f, 0.4f, 0.4f);
                if (!string.IsNullOrEmpty(explain)) GameplayEvents.RaiseMessage(explain + " ¡Va otra pregunta!");
                timer = 1.8f;
            }
            SetMemoryDots(false);
            UpdateProgress();
        }

        private void Solve()
        {
            state = State.Solved;
            hint.text = "";
            Sfx.Effect("Secuencia_Correcta", 0.9f);
            question.text = "";
            big.text = "¡LISTO!";
            big.color = new Color(0.55f, 1f, 0.6f);
            GameplayEvents.RaiseMessage(mistakes == 0 ? "¡Perfecto, sin errores! La compuerta se abre." : "¡Reto superado! La compuerta se abre.");
            if (gate != null)
            {
                ParticleFX.Play(ParticleFX.Kind.Burst, gate.transform.position + Vector3.up * 3f, new Color(0.5f, 0.8f, 1f), 24);
                Destroy(gate);
            }
            foreach (SpriteRenderer g in padGlow) g.color = Good;
        }

        private void UpdateProgress()
        {
            for (int i = 0; i < progressDots.Count; i++)
                progressDots[i].color = i < progress ? new Color(0.5f, 1f, 0.6f) : new Color(0.3f, 0.3f, 0.45f);
        }

        private void ShowIdle()
        {
            question.text = mode == Mode.Stroop ? "LÓBULO FRONTAL" : mode == Mode.Numbers ? "LÓBULO PARIETAL" : "HIPOCAMPO";
            big.text = "?";
            big.color = Color.white;
            for (int i = 0; i < 3; i++) { padText[i].text = ""; padSwatch[i].enabled = false; }
            UpdateProgress();
        }

        private void ResetPads()
        {
            for (int i = 0; i < 3; i++) padGlow[i].color = PadIdle;
        }

        // ---------- Preguntas (siempre nuevas, al azar) ----------

        private void NextQuestion()
        {
            ResetPads();
            big.color = Color.white;
            switch (mode)
            {
                case Mode.Stroop: AskStroop(); break;
                case Mode.Numbers: if (Random.value < 0.5f) AskMath(); else AskSeries(); break;
                case Mode.Memory: ShowMemory(); return;
            }
            state = State.Asking;
        }

        private void AskStroop()
        {
            // La palabra dice un color y está PINTADA de otro. La pregunta alterna entre COLOR y PALABRA.
            int word = Random.Range(0, 4), ink;
            do { ink = Random.Range(0, 4); } while (ink == word);
            bool askInk = progress == 0 || Random.value < 0.6f;
            question.text = askInk ? "¿De qué COLOR está pintada?" : "¿Qué DICE la palabra?";
            big.text = ColorNames[word];
            big.color = Colors[ink];
            int answer = askInk ? ink : word, trap = askInk ? word : ink, other;
            do { other = Random.Range(0, 4); } while (other == answer || other == trap);
            SetColorOptions(answer, trap, other);
            explain = askInk ? $"Decía {ColorNames[word]}, pero estaba pintada de {ColorNames[ink]}: te preguntaban el COLOR."
                             : $"Estaba pintada de {ColorNames[ink]}, pero DECÍA {ColorNames[word]}: te preguntaban la PALABRA.";
        }

        private void AskMath()
        {
            int a, b, result;
            string text;
            int kind = Random.Range(0, 3);
            if (kind == 0) { a = Random.Range(3, 13); b = Random.Range(2, 10); result = a + b; text = $"{a} + {b}"; }
            else if (kind == 1) { a = Random.Range(8, 20); b = Random.Range(2, a - 2); result = a - b; text = $"{a} - {b}"; }
            else { a = Random.Range(2, 7); b = Random.Range(2, 7); result = a * b; text = $"{a} × {b}"; }
            question.text = "¿Cuánto es?";
            big.text = text + " = ?";
            SetNumberOptions(result, kind == 2 ? new[] { a, b, -a, -b, 1, -1 } : new[] { 1, -1, 2, -2, 10, -10 });
            explain = $"{text} = {result}.";
        }

        private void AskSeries()
        {
            int kind = Random.Range(0, 4);
            var terms = new int[5];
            string rule;
            int[] near;
            if (kind == 0)
            {
                int start = Random.Range(1, 10), k = Random.Range(2, 6);
                for (int i = 0; i < 5; i++) terms[i] = start + k * i;
                rule = $"sube de {k} en {k}"; near = new[] { 1, -1, k, -k };
            }
            else if (kind == 1)
            {
                int start = Random.Range(1, 5);
                for (int i = 0; i < 5; i++) terms[i] = start << i;
                rule = "cada uno es el DOBLE del anterior"; near = new[] { -terms[3], terms[3] / 2, 2, -2 };
            }
            else if (kind == 2)
            {
                int start = Random.Range(30, 50), k = Random.Range(3, 8);
                for (int i = 0; i < 5; i++) terms[i] = start - k * i;
                rule = $"baja de {k} en {k}"; near = new[] { 1, -1, k, -k };
            }
            else
            {
                int start = Random.Range(1, 6), x = Random.Range(1, 4), y = Random.Range(4, 7);
                terms[0] = start;
                for (int i = 1; i < 5; i++) terms[i] = terms[i - 1] + (i % 2 == 1 ? x : y);
                rule = $"suma {x}, luego {y}, y se repite"; near = new[] { x - y, y - x, 1, -1 };
            }
            question.text = "¿Qué número sigue?";
            big.text = $"{terms[0]}, {terms[1]}, {terms[2]}, {terms[3]}, ?";
            SetNumberOptions(terms[4], near);
            explain = $"La serie {rule}: seguía {terms[4]}.";
        }

        private int[] memory = new int[4];
        private int memoryAsk;

        private void ShowMemory()
        {
            // 4 colores en fila (sin repetir); se tapan y te pregunta uno.
            var bag = new List<int> { 0, 1, 2, 3, 4 };
            for (int i = 0; i < 4; i++)
            {
                int pick = bag[Random.Range(0, bag.Count)];
                bag.Remove(pick);
                memory[i] = pick;
                memoryDots[i].color = Colors[pick];
            }
            SetMemoryDots(true);
            question.text = "¡Memoriza los colores en orden!";
            big.text = "";
            for (int i = 0; i < 3; i++) { padText[i].text = ""; padSwatch[i].enabled = false; }
            state = State.Showing;
            timer = Mathf.Max(1.6f, 2.8f - progress * 0.4f);   // cada vez se ven menos tiempo
        }

        private void AskMemory()
        {
            for (int i = 0; i < 4; i++) memoryDots[i].color = new Color(0.3f, 0.3f, 0.45f);
            memoryAsk = Random.Range(0, 4);
            memoryDots[memoryAsk].color = new Color(0.7f, 0.7f, 0.9f);
            string[] ordinal = { "1.º", "2.º", "3.º", "4.º" };
            question.text = $"¿De qué color era el {ordinal[memoryAsk]}?";
            big.text = "";
            int answer = memory[memoryAsk], a, b;
            // Las otras opciones salen de la MISMA fila: hay que acordarse del orden, no solo de los colores.
            do { a = memory[Random.Range(0, 4)]; } while (a == answer);
            do { b = memory[Random.Range(0, 4)]; } while (b == answer || b == a);
            SetColorOptions(answer, a, b);
            explain = $"El {ordinal[memoryAsk]} era {ColorNames[answer]}.";
            state = State.Asking;
        }

        private void SetMemoryDots(bool on)
        {
            foreach (SpriteRenderer d in memoryDots) d.enabled = on;
            if (big != null) big.enabled = !on;
        }

        private void SetColorOptions(int answer, int x, int y)
        {
            int[] set = { answer, x, y };
            Shuffle(set);
            for (int i = 0; i < 3; i++)
            {
                options[i] = set[i];
                padSwatch[i].enabled = true;
                padSwatch[i].color = Colors[set[i]];
                padText[i].text = ColorNames[set[i]];
                padText[i].color = Color.white;   // el nombre en blanco: así no se confunde con la trampa
                if (set[i] == answer) correct = i;
            }
            if (mode == Mode.Memory) SetMemoryDots(true);
        }

        private void SetNumberOptions(int answer, int[] offsets)
        {
            var set = new List<int> { answer };
            int guard = 0;
            while (set.Count < 3 && guard++ < 50)
            {
                int v = answer + offsets[Random.Range(0, offsets.Length)];
                if (v >= 0 && !set.Contains(v)) set.Add(v);
            }
            while (set.Count < 3) set.Add(answer + set.Count * 3);
            int[] arr = set.ToArray();
            Shuffle(arr);
            for (int i = 0; i < 3; i++)
            {
                options[i] = arr[i];
                padSwatch[i].enabled = false;
                padText[i].text = arr[i].ToString();
                padText[i].color = new Color(1f, 0.95f, 0.6f);
                if (arr[i] == answer) correct = i;
            }
        }

        private static void Shuffle(int[] a)
        {
            for (int i = a.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int t = a[i]; a[i] = a[j]; a[j] = t;
            }
        }
    }
}
