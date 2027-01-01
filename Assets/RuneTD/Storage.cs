using System;
using System.Collections.Generic;

namespace RuneTD
{
    public sealed partial class Mastery
    {
        public Inventory general=new Inventory(), sorted=new Inventory();
        public int[] vault=new int[5];
        public int crystals;

        public bool ValidStorage()
        {
            if (general==null || sorted==null || !general.IsValid() || !sorted.IsValid() ||
                vault==null || vault.Length!=5 || crystals<0 ||
                Array.Exists(vault,n=>n<0 || n>=1000000000)) return false;
            var ids=new HashSet<string>();
            foreach (var bag in new[]{pack,general,sorted})
            {
                foreach (var t in bag.towers) if (!ids.Add(t.id)) return false;
                foreach (var r in bag.runes) if (!ids.Add(r.id)) return false;
            }
            return true;
        }

        public Inventory OwnerOf(Gear item)
        {
            foreach (var bag in new[]{pack,general,sorted})
                if (item is TowerItem t ? bag.towers.Contains(t) : item is RuneItem r && bag.runes.Contains(r))
                    return bag;
            return null;
        }

        public string Store(Gear item,bool useGeneral,Func<bool> persist)
        {
            if (ticket.Active) return "Finish the expedition before moving equipment.";
            var src=OwnerOf(item);
            if (src==null) return "Item is no longer available.";
            var dest=src!=pack ? pack : useGeneral ? general : sorted;
            var tower=item as TowerItem;
            var rune=item as RuneItem;
            if (rune!=null && !string.IsNullOrEmpty(rune.towerId)) return "Move the tower with its sockets.";
            if (tower!=null && src==pack && !pack.towers.Exists(t=>t!=tower && t.Required<=Level))
                return "Keep one usable tower for the next contract.";
            int index=src.towers.IndexOf(tower);
            var original=new List<RuneItem>(src.runes);
            var attached=src.runes.FindAll(r=>tower!=null ? r.towerId==tower.id : r==rune);
            if (tower!=null) { src.towers.RemoveAt(index); dest.towers.Add(tower); }
            foreach (var r in attached) { src.runes.Remove(r); dest.runes.Add(r); }
            bool ok=false;
            try { ok=persist(); }
            finally
            {
                if (!ok)
                {
                    if (tower!=null) { dest.towers.Remove(tower); src.towers.Insert(index,tower); }
                    foreach (var r in attached) dest.runes.Remove(r);
                    src.runes.Clear();
                    src.runes.AddRange(original);
                }
            }
            return ok ? null : "Could not save. Item returned.";
        }

        public bool MoveStack(SupplyKind kind,bool deposit,Func<bool> persist)
        {
            if (ticket.Active || (uint)kind>=5) return false;
            var from=deposit ? stock : vault;
            var to=deposit ? vault : stock;
            int i=(int)kind, n=from[i];
            if (n==0 || n+to[i]>=1000000000) return false;
            from[i]=0;
            to[i]+=n;
            bool ok=false;
            try { return ok=persist(); }
            finally { if (!ok) { from[i]=n; to[i]-=n; } }
        }

        public bool Crack(Func<bool> persist)
        {
            if (ticket.Active || crystals<=0) return false;
            crystals--;
            stock[0]++;
            stock[1]++;
            bool ok=false;
            try { return ok=persist(); }
            finally { if (!ok) { crystals++; stock[0]--; stock[1]--; } }
        }
    }
}
