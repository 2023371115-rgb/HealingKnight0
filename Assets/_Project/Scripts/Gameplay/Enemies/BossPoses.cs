using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// DIBUJO de un jefe con sus poses: Normal, Ataca, Enojado y Derrotado. Solo existe si hay PNG en
    /// Art/Jefes/&lt;Jefe&gt;/&lt;Jefe&gt;_&lt;Pose&gt;.png: lo agregan PrefabSetup / SceneSetup al regenerar (PrefabSetup.AddBossPoses).
    /// Si no hay dibujos, el jefe se arma con sus figuras de siempre.
    /// - Los jefes que dibujan sus figuras en código (Start) preguntan <see cref="HasArt"/> y, si hay, llaman
    ///   <see cref="Build"/> en lugar de armar las figuras.
    /// - Las poses que falten usan la más parecida (Ataca → Enojado → Normal).
    /// - ANIMADO (opcional): si hay cuadros &lt;Jefe&gt;_Normal01..NN y &lt;Jefe&gt;_Ataca01..NN, la pose Normal (y Enojado, más
    ///   rápido) pasa los cuadros de Normal en bucle, y Ataca pasa los de Ataca: los primeros 'attackIntroFrames' una vez
    ///   (preparar el golpe) y luego el resto en bucle. Con <see cref="HoldIntro"/> se queda en los de preparar.
    /// </summary>
    public class BossPoses : MonoBehaviour
    {
        public enum Pose { Normal, Attack, Angry, Defeated }

        [SerializeField] private Sprite normal, attack, angry, defeated;
        [SerializeField] private SpriteRenderer target;
        [SerializeField] private int sortingOrder = 10;
        [SerializeField] private Sprite[] idleFrames, attackFrames, defeatedFrames;
        [SerializeField] private float idleFps = 10f, attackFps = 12f;
        [SerializeField] private int attackIntroFrames = 2;

        private float animStart, attackStart, defeatedStart;
        private const float DefeatedFps = 10f;
        /// <summary>Lo que dura la animación de muerte (0 = no hay).</summary>
        public float DefeatedDuration => defeatedFrames != null && defeatedFrames.Length > 0 ? defeatedFrames.Length / DefeatedFps + 0.2f : 0f;
        /// <summary>Animado: mientras sea true, Ataca se queda en sus cuadros de preparar (p. ej. tomando aire antes de la llamarada).</summary>
        public bool HoldIntro
        {
            get => holdIntro;
            set { if (holdIntro && !value) attackStart = Time.time; holdIntro = value; }
        }
        private bool holdIntro;
        private bool Animated => idleFrames != null && idleFrames.Length > 0;

        private float attackUntil;
        private bool angryBase;

        public bool HasArt => normal != null;
        /// <summary>Su cara para la barra del jefe y los diálogos: la pose Normal (o el primer cuadro de reposo).</summary>
        public Sprite Face => normal != null ? normal : idleFrames != null && idleFrames.Length > 0 ? idleFrames[0] : null;
        public SpriteRenderer Target => target;
        public Pose Current { get; private set; }

        public void Configure(Sprite normalPose, Sprite attackPose, Sprite angryPose, Sprite defeatedPose, SpriteRenderer renderer, int order)
        {
            normal = normalPose;
            attack = attackPose;
            angry = angryPose;
            defeated = defeatedPose;
            target = renderer;
            sortingOrder = order;
        }

        /// <summary>Cuadros de animación (vacíos = poses fijas).</summary>
        public void SetFrames(Sprite[] idle, Sprite[] attackAnim, float idleSpeed, float attackSpeed, int introFrames)
        {
            idleFrames = idle;
            attackFrames = attackAnim;
            idleFps = idleSpeed;
            attackFps = attackSpeed;
            attackIntroFrames = introFrames;
            if (Animated) normal = idleFrames[0];
            if (attackFrames != null && attackFrames.Length > 0) attack = attackFrames[Mathf.Min(introFrames, attackFrames.Length - 1)];
        }

        /// <summary>Cuadros de muerte: se pasan una vez y se queda en el último.</summary>
        public void SetDefeatedFrames(Sprite[] frames) => defeatedFrames = frames;

        /// <summary>Crea el dibujo (si todavía no existe) como hijo de 'parent'. Devuelve su SpriteRenderer.</summary>
        public SpriteRenderer Build(Transform parent, Vector2 localPosition)
        {
            if (!HasArt) return null;
            if (target == null)
            {
                var go = new GameObject("DibujoJefe");
                go.transform.SetParent(parent, false);
                go.transform.localPosition = localPosition;
                target = go.AddComponent<SpriteRenderer>();
                target.sortingOrder = sortingOrder;
            }
            target.sprite = normal;
            return target;
        }

        /// <summary>Cambia de pose. Normal y Enojado son "de fondo"; Ataca dura 'attackSeconds' y regresa sola.</summary>
        public void Show(Pose pose, float attackSeconds = 0.6f)
        {
            if (pose == Pose.Attack)
            {
                if (Current != Pose.Attack) attackStart = Time.time;
                attackUntil = Time.time + attackSeconds;
            }
            if (pose == Pose.Defeated && Current != Pose.Defeated) defeatedStart = Time.time;
            Current = pose;
            Apply();
        }

        private void Update()
        {
            if (Current == Pose.Attack && Time.time > attackUntil && !holdIntro)
            {
                Current = angryBase ? Pose.Angry : Pose.Normal;
                Apply();
            }
            if (Animated || (Current == Pose.Defeated && defeatedFrames != null && defeatedFrames.Length > 0)) Apply();
        }

        /// <summary>El cuadro que toca ahora (null = usar la pose fija).</summary>
        private Sprite Frame()
        {
            if (Current == Pose.Defeated && defeatedFrames != null && defeatedFrames.Length > 0)
                return defeatedFrames[Mathf.Min(defeatedFrames.Length - 1, (int)((Time.time - defeatedStart) * DefeatedFps))];
            if (!Animated) return null;
            switch (Current)
            {
                case Pose.Attack:
                {
                    if (attackFrames == null || attackFrames.Length == 0) return null;
                    int intro = Mathf.Clamp(attackIntroFrames, 0, attackFrames.Length - 1);
                    int i = (int)((Time.time - attackStart) * attackFps);
                    if (holdIntro) return attackFrames[intro > 0 ? i % intro : 0];
                    if (i < intro) return attackFrames[i];
                    int loop = attackFrames.Length - intro;
                    return attackFrames[intro + (i - intro) % loop];
                }
                case Pose.Defeated:
                    return defeated != null ? null : idleFrames[0];
                default:
                {
                    float fps = Current == Pose.Angry ? idleFps * 1.4f : idleFps;
                    return idleFrames[(int)((Time.time - animStart) * fps) % idleFrames.Length];
                }
            }
        }

        /// <summary>La pose "de fondo" (a la que se regresa después de atacar): enojado desde la mitad de la pelea, por ejemplo.</summary>
        public void SetAngry(bool value)
        {
            angryBase = value;
            if (Current != Pose.Attack && Current != Pose.Defeated) { Current = value ? Pose.Angry : Pose.Normal; Apply(); }
        }

        private void Apply()
        {
            if (target == null || !HasArt) return;
            Sprite s = Frame();
            if (s != null) { if (target.sprite != s) target.sprite = s; return; }
            switch (Current)
            {
                case Pose.Attack: s = attack != null ? attack : angry; break;
                case Pose.Angry: s = Animated ? normal : angry; break;
                case Pose.Defeated: s = defeated != null ? defeated : angry; break;
                default: s = normal; break;
            }
            if (s == null) s = normal;
            if (target.sprite != s) target.sprite = s;
        }
    }
}
