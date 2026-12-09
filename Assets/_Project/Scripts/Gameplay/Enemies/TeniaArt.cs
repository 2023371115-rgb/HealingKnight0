using System;
using System.Collections.Generic;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    public sealed class TeniaArt : ScriptableObject
    {
        [Serializable]
        private struct Sequence
        {
            public string id;
            public Sprite[] frames;
        }

        public RuntimeAnimatorController controller;
        [SerializeField] private Sequence[] sequences;
        private Dictionary<string, Sprite[]> clips;

        public Sprite Frame(string id, float progress, bool loop = true)
        {
            if (clips == null)
            {
                clips = new Dictionary<string, Sprite[]>();
                foreach (Sequence sequence in sequences) clips[sequence.id] = sequence.frames;
            }
            if (!clips.TryGetValue(id, out Sprite[] frames) || frames.Length == 0) return null;
            float t = loop ? Mathf.Repeat(progress, 1f) : Mathf.Clamp01(progress);
            return frames[Mathf.Min((int)(t * frames.Length), frames.Length - 1)];
        }
    }
}
