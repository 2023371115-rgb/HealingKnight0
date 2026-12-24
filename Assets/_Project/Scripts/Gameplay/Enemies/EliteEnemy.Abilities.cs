using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Hazards;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// Habilidades de los élites (una por patógeno, cada una sacada de su biología):
    ///  - ANISAKIS: se ENTIERRA en la pared del estómago (el piso se abulta para avisar) y sale de golpe con una mordida;
    ///    si FALLA, queda aturdido un momento y recibe más daño (ventana de castigo); deja una nube de ALÉRGENOS que te
    ///    frena y te lastima; el ANTIHISTAMÍNICO calma la reacción.
    ///  - B. CEREUS: herido se encierra en ESPORA para sobrevivir (su IA de "Sporer"); al despertar suelta su toxina y el
    ///    estómago hace una ARCADA: una ola que te regresa.
    ///  - S. MUTANS GLOTÓN: escupe ÁCIDO LÁCTICO en arco que deja CARIES (charcos que queman); lo cubre una PLACA
    ///    pegajosa (glucanos) donde todo rebota: solo el HILO DENTAL se la arranca un rato.
    ///  - GIARDIA: se ANCLA con su disco (casi no le entra nada y se cura) hasta que la golpeas de cerca; pegada a ti,
    ///    lo que te cura te cura la mitad (malabsorción); con poca vida se ENQUISTA y huye hacia el intestino grueso.
    ///  - ROTAVIRUS: TRES CAPAS y cada una cambia su forma de pelear: rueda / gira, dispara una ráfaga de espinas y se
    ///    detiene (ventana para contraatacar) / núcleo veloz que avisa cada embestida con una ESTELA. Al romper la última
    ///    suelta una ola de DIARREA.
    ///  - AMIBA: abre su "boca" y se TRAGA tus cápsulas (crece) y luego te las escupe; a media vida se DIVIDE en dos
    ///    mitades más chicas y distintas.
    ///  - OXIURO HEMBRA: sale de NOCHE (baja la luz) y pone filas de HUEVOS pegajosos que eclosionan si no los rompes.
    /// </summary>
    public partial class EliteEnemy
    {
        // ---- compartido ----
        private float abilityTimer = 3.5f;
        private int step;            // paso de la habilidad en curso (0 = normal)
        private float stepTime;
        private Transform visualRoot;
        private Vector3 visualBase = Vector3.one;
        private readonly List<GameObject> owned = new List<GameObject>();

        // ---- anisakis / giardia (bulto) ----
        private Transform bulge;
        private float bulgeX;

        // ---- b. cereus ----
        private bool wasShelled;
        private float arcadaTimer = 6f;

        // ---- s. mutans ----
        private Transform plaque;
        private float plaqueRegrow;

        // ---- giardia ----
        private bool anchored, fleeing;
        private float anchorTime;
        private Transform disc;

        // ---- rotavirus ----
        private int layer;           // 0, 1, 2
        private readonly List<Transform> layerRings = new List<Transform>();
        private int rotStep;         // capa 2: 0 gira, 1 ráfaga, 2 pausa · núcleo: 0 apunta, 1 embiste, 2 se recupera
        private float rotTime, dashDir;
        private int volley;
        private SpriteRenderer trail;
        private const float SpinUp = 0.7f, BurstGap = 0.3f, CounterPause = 1.7f;
        private const float AimTime = 0.6f, DashTime = 0.4f, DashSpeed = 15f, Recover = 0.8f;

        // ---- anisakis (ventana de castigo) ----
        private Transform stars;
        private const float StunTime = 1.4f;

        // ---- amiba ----
        private bool mouthOpen;
        private int swallowed;
        private Transform mouth;
        private int halvesAlive;
        private Vector2 lastHalfPos;

        // ---- oxiuro ----
        private NightShade night;
        private readonly List<EnemyHealth> eggs = new List<EnemyHealth>();

        private static readonly Color AcidColor = new Color(0.75f, 1f, 0.3f);

        // ================================================================ despacho

        private void AbilityStart()
        {
            if (ModuleStart()) return;   // élite con módulo propio (respiratorio, nervioso, circulatorio)
            visualRoot = motor != null && motor.Visual != null ? motor.Visual : transform.Find("Visual");
            if (visualRoot != null) visualBase = visualRoot.localScale;
            switch (kind)
            {
                case EliteKind.MutansGloton: GrowPlaque(); break;
                case EliteKind.Rotavirus: BuildLayers(); health.HealthFloor01 = 0.67f; break;
                case EliteKind.Giardia: health.HealthFloor01 = 0.3f; break;
                case EliteKind.Entamoeba: health.HealthFloor01 = 0.5f; break;
            }
            health.DamageScale = AbilityDamageScale;
            health.Swallows = AbilitySwallows;
            health.Hit += OnAbilityHit;
        }

        private void AbilityUpdate(float dt)
        {
            stepTime += dt;
            if (ModuleUpdate(dt)) return;
            switch (kind)
            {
                case EliteKind.Anisakis: UpdateAnisakis(dt); break;
                case EliteKind.BCereus: UpdateBCereus(dt); break;
                case EliteKind.MutansGloton: UpdateMutans(dt); break;
                case EliteKind.Giardia: UpdateGiardia(dt); break;
                case EliteKind.Rotavirus: UpdateRotavirus(dt); break;
                case EliteKind.Entamoeba: UpdateAmoeba(dt); break;
                case EliteKind.Oxiuro: UpdateOxiuro(dt); break;
            }
        }

        private float AbilityDamageScale(DamageInfo info)
        {
            switch (kind)
            {
                case EliteKind.Giardia:
                    if (anchored) return info.kind == DamageKind.Melee ? 1f : 0.25f;   // el disco la protege
                    return fleeing ? 0.6f : 1f;
                case EliteKind.Rotavirus:
                    if (layer == 1) return rotStep == 2 ? 1.25f : 0.8f;   // en la pausa le entra más
                    return 1f;
                case EliteKind.Anisakis:
                    return step == 5 ? 1.5f : 1f;                         // aturdido tras fallar la mordida
                default:
                    return 1f;
            }
        }

        private bool AbilitySwallows(DamageInfo info)
        {
            if (kind != EliteKind.Entamoeba || !mouthOpen) return false;
            if (info.kind != DamageKind.Projectile || info.sourceTeam != Team.Player) return false;
            // Solo se traga lo que le llega de frente (del lado de la boca).
            float side = mouth != null ? Mathf.Sign(mouth.localPosition.x) : 1f;
            return Mathf.Sign(info.sourcePosition.x - transform.position.x) == side || Mathf.Abs(info.sourcePosition.x - transform.position.x) < 0.5f;
        }

        private void OnAbilityHit(DamageInfo info, HitResult result)
        {
            if (kind == EliteKind.Entamoeba && result.outcome == HitOutcome.Blocked)
            {
                swallowed++;
                if (visualRoot != null) visualRoot.localScale = visualBase * (1f + Mathf.Min(swallowed, 6) * 0.07f);
                ParticleFX.Play(ParticleFX.Kind.Sparkle, transform.position + Vector3.up * bodyCenterY, new Color(1f, 0.6f, 0.8f), 5);
                Sfx.EffectAt("Recoger_Vida", transform.position, 0.35f);
                if (swallowed == 1) GameplayEvents.RaiseMessage("¡Se tragó tu cápsula (fagocitosis)! No le dispares a la boca abierta.");
            }
            if (kind == EliteKind.Giardia && anchored && result.Landed && info.kind == DamageKind.Melee) Unanchor(true);
        }

        private void AbilityOnDied()
        {
            ModuleDied();
            switch (kind)
            {
                case EliteKind.Rotavirus:
                    // Al romperse el núcleo: ola de diarrea hacia ti.
                    if (PlayerAlive)
                    {
                        float dir = Mathf.Sign(player.Position.x - transform.position.x);
                        PushWave.Spawn(transform.position.x - dir * 1.5f, GroundY, dir, 8f, 1.5f, 5f, new Color(0.85f, 0.75f, 0.35f), 0.7f, 8f);
                        GameplayEvents.RaiseMessage("¡Ola de diarrea! Sin vellosidades no se absorbe el agua: por eso se toma suero oral.");
                    }
                    break;
            }
            AbilityCleanup();
        }

        private void AbilityCleanup()
        {
            ModuleCleanup();
            if (player != null && player.Health != null && module == null) player.Health.HealScale = 1f;
            if (bulge != null) Destroy(bulge.gameObject);
            bulge = null;
            if (trail != null) Destroy(trail.gameObject);
            trail = null;
            if (night != null) night.FadeOut();   // la noche se apaga sola, poco a poco
            night = null;
            foreach (GameObject go in owned) if (go != null) Destroy(go);
            owned.Clear();
        }

        // ================================================================ ANISAKIS

        private void UpdateAnisakis(float dt)
        {
            switch (step)
            {
                case 0:   // normal: su IA de siempre; cada rato se entierra
                    abilityTimer -= dt;
                    if (abilityTimer > 0f || !PlayerAlive || Mathf.Abs(player.Position.x - transform.position.x) > 14f) return;
                    if ((motor != null && !motor.IsGrounded) || (brain != null && brain.IsLatched)) return;
                    SetBrain(false);
                    health.Invulnerable = true;
                    step = 1; stepTime = 0f;
                    bulgeX = transform.position.x;
                    bulge = MakeBulge(new Color(0.85f, 0.45f, 0.5f));
                    Sfx.EffectAt("Lombriz_Retumbo", transform.position, 0.5f);
                    break;
                case 1:   // se hunde
                    if (visualRoot != null) visualRoot.localScale = new Vector3(visualBase.x, visualBase.y * Mathf.Max(0f, 1f - stepTime / 0.35f), visualBase.z);
                    if (stepTime >= 0.35f) { SetBodyVisible(false); step = 2; stepTime = 0f; }
                    break;
                case 2:   // viaja bajo el moco hacia ti
                    if (PlayerAlive) bulgeX = Mathf.MoveTowards(bulgeX, ClampLeash(player.Position.x), 7f * dt);
                    PlaceBulge(1f);
                    if (stepTime >= 1.6f) { step = 3; stepTime = 0f; }
                    break;
                case 3:   // aviso: el bulto tiembla
                    PlaceBulge(1.2f + Mathf.Sin(stepTime * 40f) * 0.15f);
                    if (stepTime >= 0.6f) EruptAnisakis();
                    break;
                case 4:   // brinco de salida (mordió): sigue normal
                    if (stepTime >= 0.5f) { SetBrain(true); step = 0; abilityTimer = Random.Range(5f, 7f); }
                    break;
                case 5:   // falló: aturdido un momento (ventana de castigo). No se encadena: luego espera 5-7 s.
                    if (stars != null) stars.localRotation = Quaternion.Euler(0f, 0f, stepTime * 360f);
                    if (stepTime >= StunTime)
                    {
                        if (stars != null) Destroy(stars.gameObject);
                        stars = null;
                        SetBrain(true);
                        step = 0;
                        abilityTimer = Random.Range(5f, 7f);
                    }
                    break;
            }
        }

        private void EruptAnisakis()
        {
            Vector2 at = new Vector2(bulgeX, GroundY + 0.05f);
            MoveTo(at);
            SetBodyVisible(true);
            if (visualRoot != null) visualRoot.localScale = visualBase;
            health.Invulnerable = false;
            bool bit = HurtPlayerAt(at + Vector2.up * 0.8f, 1.2f, 14f, 6f);
            if (motor != null) motor.SetVelocity(new Vector2(0f, bit ? 8f : 5f));
            ParticleFX.Play(ParticleFX.Kind.Burst, at, new Color(0.95f, 0.6f, 0.6f), 12);
            Sfx.EffectAt("Lombriz_Ruge", at, 0.45f);
            if (bulge != null) Destroy(bulge.gameObject);
            bulge = null;
            AllergenCloud cloud = AllergenCloud.Spawn(at + Vector2.up * 1.3f, 2.2f, 7f, counter);
            owned.Add(cloud.gameObject);
            stepTime = 0f;
            if (bit) { step = 4; return; }
            // Falló: se queda mareado (estrellitas) y le entra más daño.
            step = 5;
            stars = new GameObject("Mareo").transform;
            stars.SetParent(transform, false);
            stars.localPosition = new Vector3(0f, barTop + 0.25f, 0f);
            for (int i = 0; i < 3; i++)
                CodeSprites.Add(stars, CodeSprites.Circle, new Color(1f, 0.95f, 0.5f), 45, new Vector2(Mathf.Cos(i * 2.1f) * 0.45f, Mathf.Sin(i * 2.1f) * 0.18f), new Vector2(0.18f, 0.18f), "Estrella");
            SpeedBanner.Show("¡FALLÓ!", aura, 0.7f);
        }

        private Transform MakeBulge(Color color)
        {
            var go = new GameObject("Bulto");
            Color dark = Color.Lerp(color, Color.black, 0.5f);
            CodeSprites.Add(go.transform, CodeSprites.Circle, dark, 25, new Vector2(0f, 0f), new Vector2(1.6f, 0.75f), "Borde");
            CodeSprites.Add(go.transform, CodeSprites.Circle, color, 26, new Vector2(0f, 0.02f), new Vector2(1.45f, 0.62f), "Bulto");
            CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.35f), 27, new Vector2(-0.25f, 0.12f), new Vector2(0.4f, 0.14f), "Brillo");
            return go.transform;
        }

        private void PlaceBulge(float scale)
        {
            if (bulge == null) return;
            bulge.position = new Vector3(bulgeX, GroundY, 0f);
            bulge.localScale = new Vector3(scale, scale, 1f);
            if (Random.value < 0.25f) ParticleFX.Play(ParticleFX.Kind.Smoke, new Vector2(bulgeX, GroundY + 0.1f), new Color(0.8f, 0.6f, 0.6f), 1);
        }

        private float ClampLeash(float x) => HasLeash ? Mathf.Clamp(x, leashFrom + 1f, leashTo - 1f) : x;

        /// <summary>Nube de alérgenos (ronchas): te frena y te lastima poco a poco. El antihistamínico calma la reacción.</summary>
        private class AllergenCloud : MonoBehaviour, IDamageable
        {
            private float radius, life, tick;
            private MedicationData counter;
            private bool calmed;
            private SpriteRenderer glow;
            private readonly List<Transform> welts = new List<Transform>();
            private static bool explained;

            public Team Team => Team.Enemy;
            public bool IsAlive => !calmed && life > 0f;

            public static AllergenCloud Spawn(Vector2 at, float radius, float life, MedicationData counter)
            {
                var go = new GameObject("NubeAlergenos");
                go.transform.position = at;
                AllergenCloud c = go.AddComponent<AllergenCloud>();
                c.radius = radius;
                c.life = life;
                c.counter = counter;
                Hurtbox box = go.AddComponent<Hurtbox>();
                box.SetBox(Vector2.zero, new Vector2(radius * 2f, radius * 2f));
                c.glow = CodeSprites.Add(go.transform, CodeSprites.Glow, new Color(1f, 0.35f, 0.45f, 0.5f), 28, Vector2.zero, Vector2.one * radius * 2.4f, "Nube");
                for (int i = 0; i < 7; i++)
                {
                    var w = new GameObject("Roncha").transform;
                    w.SetParent(go.transform, false);
                    CodeSprites.Add(w, CodeSprites.Circle, new Color(0.85f, 0.15f, 0.25f, 0.85f), 29, Vector2.zero, new Vector2(0.34f, 0.26f), "Borde");
                    CodeSprites.Add(w, CodeSprites.Circle, new Color(1f, 0.55f, 0.6f, 0.9f), 30, Vector2.zero, new Vector2(0.24f, 0.18f), "Roncha");
                    c.welts.Add(w);
                }
                if (!explained)
                {
                    explained = true;
                    GameplayEvents.RaiseMessage("¡Alergia! La nube te frena. Dispárale ANTIHISTAMÍNICO para calmar la reacción.");
                }
                return c;
            }

            public HitResult ApplyDamage(DamageInfo info)
            {
                if (!calmed && info.sourceTeam == Team.Player && counter != null && info.medication == counter)
                {
                    calmed = true;
                    life = Mathf.Min(life, 1.2f);
                    ParticleFX.Play(ParticleFX.Kind.Sparkle, transform.position, new Color(0.6f, 0.85f, 1f), 14);
                    GameplayEvents.RaiseMessage("¡Reacción calmada!");
                }
                return HitResult.Ignored;   // las cápsulas la atraviesan
            }

            private void Update()
            {
                float dt = Time.deltaTime;
                life -= dt;
                if (life <= 0f) { Destroy(gameObject); return; }
                float t = Time.time;
                float fade = Mathf.Clamp01(life / 1.2f);
                if (glow != null)
                    glow.color = calmed ? new Color(0.55f, 0.8f, 1f, 0.35f * fade) : new Color(1f, 0.35f, 0.45f, (0.4f + Mathf.Sin(t * 5f) * 0.08f) * fade);
                for (int i = 0; i < welts.Count; i++)
                {
                    float a = t * 0.7f + i * 0.9f;
                    welts[i].localPosition = new Vector3(Mathf.Cos(a) * radius * 0.6f, Mathf.Sin(a * 1.3f) * radius * 0.45f, 0f);
                    welts[i].gameObject.SetActive(!calmed);
                }
                if (calmed) return;
                PlayerController p = PlayerController.Current;
                if (p == null || !p.Health.IsAlive) return;
                if (Vector2.Distance(p.Position + Vector2.up * 0.8f, transform.position) > radius) return;
                p.ApplySlow(0.55f, 0.25f);
                tick -= dt;
                if (tick > 0f) return;
                tick = 1f;
                DamageInfo hurt = DamageInfo.Create(3f, DamageKind.Environment, Team.Enemy, transform.position);
                hurt.blockable = false;
                hurt.knockback = 0f;
                p.Health.ApplyDamage(hurt);
            }
        }

        // ================================================================ B. CEREUS

        private void UpdateBCereus(float dt)
        {
            bool shelled = health.Shelled;
            if (shelled && !wasShelled)
            {
                SpeedBanner.Show("¡ESPORA!", aura, 0.8f);
                if (step == 0) { step = 1; GameplayEvents.RaiseMessage("Se encerró en una ESPORA para sobrevivir: espera a que despierte."); }
            }
            if (!shelled && wasShelled) Arcada("¡Su toxina provoca una ARCADA!");
            wasShelled = shelled;

            // También provoca arcadas mientras pelea (su toxina emética).
            arcadaTimer -= dt;
            if (arcadaTimer <= 0f && !shelled && PlayerAlive && Mathf.Abs(player.Position.x - transform.position.x) < 14f)
                Arcada(null);
        }

        private void Arcada(string message)
        {
            arcadaTimer = Random.Range(9f, 11f);
            if (!PlayerAlive) return;
            // El estómago regresa todo: la ola sale del lado de la salida (derecha) hacia atrás.
            float startX = HasLeash ? leashTo + 1f : player.Position.x + 12f;
            PushWave.Spawn(startX, GroundY, -1f, 9f, 1.6f, 6f, new Color(0.8f, 0.85f, 0.35f), 1f, 9f);
            SpeedBanner.Show("¡ARCADA!", new Color(0.85f, 0.9f, 0.4f), 1f);
            Sfx.Effect("Lombriz_Retumbo", 0.6f);
            if (!string.IsNullOrEmpty(message)) GameplayEvents.RaiseMessage(message + " Brinca la ola.");
        }

        // ================================================================ S. MUTANS GLOTÓN

        private void UpdateMutans(float dt)
        {
            // Placa pegajosa: mientras está, todo rebota.
            health.Shelled = plaque != null;
            if (plaque == null)
            {
                plaqueRegrow -= dt;
                if (plaqueRegrow <= 0f) GrowPlaque();
            }
            else plaque.localScale = Vector3.one * (1f + Mathf.Sin(age * 3f) * 0.04f);

            // Escupitajo de ácido láctico que deja caries.
            abilityTimer -= dt;
            if (abilityTimer > 0f || !PlayerAlive) return;
            float dx = player.Position.x - transform.position.x;
            if (Mathf.Abs(dx) > 13f) return;
            abilityTimer = Random.Range(3.5f, 5f);
            float time = Mathf.Clamp(Mathf.Abs(dx) / 7f, 0.6f, 1.4f);
            const float g = 14f;
            float vx = dx / time;
            float vy = (player.Position.y - transform.position.y - 0.6f + 0.5f * g * time * time) / time;
            EliteShot.Fire((Vector2)transform.position + Vector2.up * (bodyCenterY + 0.3f), new Vector2(vx, vy), 8f, AcidColor, g, 0.5f, land =>
            {
                FirePatch.Spawn(land, 1.6f, 5f, 6f, AcidColor);
            });
            Sfx.EffectAt("Virus_Poliovirus_Disparo", transform.position, 0.4f);
        }

        private void GrowPlaque()
        {
            if (plaque != null) return;
            health.Shelled = true;
            var go = new GameObject("PlacaPegajosa");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, bodyCenterY, 0f);
            plaque = go.transform;
            Color yellow = new Color(1f, 0.9f, 0.55f, 0.75f);
            CodeSprites.Add(plaque, CodeSprites.Circle, new Color(0.45f, 0.35f, 0.1f, 0.6f), 24, Vector2.zero, new Vector2(bodyWidth * 1.35f, bodyWidth * 1.25f), "Borde");
            CodeSprites.Add(plaque, CodeSprites.Circle, yellow, 25, Vector2.zero, new Vector2(bodyWidth * 1.25f, bodyWidth * 1.15f), "Placa");
            for (int i = 0; i < 5; i++)
                CodeSprites.Add(plaque, CodeSprites.Circle, new Color(1f, 1f, 0.85f, 0.8f), 26,
                    new Vector2(Mathf.Cos(i * 1.3f) * bodyWidth * 0.4f, Mathf.Sin(i * 2.1f) * bodyWidth * 0.35f), new Vector2(0.22f, 0.18f), "Grumo");
            var hookGo = new GameObject("GanchoPlaca");
            hookGo.transform.SetParent(plaque, false);
            hookGo.transform.localPosition = new Vector3(0f, bodyWidth * 0.55f + 0.3f, 0f);
            FlossHook hook = hookGo.AddComponent<FlossHook>();
            hook.Configure(0.7f, true, 3.5f);
            hook.Ripped += _ =>
            {
                Sfx.EffectAt("Placa_Rompe", transform.position, 0.8f);
                ParticleFX.Play(ParticleFX.Kind.Burst, transform.position + Vector3.up * bodyCenterY, new Color(1f, 0.9f, 0.55f), 14);
                GameplayEvents.RaiseMessage("¡Placa fuera! Ahora le entra todo... por un rato.");
                if (plaque != null) Destroy(plaque.gameObject);
                plaque = null;
                plaqueRegrow = 8f;
            };
        }

        // ================================================================ GIARDIA

        private void UpdateGiardia(float dt)
        {
            // Pegada a ti: te roba lo que absorbes (te cura la mitad).
            bool latched = brain != null && brain.enabled && brain.IsLatched;
            if (player != null) player.Health.HealScale = latched ? 0.5f : 1f;

            if (fleeing) { UpdateGiardiaFlee(dt); return; }
            if (health.Health01 <= 0.305f) { StartFlee(); return; }

            if (anchored)
            {
                anchorTime -= dt;
                health.Heal(health.Data.maxHealth * 0.03f * dt);   // absorbe nutrientes
                if (disc != null) disc.localScale = Vector3.one * (1f + Mathf.Sin(age * 8f) * 0.08f);
                if (anchorTime <= 0f) Unanchor(false);
                return;
            }
            abilityTimer -= dt;
            if (abilityTimer > 0f || latched || (motor != null && !motor.IsGrounded)) return;
            if (!PlayerAlive || Mathf.Abs(player.Position.x - transform.position.x) > 12f) return;
            Anchor();
        }

        private void Anchor()
        {
            anchored = true;
            anchorTime = 5f;
            SetBrain(false);
            var go = new GameObject("Disco");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            disc = go.transform;
            CodeSprites.Add(disc, CodeSprites.Glow, new Color(aura.r, aura.g, aura.b, 0.6f), 3, Vector2.zero, new Vector2(bodyWidth * 1.8f, 0.9f), "Brillo");
            CodeSprites.Add(disc, CodeSprites.Ring, Color.Lerp(aura, Color.white, 0.4f), 22, Vector2.zero, new Vector2(bodyWidth * 1.1f, 0.45f), "Disco");
            SpeedBanner.Show("¡DISCO!", aura, 0.8f);
            if (step == 0)
            {
                step = 1;
                GameplayEvents.RaiseMessage("¡Se ancló con su disco y absorbe nutrientes! Golpéala de cerca para despegarla.");
            }
        }

        private void Unanchor(bool knocked)
        {
            anchored = false;
            if (disc != null) Destroy(disc.gameObject);
            disc = null;
            abilityTimer = Random.Range(6f, 8f);
            SetBrain(true);
            if (knocked)
            {
                ParticleFX.Play(ParticleFX.Kind.Hit, transform.position + Vector3.up * bodyCenterY, aura, 10);
                SpeedBanner.Show("¡DESPEGADA!", aura, 0.7f);
            }
        }

        private void StartFlee()
        {
            if (anchored) Unanchor(false);
            fleeing = true;
            health.HealthFloor01 = 0f;
            SetBrain(false);
            var go = new GameObject("Quiste");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, bodyCenterY, 0f);
            disc = go.transform;
            CodeSprites.Add(disc, CodeSprites.Circle, new Color(0.35f, 0.3f, 0.15f, 0.7f), 24, Vector2.zero, Vector2.one * bodyWidth * 1.3f, "Borde");
            CodeSprites.Add(disc, CodeSprites.Circle, new Color(0.95f, 0.9f, 0.6f, 0.55f), 25, Vector2.zero, Vector2.one * bodyWidth * 1.2f, "Quiste");
            SpeedBanner.Show("¡SE ENQUISTA!", aura, 1f);
            GameplayEvents.RaiseMessage("¡Se enquista y huye hacia el intestino grueso! Acábala antes de que escape.");
        }

        private void UpdateGiardiaFlee(float dt)
        {
            float target = HasLeash ? leashTo : transform.position.x + 30f;
            Vector2 p = transform.position;
            p.x = Mathf.MoveTowards(p.x, target, 3.6f * dt);
            if (motor != null) motor.SetVelocity(new Vector2(3.6f, motor.Body.linearVelocity.y));
            else transform.position = p;
            if (disc != null) disc.localRotation = Quaternion.Euler(0f, 0f, age * 200f);
            if (transform.position.x < target - 0.2f) return;

            // Se escapó: siguió la infección. (La Giardia se multiplica por división binaria; el quiste no la reproduce,
            // solo la protege para salir y contagiar.)
            GameplayEvents.RaiseMessage("Escapó... y la infección siguió: las giardias se dividen en dos. Más adelante hay más.");
            if (spawnPrefab != null)
                for (int i = 0; i < 2; i++)
                {
                    EnemyHealth g = Instantiate(spawnPrefab, new Vector3(target + 4f + i * 1.5f, GroundY + 0.1f, 0f), Quaternion.identity);
                    if (spawnData != null) g.Configure(spawnData, health.Table);
                    EnemyBrain gb = g.GetComponent<EnemyBrain>();
                    if (gb != null && spawnData != null) gb.Configure(spawnData);
                }
            skipReward = true;
            if (player != null) player.Health.HealScale = 1f;
            gameObject.SetActive(false);
        }

        // ================================================================ ROTAVIRUS

        private void BuildLayers()
        {
            Color[] colors = { new Color(0.55f, 0.9f, 1f, 0.9f), new Color(0.95f, 0.75f, 0.3f, 0.9f), new Color(1f, 0.4f, 0.45f, 0.9f) };
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject("Capa" + (i + 1));
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, bodyCenterY, 0f);
                float size = bodyWidth * (1.55f - i * 0.22f);
                CodeSprites.Add(go.transform, CodeSprites.Ring, colors[i], 23 + i, Vector2.zero, Vector2.one * size, "Anillo");
                for (int k = 0; k < 6 - i; k++)
                {
                    float a = k / (float)(6 - i) * Mathf.PI * 2f;
                    SpriteRenderer spike = CodeSprites.Add(go.transform, CodeSprites.Square, colors[i], 23 + i,
                        new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * size * 0.52f, new Vector2(0.14f, 0.3f), "Espiga");
                    spike.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
                }
                layerRings.Add(go.transform);
            }
        }

        private void UpdateRotavirus(float dt)
        {
            for (int i = 0; i < layerRings.Count; i++)
                if (layerRings[i] != null) layerRings[i].localRotation = Quaternion.Euler(0f, 0f, age * (i % 2 == 0 ? -90f : 140f));

            float floor = layer == 0 ? 0.67f : layer == 1 ? 0.34f : 0f;
            if (layer < 2 && health.Health01 <= floor + 0.002f) BreakLayer();

            rotTime += dt;
            if (layer == 1) UpdateMiddleLayer(dt);
            else if (layer == 2) UpdateCore(dt);
        }

        /// <summary>Capa intermedia: GIRA (se acerca despacio) → RÁFAGA de espinas (dos tandas) → PAUSA (ventana).</summary>
        private void UpdateMiddleLayer(float dt)
        {
            Transform ring = layerRings.Count > 1 ? layerRings[1] : null;
            float vy = motor != null ? motor.Body.linearVelocity.y : 0f;
            switch (rotStep)
            {
                case 0:   // gira cada vez más rápido (aviso)
                    if (ring != null) ring.localScale = Vector3.one * (1f + Mathf.Sin(rotTime * 30f) * 0.05f);
                    if (PlayerAlive && motor != null)
                        motor.SetVelocity(new Vector2(Mathf.Sign(player.Position.x - transform.position.x) * 1.2f, vy));
                    if (rotTime >= SpinUp) { rotStep = 1; rotTime = 0f; volley = 0; }
                    break;
                case 1:   // ráfaga: dos tandas de 8 espinas
                    if (motor != null) motor.SetVelocity(new Vector2(0f, vy));
                    if (rotTime < volley * BurstGap) break;
                    Vector2 c = (Vector2)transform.position + Vector2.up * bodyCenterY;
                    for (int k = 0; k < 8; k++)
                    {
                        float a = (k + volley * 0.5f) / 8f * Mathf.PI * 2f;
                        EliteShot.Fire(c, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 6.5f, 7f, new Color(0.95f, 0.75f, 0.3f), 0f, 0.32f);
                    }
                    Sfx.EffectAt("Virus_Poliovirus_Disparo", c, 0.4f);
                    if (++volley >= 2) { rotStep = 2; rotTime = 0f; SpeedBanner.Show("¡AHORA!", new Color(0.95f, 0.75f, 0.3f), 0.6f); }
                    break;
                case 2:   // pausa: quieto y mareado, le entra más daño
                    if (motor != null) motor.SetVelocity(new Vector2(0f, vy));
                    if (ring != null) ring.localScale = Vector3.one * 0.92f;
                    if (rotTime >= CounterPause) { rotStep = 0; rotTime = 0f; if (ring != null) ring.localScale = Vector3.one; }
                    break;
            }
        }

        /// <summary>Núcleo: APUNTA (estela que marca hacia dónde y hasta dónde va) → EMBISTE → se RECUPERA.</summary>
        private void UpdateCore(float dt)
        {
            float vy = motor != null ? motor.Body.linearVelocity.y : 0f;
            Vector2 c = (Vector2)transform.position + Vector2.up * bodyCenterY;
            switch (rotStep)
            {
                case 0:   // apunta: la estela aparece en la dirección de la embestida
                    if (motor != null) motor.SetVelocity(new Vector2(0f, vy));
                    if (dashDir == 0f) dashDir = PlayerAlive && player.Position.x < transform.position.x ? -1f : 1f;
                    if (trail == null) trail = MakeTrail();
                    float length = DashSpeed * DashTime;
                    trail.transform.position = new Vector3(c.x + dashDir * length * 0.5f, transform.position.y + 0.25f, 0f);
                    trail.transform.localScale = new Vector3(length, 0.35f, 1f);
                    trail.color = new Color(1f, 0.4f, 0.45f, 0.25f + Mathf.Abs(Mathf.Sin(rotTime * 18f)) * 0.45f);
                    if (rotTime >= AimTime) { rotStep = 1; rotTime = 0f; Sfx.EffectAt("Jugador_Dash", c, 0.5f); }
                    break;
                case 1:   // embiste por donde marcó la estela
                    if (motor != null) motor.SetVelocity(new Vector2(dashDir * DashSpeed, vy));
                    HurtPlayerAt(c, 0.8f, 9f, 6f);
                    if (HasLeash && (transform.position.x <= leashFrom + 0.8f || transform.position.x >= leashTo - 0.8f)) rotTime = DashTime;
                    if (rotTime >= DashTime)
                    {
                        if (trail != null) Destroy(trail.gameObject);
                        trail = null;
                        rotStep = 2; rotTime = 0f;
                        dashDir = 0f;   // la siguiente vuelve a apuntar hacia ti
                    }
                    break;
                case 2:   // se recupera (quieto): momento para pegarle
                    if (motor != null) motor.SetVelocity(new Vector2(0f, vy));
                    if (rotTime >= Recover) { rotStep = 0; rotTime = 0f; }
                    break;
            }
        }

        private SpriteRenderer MakeTrail()
        {
            var go = new GameObject("Estela");
            SpriteRenderer r = CodeSprites.Add(go.transform, CodeSprites.Square, new Color(1f, 0.4f, 0.45f, 0.5f), 30, Vector2.zero, Vector2.one, "Estela");
            r.transform.localPosition = Vector3.zero;
            return r;
        }

        private void BreakLayer()
        {
            if (layer < layerRings.Count && layerRings[layer] != null)
            {
                ParticleFX.Play(ParticleFX.Kind.Burst, layerRings[layer].position, new Color(1f, 0.9f, 0.6f), 16);
                Destroy(layerRings[layer].gameObject);
            }
            layer++;
            Sfx.EffectAt("Placa_Rompe", transform.position, 0.7f);
            rotStep = 0;
            rotTime = 0f;
            dashDir = 0f;
            if (layer == 1)
            {
                health.HealthFloor01 = 0.34f;
                SetBrain(false);
                SpeedBanner.Show("CAPA 2", new Color(0.95f, 0.75f, 0.3f), 0.9f);
                GameplayEvents.RaiseMessage("¡Capa rota! Ahora gira y dispara espinas. Ataca en la pausa.");
            }
            else
            {
                health.HealthFloor01 = 0f;
                // Núcleo: más chico; embiste a toda velocidad, pero siempre avisa con su estela.
                if (visualRoot != null) { visualBase *= 0.78f; visualRoot.localScale = visualBase; }
                SetBrain(false);
                SpeedBanner.Show("¡NÚCLEO!", new Color(1f, 0.4f, 0.45f), 0.9f);
                GameplayEvents.RaiseMessage("¡Solo queda el núcleo! Su estela roja avisa hacia dónde se lanza.");
            }
        }

        // ================================================================ AMIBA

        private void UpdateAmoeba(float dt)
        {
            if (step == 9) return;   // ya se dividió
            if (health.Health01 <= 0.502f) { SplitAmoeba(); return; }

            abilityTimer -= dt;
            if (!mouthOpen)
            {
                if (abilityTimer > 0f || !PlayerAlive || Mathf.Abs(player.Position.x - transform.position.x) > 12f) return;
                OpenMouth();
                return;
            }
            if (mouth != null)
            {
                float side = Mathf.Sign(player != null ? player.Position.x - transform.position.x : 1f);
                mouth.localPosition = new Vector3(side * bodyWidth * 0.55f, bodyCenterY, 0f);
                mouth.localScale = Vector3.one * (1f + Mathf.Sin(age * 10f) * 0.1f);
            }
            if (abilityTimer <= 0f) CloseMouth();
        }

        private void OpenMouth()
        {
            mouthOpen = true;
            abilityTimer = 2.6f;
            SetBrain(false);
            var go = new GameObject("Boca");
            go.transform.SetParent(transform, false);
            mouth = go.transform;
            CodeSprites.Add(mouth, CodeSprites.Glow, new Color(1f, 0.45f, 0.7f, 0.7f), 26, Vector2.zero, new Vector2(1.4f, 1.8f), "Brillo");
            CodeSprites.Add(mouth, CodeSprites.Circle, new Color(0.35f, 0.05f, 0.2f, 0.95f), 27, Vector2.zero, new Vector2(0.6f, 0.95f), "Boca");
            SpeedBanner.Show("¡BOCA!", new Color(1f, 0.5f, 0.75f), 0.6f);
        }

        private void CloseMouth()
        {
            mouthOpen = false;
            if (mouth != null) Destroy(mouth.gameObject);
            mouth = null;
            abilityTimer = Random.Range(4.5f, 6f);
            if (visualRoot != null) visualRoot.localScale = visualBase;
            SetBrain(true);
            if (swallowed <= 0 || !PlayerAlive) { swallowed = 0; return; }
            // Escupe lo que se tragó, en abanico.
            int n = Mathf.Min(swallowed, 6);
            swallowed = 0;
            Vector2 from = (Vector2)transform.position + Vector2.up * (bodyCenterY + 0.2f);
            float dir = Mathf.Sign(player.Position.x - from.x);
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(20f, 65f, n == 1 ? 0.5f : i / (float)(n - 1)) * Mathf.Deg2Rad;
                EliteShot.Fire(from, new Vector2(Mathf.Cos(a) * dir, Mathf.Sin(a)) * 8.5f, 7f, new Color(1f, 0.55f, 0.75f), 12f, 0.42f);
            }
            Sfx.EffectAt("Virus_Poliovirus_Disparo", from, 0.5f);
        }

        private void SplitAmoeba()
        {
            if (mouthOpen) CloseMouth();
            step = 9;
            skipReward = true;
            SpeedBanner.Show("¡SE DIVIDE!", aura, 1f);
            GameplayEvents.RaiseMessage("¡Se dividió en dos! Una es rápida y la otra estira más el seudópodo.");
            Vector2 at = transform.position;
            ParticleFX.Play(ParticleFX.Kind.Burst, at + Vector2.up * bodyCenterY, aura, 18);
            EnemyData baseData = spawnData != null ? spawnData : health.Data;
            if (spawnPrefab != null && baseData != null)
            {
                for (int i = 0; i < 2; i++)
                {
                    EnemyData half = Instantiate(baseData);
                    half.maxHealth = Mathf.Max(10f, health.Data.maxHealth * 0.25f);
                    if (i == 0) { half.moveSpeed *= 1.6f; half.attackCooldown *= 0.7f; half.tint = new Color(1f, 0.85f, 0.5f); }
                    else { half.attackDistance *= 1.4f; half.aggroRange *= 1.3f; half.tint = new Color(0.8f, 0.6f, 1f); }
                    EnemyHealth h = Instantiate(spawnPrefab, new Vector3(at.x + (i == 0 ? -0.9f : 0.9f), at.y + 0.2f, 0f), Quaternion.identity);
                    h.Configure(half, health.Table);
                    EnemyBrain hb = h.GetComponent<EnemyBrain>();
                    if (hb != null) hb.Configure(half);
                    Transform v = h.transform.Find("Visual");
                    if (v != null) v.localScale *= 0.8f;
                    h.SetTint(half.tint, 0.45f);
                    halvesAlive++;
                    h.Died += OnHalfDied;
                }
            }
            health.Kill();
        }

        private void OnHalfDied(EnemyHealth half)
        {
            half.Died -= OnHalfDied;
            lastHalfPos = half.transform.position;
            if (--halvesAlive > 0) return;
            skipReward = false;
            GiveReward(lastHalfPos);
        }

        // ================================================================ OXIURO HEMBRA

        private void UpdateOxiuro(float dt)
        {
            if (night == null)
            {
                night = NightShade.Create();
                GameplayEvents.RaiseMessage("De noche la hembra sale a poner huevos (por eso da comezón). ¡Rómpelos!");
            }
            eggs.RemoveAll(e => e == null || !e.IsAlive);
            abilityTimer -= dt;
            if (abilityTimer > 0f || eggs.Count >= 6 || spawnPrefab == null) return;
            abilityTimer = Random.Range(5f, 6.5f);
            float back = brain != null && PlayerAlive ? -Mathf.Sign(player.Position.x - transform.position.x) : 1f;
            for (int i = 0; i < 3; i++)
            {
                float x = ClampLeash(transform.position.x + back * (1.2f + i * 1.1f));
                EnemyHealth egg = Instantiate(spawnPrefab, new Vector3(x, GroundY + 0.05f, 0f), Quaternion.identity);
                if (spawnData != null)
                {
                    egg.Configure(spawnData, health.Table);
                    EnemyBrain eb = egg.GetComponent<EnemyBrain>();
                    if (eb != null) eb.Configure(spawnData);
                }
                eggs.Add(egg);
                StickyPatch.Spawn(new Vector2(x, GroundY), egg);
            }
            Sfx.EffectAt("Recoger_Vida", transform.position, 0.3f);
        }

        /// <summary>Baba pegajosa bajo un huevo: te frena mientras el huevo exista.</summary>
        private class StickyPatch : MonoBehaviour
        {
            private EnemyHealth egg;
            private float life = 12f;

            public static void Spawn(Vector2 at, EnemyHealth egg)
            {
                var go = new GameObject("BabaPegajosa");
                go.transform.position = at;
                StickyPatch s = go.AddComponent<StickyPatch>();
                s.egg = egg;
                CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(0.95f, 0.95f, 0.8f, 0.55f), 4, new Vector2(0f, 0.04f), new Vector2(1.3f, 0.22f), "Baba");
            }

            private void Update()
            {
                life -= Time.deltaTime;
                if (life <= 0f || egg == null || !egg.IsAlive) { Destroy(gameObject); return; }
                PlayerController p = PlayerController.Current;
                if (p == null || !p.Health.IsAlive) return;
                Vector2 d = p.Position - (Vector2)transform.position;
                if (Mathf.Abs(d.x) < 0.75f && d.y > -0.2f && d.y < 0.6f) p.ApplySlow(0.45f, 0.2f);
            }
        }

        /// <summary>"Noche": oscurece la pantalla y deja una luz suave alrededor del caballero.</summary>
        private class NightShade : MonoBehaviour
        {
            private SpriteRenderer dark, lamp;
            private float alpha, target = 0.6f;

            public static NightShade Create()
            {
                var go = new GameObject("Noche");
                NightShade n = go.AddComponent<NightShade>();
                n.dark = CodeSprites.Add(go.transform, CodeSprites.Square, new Color(0.02f, 0.02f, 0.08f, 0f), 900, Vector2.zero, new Vector2(80f, 50f), "Oscuro");
                var lampGo = new GameObject("Luz");
                lampGo.transform.SetParent(go.transform, false);
                n.lamp = CodeSprites.Add(lampGo.transform, CodeSprites.Glow, new Color(1f, 0.95f, 0.75f, 0f), 901, Vector2.zero, new Vector2(7f, 7f), "Linterna");
                return n;
            }

            public void FadeOut() => target = 0f;

            private void LateUpdate()
            {
                alpha = Mathf.MoveTowards(alpha, target, Time.deltaTime * 0.8f);
                Camera cam = Camera.main;
                if (cam != null) dark.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
                PlayerController p = PlayerController.Current;
                if (p != null) lamp.transform.position = new Vector3(p.Position.x, p.Position.y + 1f, 0f);
                dark.color = new Color(0.02f, 0.02f, 0.08f, alpha);
                lamp.color = new Color(1f, 0.95f, 0.75f, alpha * 0.22f);
                if (target <= 0f && alpha <= 0.001f) Destroy(gameObject);
            }
        }
    }
}
