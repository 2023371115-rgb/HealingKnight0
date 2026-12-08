using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Hazards
{
    /// <summary>
    /// MACRÓFAGO DEL BAZO que te persigue: cuando pasas 'startX' aparece atrás de ti y avanza (más lento que corriendo).
    /// Si te alcanza te muerde y te avienta hacia adelante. Se va al llegar a 'endX'.
    /// Biología: los macrófagos del bazo se comen a los glóbulos rojos viejos y a lo que se queda atorado.
    /// DIBUJO (Art/Enemigos/Circulatorio/Resources/Macrofago/, mirando a la DERECHA), lo primero que encuentre:
    ///  - ANIMACIÓN: Macrofago_Correr01..NN (ciclo de carrera) y Macrofago_Ataca01..NN (mordida, cuando te alcanza);
    ///  - dos poses: Macrofago_Normal y Macrofago_Ataca;
    ///  - nada: se arma con círculos.
    /// </summary>
    public class MacrophageChase : MonoBehaviour
    {
        [SerializeField] private float startX, endX;
        [SerializeField] private float speed = 4.2f;
        [SerializeField] private float damage = 14f;
        [SerializeField] private float floorY;

        private bool running, done, toldEat;
        private float x, hurtCooldown;
        private Transform art, mouth;
        private SpriteRenderer drawing;
        private Sprite normalSprite, attackSprite;
        private Sprite[] runFrames, biteFrames;
        private float drawingScale, frameTime;
        private const float RunFps = 12f, BiteFps = 10f;
        private const float DrawingHeight = 5f;   // alto del dibujo en unidades (como los círculos)

        public void Configure(float fromX, float toX, float groundY, float chaseSpeed)
        {
            startX = fromX; endX = toX; floorY = groundY; speed = chaseSpeed;
        }

        private void Start()
        {
            art = new GameObject("Macrofago").transform;
            art.SetParent(transform, false);

            runFrames = LoadFrames("Macrofago/Macrofago_Correr");
            biteFrames = LoadFrames("Macrofago/Macrofago_Ataca");
            normalSprite = runFrames.Length > 0 ? runFrames[0] : CodeSprites.ResourceArt("Macrofago/Macrofago_Normal");
            attackSprite = biteFrames.Length > 0 ? biteFrames[0] : CodeSprites.ResourceArt("Macrofago/Macrofago_Ataca");
            if (normalSprite != null)
            {
                var go = new GameObject("Dibujo");
                go.transform.SetParent(art, false);
                drawing = go.AddComponent<SpriteRenderer>();
                drawing.sprite = normalSprite;
                drawing.sortingOrder = 41;
                // Una sola escala (la del primer cuadro) para todos: así los cuadros conservan su tamaño relativo.
                drawingScale = DrawingHeight / Mathf.Max(0.01f, normalSprite.bounds.size.y);
                go.transform.localScale = new Vector3(drawingScale, drawingScale, 1f);
                SetDrawing(normalSprite);
                art.gameObject.SetActive(false);
                return;
            }

            Color edge = new Color(0.4f, 0.3f, 0.2f), body = new Color(0.95f, 0.85f, 0.7f);
            CodeSprites.Add(art, CodeSprites.Circle, edge, 40, new Vector2(0f, 2.2f), new Vector2(4.6f, 4.4f), "Contorno");
            CodeSprites.Add(art, CodeSprites.Circle, body, 41, new Vector2(0f, 2.2f), new Vector2(4.3f, 4.1f), "Cuerpo");
            for (int i = 0; i < 5; i++)
            {
                float a = (i * 72f + 30f) * Mathf.Deg2Rad;
                Vector2 p = new Vector2(Mathf.Cos(a) * 2f, 2.2f + Mathf.Sin(a) * 1.9f);
                CodeSprites.Add(art, CodeSprites.Circle, edge, 40, p, Vector2.one * 1.5f, "PataContorno");
                CodeSprites.Add(art, CodeSprites.Circle, body, 41, p, Vector2.one * 1.3f, "Pata");
            }
            CodeSprites.Add(art, CodeSprites.Circle, new Color(0.6f, 0.4f, 0.7f), 42, new Vector2(-0.8f, 1.6f), new Vector2(1.3f, 1f), "Nucleo");
            // Glóbulos viejos que ya se comió (adentro).
            for (int i = 0; i < 3; i++)
                CodeSprites.Add(art, CodeSprites.Circle, new Color(0.6f, 0.25f, 0.2f, 0.8f), 42, new Vector2(-0.4f + i * 0.6f, 2.8f - i * 0.4f), new Vector2(0.7f, 0.3f), "GloboViejo");
            foreach (float ex in new[] { 0.6f, 1.4f })
            {
                CodeSprites.Add(art, CodeSprites.Circle, Color.white, 43, new Vector2(ex, 3.1f), new Vector2(0.55f, 0.65f), "Ojo");
                CodeSprites.Add(art, CodeSprites.Circle, Color.black, 44, new Vector2(ex + 0.1f, 3.05f), Vector2.one * 0.25f, "Pupila");
            }
            mouth = CodeSprites.Add(art, CodeSprites.Circle, new Color(0.35f, 0.05f, 0.1f), 43, new Vector2(1.3f, 2f), new Vector2(1.1f, 0.5f), "Boca").transform;
            art.gameObject.SetActive(false);
        }

        /// <summary>Prefijo01, Prefijo02... hasta que falte uno (también acepta Prefijo1, Prefijo2...).</summary>
        private static Sprite[] LoadFrames(string prefix)
        {
            var list = new List<Sprite>();
            for (int i = 1; i <= 64; i++)
            {
                Sprite s = CodeSprites.ResourceArt($"{prefix}{i:00}");
                if (s == null) s = CodeSprites.ResourceArt($"{prefix}{i}");
                if (s == null) break;
                list.Add(s);
            }
            return list.ToArray();
        }

        /// <summary>
        /// Se come a los gérmenes que alcanza (los macrófagos "comen" microbios: fagocitosis). Llévalo hacia ellos.
        /// Los jefes no.
        /// </summary>
        private void EatEnemies()
        {
            List<EnemyHealth> eaten = null;
            foreach (EnemyHealth e in EnemyHealth.Active)
            {
                if (e == null || !e.IsAlive || e.Data == null || e.Data.name.StartsWith("Jefe")) continue;
                Vector2 p = e.transform.position;
                if (p.x < x - 2.4f || p.x > x + 2.4f || p.y > floorY + 4.4f || p.y < floorY - 1f) continue;
                if (eaten == null) eaten = new List<EnemyHealth>();
                eaten.Add(e);
            }
            if (eaten == null) return;
            foreach (EnemyHealth e in eaten)
            {
                Effects.ParticleFX.Play(Effects.ParticleFX.Kind.Burst, e.transform.position, new Color(1f, 0.85f, 0.7f), 12);
                e.Kill();
            }
            Sfx.Effect("Colmena_Enjambre", 0.4f);
            if (!toldEat)
            {
                toldEat = true;
                GameplayEvents.RaiseMessage("¡El macrófago se COMIÓ a los gérmenes! (fagocitosis). Llévalo hacia ellos: es tu aliado... si no te alcanza.");
            }
        }

        /// <summary>Pone el cuadro y lo acomoda con los pies en el piso (cada cuadro puede tener otro recorte).</summary>
        private void SetDrawing(Sprite sprite)
        {
            drawing.sprite = sprite;
            drawing.transform.localPosition = new Vector3(0f, -sprite.bounds.min.y * drawingScale, 0f);
        }

        private void Update()
        {
            if (done || art == null) return;
            float dt = Time.deltaTime;
            PlayerController player = PlayerController.Current;
            if (player == null) return;
            if (!running)
            {
                if (player.Position.x < startX) return;
                running = true;
                x = startX - 9f;
                art.gameObject.SetActive(true);
                GameplayEvents.RaiseMessage("¡Un MACRÓFAGO del bazo! Se come a los glóbulos viejos... y a lo que se atora. ¡CORRE!");
                Sfx.Effect("Colmena_Enjambre", 0.6f);
            }
            // Si te quedas muy atrás (reapareciste), espera.
            if (player.Position.x < x - 3f) x = player.Position.x - 9f;
            x += speed * dt;
            art.position = new Vector3(x, floorY, 0f);
            art.localScale = new Vector3(1f + Mathf.Sin(Time.time * 5f) * 0.04f, 1f + Mathf.Cos(Time.time * 5f) * 0.04f, 1f);
            if (mouth != null) mouth.localScale = new Vector3(1.1f, 0.5f + Mathf.Abs(Mathf.Sin(Time.time * 6f)) * 0.6f, 1f);
            if (drawing != null)
            {
                // Corre en ciclo; cuando te tiene cerca, muerde (o abre la boca).
                bool close = player.Position.x - x < 5f;
                frameTime += dt;
                Sprite want;
                if (close && biteFrames.Length > 0) want = biteFrames[(int)(frameTime * BiteFps) % biteFrames.Length];
                else if (!close && runFrames.Length > 0) want = runFrames[(int)(frameTime * RunFps) % runFrames.Length];
                else want = close && attackSprite != null ? attackSprite : normalSprite;
                if (drawing.sprite != want) SetDrawing(want);
            }
            if (x > endX)
            {
                done = true;
                art.gameObject.SetActive(false);
                GameplayEvents.RaiseMessage("Se quedó atrás, comiéndose glóbulos viejos. ¡Uf!");
                return;
            }
            EatEnemies();
            if (hurtCooldown > 0f) { hurtCooldown -= dt; return; }
            if (!player.Health.IsAlive) return;
            if (player.Position.x < x + 2.2f && player.Position.x > x - 2.4f && player.Position.y < floorY + 4.4f)
            {
                DamageInfo info = DamageInfo.Create(damage, DamageKind.Contact, Team.Enemy, new Vector2(x, floorY + 2f));
                info.knockback = 9f;
                player.Health.ApplyDamage(info);
                hurtCooldown = 1f;
            }
        }
    }
}
