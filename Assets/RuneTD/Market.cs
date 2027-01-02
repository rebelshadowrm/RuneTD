using System;
using System.Linq;

namespace RuneTD
{
    public enum Merchant { Cutter, Smith, Scribe, Gambler }

    public sealed partial class Mastery
    {
        public int tradeBalance, marketLevel, purchased;
        public int Coins => 20+tradeBalance;
        public const int ValleyCap=6;
        public static int Price(Gear item) => (item is TowerItem ? 5 : 3)+3*(int)item.Rarity;
        public static int Resale(Gear item) => 1+(int)item.Rarity;
        public bool Sold(int slot) => marketLevel==Level && (purchased & 1<<slot)!=0;
        public static int Cost(int slot,Gear item) => slot>=10 ? (slot==10 ? 6 : 4) : Price(item);

        // Five smith lots, five rune lots, and two sealed lots. Reopening never rerolls a lot.
        public Gear Offer(string character,int slot)
        {
            if ((uint)slot>=12) throw new ArgumentOutOfRangeException(nameof(slot));
            int seed=Level*17+slot;
            foreach(char c in character) seed=unchecked(seed*31+c);
            var rng=new Random(seed);
            var bytes=new byte[16];
            rng.NextBytes(bytes);
            string id=new Guid(bytes).ToString("N");
            int center=Math.Min(Level,ValleyCap);
            int level=Math.Min(ValleyCap,Math.Max(1,center+(slot<10 ? slot%5/2-1 : rng.Next(-1,2))));
            Gear gear;
            if (slot<5 || slot==10)
            {
                var bases=TowerCatalog.All.Where(b=>b.level<=level).OrderBy(b=>b.key,StringComparer.Ordinal).ToArray();
                if (slot==4) bases=bases.Where(b=>b.level==bases.Max(x=>x.level)).ToArray();
                var bp=bases[rng.Next(bases.Length)];
                var t=new TowerItem{id=id,baseKey=bp.key,family=bp.RoleFamily,itemLevel=level,kitSlot=-1};
                t.tree=TowerTree.Generate(t);
                gear=t;
            }
            else
            {
                int types=level<3 ? 4 : level<4 ? 6 : 7;
                var family=(RuneBase)(1+rng.Next(types));
                gear=new RuneItem{id=id,family=family,itemLevel=level,towerId=""};
            }
            Forge.RollDrop(gear,slot>=10 || slot%5==3 ? 1 : 0);
            return gear;
        }

        public string Buy(string character,int slot,Func<bool> save)
        {
            if (!rescued || ticket.Active || (uint)slot>=12 || Sold(slot)) return "Unavailable.";
            var item=Offer(character,slot);
            int cost=Cost(slot,item);
            if (Coins<cost) return "Not enough gold.";
            if (!pack.RoomFor(item)) return "Make room in your bag.";
            int prev=marketLevel,mask=purchased;
            if (marketLevel!=Level) { marketLevel=Level; purchased=0; }
            purchased|=1<<slot;
            tradeBalance-=cost;
            if (item is TowerItem tower) pack.towers.Add(tower);
            else pack.runes.Add((RuneItem)item);
            bool ok=false;
            try { ok=save(); }
            finally
            {
                if (!ok)
                {
                    marketLevel=prev;
                    purchased=mask;
                    tradeBalance+=cost;
                    if (item is TowerItem t) pack.towers.Remove(t);
                    else pack.runes.Remove((RuneItem)item);
                }
            }
            return ok ? null : "Purchase could not be saved.";
        }

        public string Sell(Builder who,Gear item,Func<bool> save)
        {
            if (!rescued || ticket.Active || OwnerOf(item)!=pack) return "Unavailable.";
            var t=item as TowerItem;
            var r=item as RuneItem;
            if (t!=null && (t.kitSlot>0 || pack.runes.Exists(x=>x.towerId==t.id)) ||
                r!=null && !string.IsNullOrEmpty(r.towerId)) return "Remove equipment and runes first.";
            if (t!=null && !pack.towers.Exists(x=>x!=t && CanUse(who,x))) return "Keep one usable tower.";
            int index=t!=null ? pack.towers.IndexOf(t) : pack.runes.IndexOf(r);
            if (t!=null) pack.towers.RemoveAt(index);
            else pack.runes.RemoveAt(index);
            tradeBalance+=Resale(item);
            bool ok=false;
            try { ok=save(); }
            finally
            {
                if (!ok)
                {
                    tradeBalance-=Resale(item);
                    if (t!=null) pack.towers.Insert(index,t);
                    else pack.runes.Insert(index,r);
                }
            }
            return ok ? null : "Sale could not be saved.";
        }
    }
}
