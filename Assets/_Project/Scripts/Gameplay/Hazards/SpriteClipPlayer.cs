using System;
using UnityEngine;

namespace HealingKnight.Gameplay.Hazards
{
    /// <summary>
    /// Reproduce una secuencia de sprites sobre un SpriteRenderer (impactos, charcos, ondas, advertencias).
    /// Avanza con Time.deltaTime, así que se detiene cuando el juego se pausa.
    /// </summary>
    public class SpriteClipPlayer : MonoBehaviour
    {
        private SpriteRenderer sr;
        private Sprite[] frames;
        private float fps = 12f;
        private bool loop, playing;
        private float time;
        private Action finished;

        public SpriteRenderer Renderer => sr;
        public int CurrentFrame { get; private set; }
        public bool IsPlaying => playing;

        public static SpriteClipPlayer Create(Transform parent, string objectName, int sortingOrder)
        {
            var go = new GameObject(objectName);
            if (parent != null) go.transform.SetParent(parent, false);
            var player = go.AddComponent<SpriteClipPlayer>();
            player.sr = go.AddComponent<SpriteRenderer>();
            player.sr.sortingOrder = sortingOrder;
            return player;
        }

        public void Play(Sprite[] clip, float framesPerSecond, bool loopClip, Action onFinished = null)
        {
            if (clip == null || clip.Length == 0) return;
            frames = clip;
            fps = Mathf.Max(0.1f, framesPerSecond);
            loop = loopClip;
            finished = onFinished;
            time = 0f;
            CurrentFrame = 0;
            playing = true;
            sr.sprite = frames[0];
        }

        public void Stop()
        {
            playing = false;
            finished = null;
        }

        private void Update()
        {
            if (!playing || frames == null) return;
            time += Time.deltaTime;
            int i = Mathf.FloorToInt(time * fps);
            if (loop)
            {
                i %= frames.Length;
            }
            else if (i >= frames.Length)
            {
                CurrentFrame = frames.Length - 1;
                sr.sprite = frames[CurrentFrame];
                playing = false;
                Action callback = finished;
                finished = null;
                callback?.Invoke();
                return;
            }
            CurrentFrame = i;
            sr.sprite = frames[i];
        }
    }
}
