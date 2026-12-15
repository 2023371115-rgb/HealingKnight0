using UnityEngine;
#if HK_CINEMACHINE
using Unity.Cinemachine;
#endif

namespace HealingKnight.EditorTools
{
    /// <summary>
    /// Cámara inteligente con Cinemachine (paquete com.unity.cinemachine) para los niveles a pie:
    ///  - Main Camera: CinemachineBrain (lo actualiza GameCamera a mano) + CinemachineImpulseSource (temblor).
    ///  - "Cámara Cinemachine": CinemachineCamera que sigue al "Objetivo de cámara" (Hard Lock),
    ///    CinemachineConfiner2D con los límites del nivel y CinemachineImpulseListener (recibe los temblores).
    /// GameCamera sigue decidiendo A DÓNDE mira (adelanto, altura, arenas); Cinemachine pone la cámara ahí,
    /// la encierra en el nivel y la sacude. Sin el paquete no se agrega nada y GameCamera trabaja sola.
    /// </summary>
    public static class CinemachineSetup
    {
        public static void Add(Camera cam, Rect levelBounds)
        {
#if HK_CINEMACHINE
            if (cam == null) return;
            var brain = cam.gameObject.AddComponent<CinemachineBrain>();
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);

            var source = cam.gameObject.AddComponent<CinemachineImpulseSource>();
            source.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            source.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            source.ImpulseDefinition.ImpulseDuration = 0.2f;
            source.DefaultVelocity = new Vector3(0f, -0.2f, 0f);

            var target = new GameObject("Objetivo de cámara");
            target.transform.position = cam.transform.position;

            // Límites: a lo largo, todo el nivel; abajo, el piso de la caída; arriba, mucho espacio (partes altas).
            var bounds = new GameObject("Límites de cámara (Confiner 2D)");
            bounds.layer = 2;   // Ignore Raycast
            var poly = bounds.AddComponent<PolygonCollider2D>();
            poly.isTrigger = true;
            float left = levelBounds.xMin - 2f, right = levelBounds.xMax + 2f;
            float bottom = levelBounds.yMin, top = levelBounds.yMax + 40f;
            poly.SetPath(0, new[] { new Vector2(left, bottom), new Vector2(right, bottom), new Vector2(right, top), new Vector2(left, top) });

            var vcamGo = new GameObject("Cámara Cinemachine");
            vcamGo.transform.position = cam.transform.position;
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Follow = target.transform;
            LensSettings lens = vcam.Lens;
            lens.OrthographicSize = cam.orthographicSize;
            lens.NearClipPlane = cam.nearClipPlane;
            lens.FarClipPlane = cam.farClipPlane;
            vcam.Lens = lens;
            vcamGo.AddComponent<CinemachineHardLockToTarget>();
            var confiner = vcamGo.AddComponent<CinemachineConfiner2D>();
            confiner.BoundingShape2D = poly;
            confiner.Damping = 0f;
            vcamGo.AddComponent<CinemachineImpulseListener>();
#endif
        }
    }
}
