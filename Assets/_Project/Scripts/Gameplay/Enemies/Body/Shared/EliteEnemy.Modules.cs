using System;
using HealingKnight.Core.Combat;
using HealingKnight.Gameplay.Movement;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// Élites con MÓDULO de habilidad (respiratorio, nervioso y circulatorio): en lugar de crecer el switch de
    /// EliteEnemy.Abilities.cs, cada uno trae su propio componente EliteAbility. EliteEnemy le sigue dando todo lo
    /// común (sello, aviso de NODO, música, premio, guardado) y le pasa el control de la habilidad.
    /// Aquí están los accesos internos que usan los módulos.
    /// </summary>
    public partial class EliteEnemy
    {
        private EliteAbility module;

        /// <summary>El módulo de habilidad (null en los élites del digestivo).</summary>
        public EliteAbility Module => module;
        public bool Announced => announced;

        internal float FloorY => floorY;
        internal float LeashFrom => leashFrom;
        internal float LeashTo => leashTo;
        internal bool HasLeashArea => HasLeash;
        internal float BodyCenterY => bodyCenterY;
        internal float BarTop => barTop;
        internal float BodyWidth => bodyWidth;
        internal Color AuraColor => aura;
        internal bool IsEngaged => engaged;
        internal EnemyBrain BrainRef => brain;
        internal CharacterMotor2D MotorRef => motor;
        internal Transform VisualRoot => visualRoot != null ? visualRoot : transform.Find("Visual");
        internal Vector3 VisualBaseScale => visualBase;

        /// <summary>Lo configura el editor al armar el prefab del élite.</summary>
        public void ConfigureReward(float heal, int bombs, string message)
        {
            rewardHeal = heal;
            rewardBombs = bombs;
            rewardMessage = message;
        }

        public void SetCounter(MedicationData medication) => counter = medication;

        /// <summary>Lo que suelta (viriones, refuerzos, crías): lo asigna el editor.</summary>
        public void SetSpawn(EnemyHealth prefab, EnemyData data)
        {
            spawnPrefab = prefab;
            spawnData = data;
        }

        internal EnemyHealth SpawnPrefab => spawnPrefab;
        internal EnemyData SpawnData => spawnData;

        /// <summary>Lo coloca SceneSetup: piso y zona del encuentro (el resto ya viene en el prefab).</summary>
        public void Place(float floor, float from, float to)
        {
            floorY = floor;
            leashFrom = from;
            leashTo = to;
        }

        /// <summary>Sin premio ni guardado al morir (solo para las pruebas automáticas).</summary>
        internal void SkipRewardForTests() => skipReward = true;

        internal void SetBrainActive(bool on) => SetBrain(on);
        internal void SetBodyShown(bool visible) => SetBodyVisible(visible);
        internal void Teleport(Vector2 p) => MoveTo(p);
        internal bool HurtPlayerCircle(Vector2 center, float radius, float damage, float knockback) => HurtPlayerAt(center, radius, damage, knockback);
        internal float ClampToArena(float x, float margin = 1f) => HasLeash ? Mathf.Clamp(x, leashFrom + margin, leashTo - margin) : x;

        /// <summary>Esconde o muestra el sello (aura, insignia y barra): los que se disfrazan o se esconden.</summary>
        internal void SetMarksVisible(bool visible)
        {
            if (marks != null && marks.gameObject.activeSelf != visible) marks.gameObject.SetActive(visible);
        }

        /// <summary>Presentación ahora (los que esperan a revelarse: el imitador, la Leishmania escondida).</summary>
        internal void AnnounceNow()
        {
            if (announced || !Alive) return;
            Announce();
        }

        private void FindModule()
        {
            if (module == null) module = GetComponent<EliteAbility>();
        }

        private bool ModuleHoldsIntro => module != null && module.HoldsIntro;

        private void ModuleIdle(float dt)
        {
            if (module != null && Alive) module.IdleTick(dt);
        }

        private bool ModuleStart()
        {
            FindModule();
            if (module == null) return false;
            visualRoot = motor != null && motor.Visual != null ? motor.Visual : transform.Find("Visual");
            if (visualRoot != null) visualBase = visualRoot.localScale;
            module.Bind(this);
            health.DamageScale = module.DamageScale;
            health.Swallows = module.Swallows;
            health.Hit += module.HandleHit;
            module.Begin();
            return true;
        }

        private bool ModuleUpdate(float dt)
        {
            if (module == null) return false;
            module.Tick(dt);
            return true;
        }

        private void ModuleDied()
        {
            if (module != null) module.Died();
        }

        private void ModuleCleanup()
        {
            if (module == null) return;
            if (health != null) health.Hit -= module.HandleHit;
            module.Cleanup();
        }
    }
}
