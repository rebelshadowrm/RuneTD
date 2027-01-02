using System;
using System.Collections.Generic;

namespace RuneTD
{
    public sealed partial class Mastery
    {
        public Inventory general=new Inventory(), sorted=new Inventory();
        public int[] vault=new int[5];
        public int crystals;

        public const int Slots=8, VaultLimit=5000;
        public TowerItem InSlot(int slot) => pack.towers.Find(t=>t.kitSlot==slot);

        public int EmptySlot()
        {
            for(int i=1;i<=Slots;i++) if (InSlot(i)==null) return i;
            return 0;
        }

        public Mastery() { BindBag(); }

        void BindBag()
        {
            if (pack==null) return;
            pack.supplies=stock;
            if (pack.supplyCells==null || pack.supplyCells.Length!=5) pack.supplyCells=new int[5];
        }

        public void PrepareKit(Builder role)
        {
            BindBag();
            foreach (var t in pack.towers)
            {
                if (!CanUse(role,t)) { t.kitSlot=-1; continue; }
                if (t.kitSlot!=0) continue;
                if (pack.towers.Exists(other=>other.kitSlot>0 && other.family==t.family))
                {
                    t.kitSlot=-1;
                    continue;
                }
                for(int i=1;i<=Slots;i++)
                    if (InSlot(i)==null) { t.kitSlot=i; break; }
                if (t.kitSlot==0) t.kitSlot=-1;
            }
        }

        public bool Equip(Builder role,TowerItem item,int slot,Func<bool> persist)
        {
            if (ticket.Active || !pack.towers.Contains(item) || slot<1 || slot>Slots || !CanUse(role,item)) return false;
            int prior=item.kitSlot;
            var other=InSlot(slot);
            if (other==item && !pack.RoomFor(item)) return false;
            item.kitSlot=other==item ? -1 : slot;
            if (other!=null && other!=item) other.kitSlot=prior>0 ? prior : -1;
            bool saved=false;
            try { return saved=persist(); }
            finally
            {
                if (!saved)
                {
                    item.kitSlot=prior;
                    if (other!=null) other.kitSlot=slot;
                }
            }
        }

        public bool ValidStorage()
        {
            BindBag();
            if (tradeBalance < -20 || marketLevel<0 || marketLevel>Level || (uint)purchased>=4096) return false;
            if (general==null || sorted==null || !general.IsValid() || !sorted.IsValid() ||
                vault==null || vault.Length!=5 || crystals<0 ||
                Array.Exists(vault,n=>n<0 || n>=1000000000)) return false;
            var ids=new HashSet<string>();
            var slots=new HashSet<int>();
            foreach (var bag in new[]{pack,general,sorted})
            {
                foreach (var t in bag.towers)
                    if (!ids.Add(t.id) || t.kitSlot < -1 || t.kitSlot>Slots ||
                        t.kitSlot>0 && (bag!=pack || !slots.Add(t.kitSlot))) return false;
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

        public string Store(Builder role,Gear item,bool useGeneral,Func<bool> persist)
        {
            if (ticket.Active) return "Finish the expedition before moving equipment.";
            var src=OwnerOf(item);
            if (src==null) return "Item is no longer available.";
            if (src!=pack && !pack.RoomFor(item)) return "Bag full. Store something first.";
            var dest=src!=pack ? pack : useGeneral ? general : sorted;
            var tower=item as TowerItem;
            var rune=item as RuneItem;
            if (rune!=null && !string.IsNullOrEmpty(rune.towerId)) return "Move the tower with its sockets.";
            if (tower!=null && src==pack && !pack.towers.Exists(t=>t!=tower && CanUse(role,t)))
                return "Keep one usable tower for the next chapter.";
            int index=src.towers.IndexOf(tower);
            var original=new List<RuneItem>(src.runes);
            var attached=src.runes.FindAll(r=>tower!=null ? r.towerId==tower.id : r==rune);
            int oldSlot=tower?.kitSlot ?? 0;
            if (tower!=null) { tower.kitSlot=-1; src.towers.RemoveAt(index); dest.towers.Add(tower); }
            foreach (var r in attached) { src.runes.Remove(r); dest.runes.Add(r); }
            bool ok=false;
            try { ok=persist(); }
            finally
            {
                if (!ok)
                {
                    if (tower!=null) { tower.kitSlot=oldSlot; dest.towers.Remove(tower); src.towers.Insert(index,tower); }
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
            if (deposit) n=Math.Min(n,VaultLimit-to[i]);
            else if (to[i]==0 && pack.FreeCells<1) return false;
            if (n<=0 || n+to[i]>=1000000000) return false;
            from[i]-=n;
            to[i]+=n;
            bool ok=false;
            try { return ok=persist(); }
            finally { if (!ok) { from[i]+=n; to[i]-=n; } }
        }

        public bool Crack(Func<bool> persist)
        {
            if (ticket.Active || crystals<=0 || pack.FreeCells<(stock[0]==0 ? 1 : 0)+(stock[1]==0 ? 1 : 0)) return false;
            crystals--;
            stock[0]++;
            stock[1]++;
            bool ok=false;
            try { return ok=persist(); }
            finally { if (!ok) { crystals++; stock[0]--; stock[1]--; } }
        }
    }
}
