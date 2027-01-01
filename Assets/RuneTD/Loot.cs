using System;
using System.Collections.Generic;

namespace RuneTD
{
    public enum Find { Fireburst, Cannon, Ignite, Bounce, Chain, Cadence }

    // Roll per slain monster. Pending loot is never in the saved collection.
    public sealed class Loot
    {
        public readonly List<Find> Pending=new List<Find>();
        public int Rolls { get; private set; }
        public readonly List<Find> Guarantees=new List<Find>();
        readonly int seed;

        public Loot(string id,int expedition=0)
        {
            seed=Convert.ToInt32(id.Substring(0,7),16) ^ expedition;
        }

        public void Reset()
        {
            Pending.Clear();
            Guarantees.Clear();
            Rolls=0;
        }

        public void Roll(int wave,int monster,bool boss)
        {
            Rolls++;
            var dice=new Random(unchecked(seed+wave*4111+monster*7919));
            var pool=new List<Find>{Find.Fireburst};
            if (wave>=2) pool.Add(Find.Cannon);
            if (wave>=3) pool.Add(Find.Ignite);
            if (wave>=5) pool.Add(Find.Chain);
            if (wave>=5) pool.Add(Find.Bounce);
            if (wave>=9) pool.Add(Find.Cadence);
            if (dice.Next(1000)<(boss ? 400 : 32)) Pending.Add(pool[dice.Next(pool.Count)]);
        }

        static bool Tower(Find item) => item==Find.Cannon || item==Find.Bounce;
        static TowerBase Base(Find item) => item==Find.Cannon ? TowerBase.Cannon : TowerBase.Bounce;
        static RuneBase Rune(Find item) => item==Find.Fireburst ? RuneBase.Fireburst :
            item==Find.Chain ? RuneBase.Chain : item==Find.Ignite ? RuneBase.Ignite : RuneBase.Cadence;

        void Ensure(Inventory pack,Find item)
        {
            if (Pending.Contains(item)) return;
            if (Tower(item) ? pack.towers.Exists(t=>t.family==Base(item)) :
                pack.runes.Exists(r=>r.family==Rune(item))) return;
            Pending.Add(item);
            Guarantees.Add(item);
        }

        public string Bank(Inventory pack,int wave)
        {
            if (wave>=2) Ensure(pack,Find.Fireburst);
            if (wave>=3) Ensure(pack,Find.Cannon);
            if (wave>=4) Ensure(pack,Find.Ignite);
            if (wave>=6) Ensure(pack,Find.Bounce);
            if (wave>=7) Ensure(pack,Find.Chain);
            if (wave>=10) Ensure(pack,Find.Cadence);
            foreach (var item in Pending)
            {
                if (Tower(item)) pack.Add(Base(item));
                else pack.Add(Rune(item));
            }
            string result=string.Join("   ·   ",Pending);
            Pending.Clear();
            return result;
        }
    }
}
