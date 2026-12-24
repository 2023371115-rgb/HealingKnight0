using System;
using System.Collections.Generic;

namespace HealingKnight.Gameplay.Enemies.Rules
{
    /// <summary>
    /// Efectos TEMPORALES sobre el jugador (HUD escondido, controles invertidos, vista roja...), cada uno con quién lo
    /// causó. Todos tienen duración: se acaban solos. Además se pueden quitar por fuente (murió el enemigo) o todos
    /// (Knight reaparece). Así nada se queda "pegado".
    /// Lógica pura (sin Unity).
    /// </summary>
    public sealed class AfflictionTimers<TKind> where TKind : struct, Enum
    {
        private struct Entry
        {
            public TKind Kind;
            public object Source;
            public float Left;
        }

        private readonly List<Entry> entries = new List<Entry>();
        private readonly List<TKind> ended = new List<TKind>();

        public event Action<TKind> Started;
        public event Action<TKind> Ended;

        public int Count => entries.Count;

        /// <summary>Aplica (o extiende) el efecto de esa fuente.</summary>
        public void Apply(TKind kind, float seconds, object source)
        {
            if (seconds <= 0f) return;
            bool wasActive = Active(kind);
            for (int i = 0; i < entries.Count; i++)
            {
                Entry e = entries[i];
                if (!e.Kind.Equals(kind) || !Equals(e.Source, source)) continue;
                e.Left = Math.Max(e.Left, seconds);
                entries[i] = e;
                return;
            }
            entries.Add(new Entry { Kind = kind, Source = source, Left = seconds });
            if (!wasActive) Started?.Invoke(kind);
        }

        public bool Active(TKind kind)
        {
            foreach (Entry e in entries) if (e.Kind.Equals(kind)) return true;
            return false;
        }

        public float Remaining(TKind kind)
        {
            float r = 0f;
            foreach (Entry e in entries) if (e.Kind.Equals(kind) && e.Left > r) r = e.Left;
            return r;
        }

        public void Tick(float dt)
        {
            if (dt <= 0f || entries.Count == 0) return;
            ended.Clear();
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                Entry e = entries[i];
                e.Left -= dt;
                if (e.Left > 0f) { entries[i] = e; continue; }
                entries.RemoveAt(i);
                if (!ended.Contains(e.Kind)) ended.Add(e.Kind);
            }
            RaiseEnded();
        }

        /// <summary>Quita todo lo que causó esa fuente (p. ej. el enemigo murió).</summary>
        public void Clear(object source)
        {
            ended.Clear();
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (!Equals(entries[i].Source, source)) continue;
                if (!ended.Contains(entries[i].Kind)) ended.Add(entries[i].Kind);
                entries.RemoveAt(i);
            }
            RaiseEnded();
        }

        /// <summary>Quita un efecto venga de quien venga (una intervención que lo corrige).</summary>
        public void Clear(TKind kind)
        {
            bool had = false;
            for (int i = entries.Count - 1; i >= 0; i--)
                if (entries[i].Kind.Equals(kind)) { entries.RemoveAt(i); had = true; }
            if (had) Ended?.Invoke(kind);
        }

        public void ClearAll()
        {
            ended.Clear();
            foreach (Entry e in entries) if (!ended.Contains(e.Kind)) ended.Add(e.Kind);
            entries.Clear();
            RaiseEnded();
        }

        private void RaiseEnded()
        {
            if (ended.Count == 0) return;
            TKind[] kinds = ended.ToArray();   // copia: quien escucha puede volver a aplicar o quitar efectos
            ended.Clear();
            foreach (TKind k in kinds) if (!Active(k)) Ended?.Invoke(k);
        }
    }
}
