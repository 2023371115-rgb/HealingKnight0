using System;
using System.Collections.Generic;

namespace HealingKnight.Gameplay.Enemies.Rules
{
    /// <summary>
    /// FUSIÓN del VSR (R-05): células infectadas que se juntan en un SINCITIO con la vida de todas.
    ///  - Cada unidad empieza sola (su propio grupo).
    ///  - Fuse junta dos grupos: la vida se suma y desde ahí el daño le baja al grupo completo.
    ///  - Si el grupo recibe suficiente daño desde que se fusionó (SplitFraction de la vida que tenía al fusionarse),
    ///    se FRAGMENTA otra vez en unidades sueltas que se reparten la vida que quedaba.
    ///  - Un grupo sin vida muere con todas sus unidades.
    /// Lógica pura (sin Unity).
    /// </summary>
    public sealed class FusionPool
    {
        public sealed class Group
        {
            public int Id { get; internal set; }
            public List<int> Members { get; } = new List<int>();
            public float Hp { get; internal set; }
            public float MaxHp { get; internal set; }
            public float HpAtFusion { get; internal set; }
            public float DamageSinceFusion { get; internal set; }
            public int Size => Members.Count;
            public bool Alive => Hp > 0f;
        }

        private readonly Dictionary<int, Group> groups = new Dictionary<int, Group>();
        private readonly Dictionary<int, int> unitGroup = new Dictionary<int, int>();
        private readonly Dictionary<int, float> unitMax = new Dictionary<int, float>();
        private int nextUnit = 1, nextGroup = 1;

        /// <summary>Fracción de la vida al fusionarse que, como daño, lo vuelve a separar.</summary>
        public float SplitFraction { get; set; } = 0.35f;
        public int MaxGroupSize { get; set; } = 4;

        public event Action<Group> Fused;
        /// <summary>(grupo que se rompió, grupos nuevos de una unidad).</summary>
        public event Action<Group, List<Group>> Split;
        public event Action<Group> GroupDied;

        public IEnumerable<Group> Groups => groups.Values;

        public int AddUnit(float hp)
        {
            int id = nextUnit++;
            var g = new Group { Id = nextGroup++, Hp = Math.Max(1f, hp), MaxHp = Math.Max(1f, hp) };
            g.HpAtFusion = g.Hp;
            g.Members.Add(id);
            groups[g.Id] = g;
            unitGroup[id] = g.Id;
            unitMax[id] = g.MaxHp;
            return id;
        }

        public Group GroupOf(int unit) => unitGroup.TryGetValue(unit, out int gid) && groups.TryGetValue(gid, out Group g) ? g : null;

        public bool IsAlive(int unit)
        {
            Group g = GroupOf(unit);
            return g != null && g.Alive;
        }

        public bool CanFuse(int a, int b)
        {
            Group ga = GroupOf(a), gb = GroupOf(b);
            return ga != null && gb != null && ga != gb && ga.Alive && gb.Alive && ga.Size + gb.Size <= MaxGroupSize;
        }

        /// <summary>Junta los grupos de las dos unidades. Devuelve el grupo resultante (o null si no se puede).</summary>
        public Group Fuse(int a, int b)
        {
            if (!CanFuse(a, b)) return null;
            Group ga = GroupOf(a), gb = GroupOf(b);
            Group keep = ga.Size >= gb.Size ? ga : gb, gone = keep == ga ? gb : ga;
            foreach (int u in gone.Members) { keep.Members.Add(u); unitGroup[u] = keep.Id; }
            keep.Hp += gone.Hp;
            keep.MaxHp += gone.MaxHp;
            keep.HpAtFusion = keep.Hp;
            keep.DamageSinceFusion = 0f;
            groups.Remove(gone.Id);
            Fused?.Invoke(keep);
            return keep;
        }

        /// <summary>Daño a la unidad (o sea, a su grupo). Devuelve el daño aplicado.</summary>
        public float Damage(int unit, float amount)
        {
            Group g = GroupOf(unit);
            if (g == null || !g.Alive || amount <= 0f) return 0f;
            float dealt = Math.Min(amount, g.Hp);
            g.Hp -= dealt;
            g.DamageSinceFusion += dealt;
            if (g.Hp <= 0f)
            {
                g.Hp = 0f;
                GroupDied?.Invoke(g);
                return dealt;
            }
            if (g.Size > 1 && g.DamageSinceFusion >= SplitFraction * g.HpAtFusion) SplitGroup(g);
            return dealt;
        }

        /// <summary>Separa un grupo en unidades sueltas con la vida repartida.</summary>
        public List<Group> SplitGroup(Group g)
        {
            var result = new List<Group>();
            if (g == null || g.Size <= 1 || !g.Alive) return result;
            float each = g.Hp / g.Size;
            groups.Remove(g.Id);
            foreach (int u in g.Members)
            {
                float max = unitMax.TryGetValue(u, out float m) ? m : each;
                var single = new Group { Id = nextGroup++, Hp = Math.Max(1f, Math.Min(each, max)), MaxHp = max };
                single.HpAtFusion = single.Hp;
                single.Members.Add(u);
                groups[single.Id] = single;
                unitGroup[u] = single.Id;
                result.Add(single);
            }
            Split?.Invoke(g, result);
            return result;
        }

        public float TotalHp
        {
            get { float t = 0f; foreach (Group g in groups.Values) if (g.Alive) t += g.Hp; return t; }
        }

        public float TotalMax
        {
            get { float t = 0f; foreach (float m in unitMax.Values) t += m; return t; }
        }

        public int LargestGroupSize
        {
            get { int n = 0; foreach (Group g in groups.Values) if (g.Alive && g.Size > n) n = g.Size; return n; }
        }

        public bool AllDead
        {
            get { foreach (Group g in groups.Values) if (g.Alive) return false; return true; }
        }

        public void Clear()
        {
            groups.Clear();
            unitGroup.Clear();
            unitMax.Clear();
        }
    }
}
