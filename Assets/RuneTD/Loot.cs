using System;
using System.Collections.Generic;

namespace RuneTD
{
    public enum Find { Fireburst, Cannon, Ignite, Bounce, Chain, Cadence, Vanguard, Haste, Chime, Arrow, Payload, Shock }

    // Roll per slain monster. Pending loot is never in the saved collection.
    public sealed class Loot
    {
        // Unclaimed ordinary drops live only on this map. A guaranteed
        // reward goes to sorted storage when it cannot fit.
        public readonly List<Gear> Ground=new List<Gear>();
        public int SentToStash {get; private set;}

        public bool Take(Inventory pack,Gear item,Func<bool> save)
        {
            int index=Ground.IndexOf(item);
            if (index<0 || !pack.RoomFor(item)) return false;
            var t=item as TowerItem;
            if (t!=null) pack.towers.Add(t); else pack.runes.Add((RuneItem)item);
            bool ok=false;
            try { return ok=save(); }
            finally
            {
                if (ok) Ground.RemoveAt(index);
                else if (t!=null) pack.towers.Remove(t);
                else pack.runes.Remove((RuneItem)item);
            }
        }

        void Collect(Inventory pack,Gear item,bool protectedDrop)
        {
            if (owner==null || owner.pack!=pack || pack.FreeCells>=0) return;
            var t=item as TowerItem;
            if (t!=null) pack.towers.Remove(t); else pack.runes.Remove((RuneItem)item);
            if (!protectedDrop) { Ground.Add(item); return; }
            if (t!=null) owner.sorted.towers.Add(t); else owner.sorted.runes.Add((RuneItem)item);
            SentToStash++;
        }

        public readonly List<Find> Pending=new List<Find>();
        public int Rolls { get; private set; }
        public readonly List<Find> Guarantees=new List<Find>();
        readonly int seed;
        readonly Contract mission;
        readonly Mastery owner;
        bool AlreadyOwn(Inventory bag,Predicate<Inventory> has) => has(bag) ||
            owner!=null && (has(owner.general) || has(owner.sorted));

        public Loot(string id,int expedition=0,Contract contract=Contract.Rescue,Mastery owner=null)
        {
            this.owner=owner;
            mission=contract;
            seed=(int)contract*19861 ^ Convert.ToInt32(id.Substring(0,7),16) ^ expedition;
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
            if (mission!=Contract.Rescue)
            {
                pool.Add(Find.Vanguard);
                pool.Add(Find.Haste);
                if (wave>=2) pool.Add(Find.Shock);
            }
            if (mission>=Contract.Sluice)
            {
                pool.Add(Find.Chime);
                if (wave>=2) pool.Add(Find.Arrow);
                if (wave>=4) pool.Add(Find.Payload);
            }
            if (dice.Next(1000)<(boss ? 400 : 32)) Pending.Add(pool[dice.Next(pool.Count)]);
        }

        static bool Tower(Find item) => item==Find.Chime || item==Find.Arrow || item==Find.Vanguard || item==Find.Cannon || item==Find.Bounce;
        static TowerBase Base(Find item) => item==Find.Chime ? TowerBase.Chime :
            item==Find.Arrow ? TowerBase.Arrow : item==Find.Vanguard ? TowerBase.Vanguard : item==Find.Cannon ? TowerBase.Cannon : TowerBase.Bounce;
        static RuneBase Rune(Find item) => (RuneBase)Enum.Parse(typeof(RuneBase),item.ToString());

        void Ensure(Inventory pack,Find item)
        {
            if (Pending.Contains(item)) return;
            if (AlreadyOwn(pack,b=>Tower(item) ? b.towers.Exists(t=>t.family==Base(item) && (item!=Find.Arrow || t.itemLevel>=3)) :
                b.runes.Exists(r=>r.family==Rune(item)))) return;
            Pending.Add(item);
            Guarantees.Add(item);
        }

        public string Bank(Inventory pack,int wave)
        {
            if (mission!=Contract.Rescue)
            {
                Ensure(pack,Find.Vanguard);
                if (wave>=2) Ensure(pack,Find.Shock);
                if (wave>=3) Ensure(pack,Find.Haste);
                if (mission==Contract.Sluice)
                {
                    Ensure(pack,Find.Chime);
                    if (wave>=3) Ensure(pack,Find.Arrow);
                    if (wave>=5) Ensure(pack,Find.Payload);
                }
            }
            else Tutorial(pack,wave);
            bool rare=mission==Contract.Foundry && wave==3 &&
                !AlreadyOwn(pack,bag=>bag.towers.Exists(t=>t.family==TowerBase.Arrow && t.itemLevel>=4 && t.Rarity==Quality.Rare));
            if (rare && !Pending.Contains(Find.Arrow))
            {
                Pending.Add(Find.Arrow);
                Guarantees.Add(Find.Arrow);
            }
            SentToStash=0;
            var received=new List<string>();
            foreach (var item in Pending)
            {
                bool first=Tower(item) ? !pack.towers.Exists(t=>t.family==Base(item) && (item!=Find.Arrow || t.itemLevel>=3))
                    : !pack.runes.Exists(r=>r.family==Rune(item));
                bool prize=first || rare && item==Find.Arrow;
                int level=1+(int)mission;
                Gear drop=Tower(item) ? (Gear)pack.Add(Base(item),level) : pack.Add(Rune(item),level);
                // Keep the first Sluice spare and Foundry rare usable by every origin.
                if (item==Find.Arrow && (rare || mission==Contract.Sluice &&
                    !pack.towers.Exists(t=>t!=drop && t.family==TowerBase.Arrow && t.itemLevel>=3)))
                    ((TowerItem)drop).baseKey="Arrow";
                if (mission==Contract.Hoist && wave==2 && item==Find.Shock)
                    drop.rolls=new[]{new Affix {stat=Stat.FireWard,tier=1,value=16}};
                else if (mission>=Contract.Foundry)
                {
                    Forge.RollDrop(drop,rare && item==Find.Arrow ? 3 : 0);
                    if (item==Find.Arrow) rare=false;
                }
                else if (mission==Contract.Sluice && item!=Find.Payload)
                    Forge.RollDrop(drop,item==Find.Arrow ? 1 : 0);
                Collect(pack,drop,prize || wave==MineDefense.LastWave || mission==Contract.Rescue);
                if (!Ground.Contains(drop)) received.Add(item.ToString());
            }
            string result=string.Join("   ·   ",received);
            foreach(var b in TowerCatalog.All)
            {
                if (b.wave==0 || b.Mission!=mission || wave!=b.wave || AlreadyOwn(pack,bag=>bag.towers.Exists(t=>t.Name==b.key))) continue;
                var bonus=pack.AddBase(b.key,1+(int)mission);
                Forge.RollDrop(bonus);
                Collect(pack,bonus,true);
                result=b.key+(result.Length==0 ? "" : "   ·   "+result);
            }
            Pending.Clear();
            if (SentToStash>0) result+="   ·   "+SentToStash+" to stash";
            if (Ground.Count>0) result+="   ·   "+Ground.Count+" on ground";
            return result;
        }

        void Tutorial(Inventory pack,int wave)
        {
            if (wave>=2) Ensure(pack,Find.Fireburst);
            if (wave>=3) Ensure(pack,Find.Cannon);
            if (wave>=4) Ensure(pack,Find.Ignite);
            if (wave>=6) Ensure(pack,Find.Bounce);
            if (wave>=7) Ensure(pack,Find.Chain);
            if (wave>=10) Ensure(pack,Find.Cadence);
        }
    }
}
