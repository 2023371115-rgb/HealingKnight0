using HealingKnight.Gameplay.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace HealingKnight.EditorTools
{
    /// <summary>
    /// Animator del caballero con un BLEND TREE 2D (Freeform Cartesian) que mezcla sus poses según la velocidad
    /// ("Velocidad", horizontal) y la dirección vertical ("VelocidadY": subiendo o cayendo):
    ///   (0,0) Quieto · (correr,0) Caminar · (x,+6) Subir · (x,-6) Caer.
    /// Cada clip solo pone el peso de su pose en PlayerRigAnimator; el script dibuja la mezcla.
    /// </summary>
    public static class AnimationSetup
    {
        public const string Folder = DataSetup.DataFolder + "/Animacion";
        public const string ControllerPath = Folder + "/Caballero.controller";

        public static RuntimeAnimatorController KnightController(float runSpeed)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (existing != null) return existing;
            SetupUtils.EnsureFolder(Folder);

            AnimationClip idle = PoseClip("Caballero_Quieto", 1f, 0f, 0f, 0f);
            AnimationClip walk = PoseClip("Caballero_Caminar", 0f, 1f, 0f, 0f);
            AnimationClip rise = PoseClip("Caballero_Subir", 0f, 0f, 1f, 0f);
            AnimationClip fall = PoseClip("Caballero_Caer", 0f, 0f, 0f, 1f);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter(PlayerRigAnimator.SpeedParam, AnimatorControllerParameterType.Float);
            controller.AddParameter(PlayerRigAnimator.VerticalParam, AnimatorControllerParameterType.Float);

            AnimatorState state = controller.CreateBlendTreeInController("Movimiento", out BlendTree tree, 0);
            tree.name = "Movimiento (Blend Tree)";
            tree.blendType = BlendTreeType.FreeformCartesian2D;
            tree.blendParameter = PlayerRigAnimator.SpeedParam;
            tree.blendParameterY = PlayerRigAnimator.VerticalParam;
            tree.useAutomaticThresholds = false;
            float run = Mathf.Max(1f, runSpeed);
            tree.AddChild(idle, new Vector2(0f, 0f));
            tree.AddChild(walk, new Vector2(run, 0f));
            tree.AddChild(rise, new Vector2(0f, 6f));
            tree.AddChild(rise, new Vector2(run, 6f));
            tree.AddChild(fall, new Vector2(0f, -6f));
            tree.AddChild(fall, new Vector2(run, -6f));
            state.writeDefaultValues = true;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static AnimationClip PoseClip(string name, float idle, float walk, float rise, float fall)
        {
            string path = $"{Folder}/{name}.anim";
            var clip = new AnimationClip { name = name, frameRate = 30f };
            Set(clip, "pesoQuieto", idle);
            Set(clip, "pesoCaminar", walk);
            Set(clip, "pesoSubir", rise);
            Set(clip, "pesoCaer", fall);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static void Set(AnimationClip clip, string field, float value)
        {
            EditorCurveBinding binding = EditorCurveBinding.FloatCurve("", typeof(PlayerRigAnimator), field);
            AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0f, 1f, value));
        }
    }
}
