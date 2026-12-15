using UnityEngine;

namespace HealingKnight.Gameplay.Effects
{
    /// <summary>
    /// Partículas de retroalimentación (Shuriken / ParticleSystem): chispas al pegarle a un enemigo, estallido cuando
    /// cae, destello rojo cuando te dañan, burbujas verdes al curarte, explosión de bombas y misiles, y la estela y el
    /// humo que van dejando en el aire.
    /// OPTIMIZACIÓN: hay UN solo ParticleSystem por tipo de efecto y cada golpe solo le pide partículas con Emit
    /// (posición y color). No se crean ni destruyen objetos por golpe, así que no genera basura para el GC.
    /// La textura y el material (Resources/FX/Particula) los crea "Regenerar proyecto base".
    /// </summary>
    public static class ParticleFX
    {
        public enum Kind { Hit, Burst, Hurt, Heal, Explosion, Sparkle, Fire, Electric, Smoke, Trail }
        private const int KindCount = 10;

        private static Transform root;
        private static ParticleSystem[] systems;
        private static Material material;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            root = null;
            systems = null;
            material = null;
        }

        public static void Hit(Vector2 at, Color color) => Play(Kind.Hit, at, color, 9);
        public static void Burst(Vector2 at, Color color, float size = 1f) => Play(Kind.Burst, at, color, Mathf.RoundToInt(18 * Mathf.Clamp(size, 0.6f, 3f)));
        public static void Hurt(Vector2 at) => Play(Kind.Hurt, at, new Color(1f, 0.25f, 0.3f), 14);
        public static void Heal(Vector2 at) => Play(Kind.Heal, at, new Color(0.5f, 1f, 0.6f), 12);
        public static void Explosion(Vector2 at, Color color) => Play(Kind.Explosion, at, color, 40);
        public static void Sparkle(Vector2 at, Color color) => Play(Kind.Sparkle, at, color, 10);
        /// <summary>Chispas eléctricas rápidas (impulso nervioso, rayos).</summary>
        public static void Electric(Vector2 at, int count = 4) =>
            Play(Kind.Electric, at, Color.Lerp(new Color(1f, 1f, 0.85f), new Color(0.45f, 0.85f, 1f), Random.value), count);

        /// <summary>Llamas AZULES que suben (la "llamarada" de inflamación del dragón del corazón).</summary>
        public static void Fire(Vector2 at, int count = 3) =>
            Play(Kind.Fire, at, Color.Lerp(new Color(0.8f, 0.96f, 1f), new Color(0.2f, 0.5f, 1f), Random.value), count);

        /// <summary>Bocanadas de humo que crecen y se desvanecen (escape del misil, lo que queda de una explosión).</summary>
        public static void Smoke(Vector2 at, Color color, int count = 1) => Play(Kind.Smoke, at, color, count);

        /// <summary>Chispitas que se quedan quietas donde pasó algo (la estela de las bombas y los misiles).</summary>
        public static void Trail(Vector2 at, Color color, int count = 1) => Play(Kind.Trail, at, color, count);

        public static void Play(Kind kind, Vector2 at, Color color, int count)
        {
            ParticleSystem ps = Get(kind);
            count = WebPerformance.Particles(count);   // en Web, la mitad
            if (ps == null || count <= 0) return;
            var p = new ParticleSystem.EmitParams
            {
                position = new Vector3(at.x, at.y, -0.5f),
                startColor = color,
                applyShapeToPosition = true
            };
            ps.Emit(p, count);
        }

        private static ParticleSystem Get(Kind kind)
        {
            if (root == null)
            {
                var go = new GameObject("Efectos (partículas)");
                root = go.transform;
                systems = new ParticleSystem[KindCount];
                if (material == null) material = Resources.Load<Material>("FX/Particula");
                if (material == null)
                {
                    Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    if (shader == null) shader = Shader.Find("Sprites/Default");
                    if (shader != null) material = new Material(shader);
                }
            }
            int i = (int)kind;
            if (systems[i] == null) systems[i] = Create(kind);
            return systems[i];
        }

        private static ParticleSystem Create(Kind kind)
        {
            var go = new GameObject("FX_" + kind);
            go.transform.SetParent(root, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            // Valores por tipo: vida, velocidad, tamaño, gravedad, radio de salida.
            float lifeMin = 0.25f, lifeMax = 0.5f, speedMin = 3f, speedMax = 7f, sizeMin = 0.08f, sizeMax = 0.18f, gravity = 0.6f, radius = 0.15f;
            switch (kind)
            {
                case Kind.Burst: lifeMin = 0.4f; lifeMax = 0.8f; speedMin = 2f; speedMax = 6f; sizeMin = 0.15f; sizeMax = 0.35f; gravity = 0.25f; radius = 0.35f; break;
                case Kind.Hurt: lifeMin = 0.3f; lifeMax = 0.55f; speedMin = 2.5f; speedMax = 5.5f; sizeMin = 0.1f; sizeMax = 0.22f; gravity = 0.8f; radius = 0.3f; break;
                case Kind.Heal: lifeMin = 0.6f; lifeMax = 1.1f; speedMin = 0.6f; speedMax = 1.6f; sizeMin = 0.12f; sizeMax = 0.26f; gravity = -0.35f; radius = 0.5f; break;
                case Kind.Explosion: lifeMin = 0.35f; lifeMax = 0.75f; speedMin = 4f; speedMax = 11f; sizeMin = 0.18f; sizeMax = 0.45f; gravity = 0.15f; radius = 0.4f; break;
                case Kind.Electric: lifeMin = 0.12f; lifeMax = 0.35f; speedMin = 3f; speedMax = 8f; sizeMin = 0.06f; sizeMax = 0.16f; gravity = 0f; radius = 0.25f; break;
                case Kind.Fire: lifeMin = 0.25f; lifeMax = 0.55f; speedMin = 0.5f; speedMax = 2.2f; sizeMin = 0.3f; sizeMax = 0.7f; gravity = -0.9f; radius = 0.45f; break;
                case Kind.Sparkle: lifeMin = 0.4f; lifeMax = 0.8f; speedMin = 0.8f; speedMax = 2.5f; sizeMin = 0.1f; sizeMax = 0.2f; gravity = -0.2f; radius = 0.3f; break;
                case Kind.Smoke: lifeMin = 0.45f; lifeMax = 0.9f; speedMin = 0.15f; speedMax = 0.7f; sizeMin = 0.22f; sizeMax = 0.42f; gravity = -0.12f; radius = 0.08f; break;
                case Kind.Trail: lifeMin = 0.18f; lifeMax = 0.42f; speedMin = 0.05f; speedMax = 0.6f; sizeMin = 0.07f; sizeMax = 0.16f; gravity = 0f; radius = 0.06f; break;
            }

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = true;                      // siempre "encendido" (sin emisión propia) para que Emit funcione
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = kind == Kind.Explosion || kind == Kind.Fire || kind == Kind.Electric || kind == Kind.Trail ? 500 : 250;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.gravityModifier = gravity;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;              // nada sale solo: todo es con Emit

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(fade);

            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, kind == Kind.Heal || kind == Kind.Sparkle
                ? AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1f)
                : kind == Kind.Smoke ? AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.6f)   // el humo se esponja
                : AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.sortingOrder = 60;   // encima de enemigos y del jugador
            }
            ps.Play();
            return ps;
        }
    }
}
