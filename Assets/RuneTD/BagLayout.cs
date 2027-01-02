using System;
using System.Collections.Generic;

namespace RuneTD
{
    // Old saves can exceed capacity. Keep their overflow accessible until stowed.
    public sealed class BagLayout
    {
        public sealed class Entry
        {
            public Gear Item;
            public int Supply=-1, Cell;
            public int W => Item is TowerItem ? 2 : 1;
            public int H => Item is TowerItem ? 3 : 1;
            public int Page => Cell/Inventory.Capacity;
        }
        readonly Inventory bag;
        readonly HashSet<int> used=new HashSet<int>();
        public readonly List<Entry> Items=new List<Entry>();
        public int Pages {get;private set;}=1;

        public BagLayout(Inventory pack)
        {
            bag=pack;
            foreach (var t in bag.towers) if (t.kitSlot<=0) Items.Add(new Entry{Item=t});
            foreach (var r in bag.runes) if (string.IsNullOrEmpty(r.towerId)) Items.Add(new Entry{Item=r});
            if (bag.supplies!=null)
                for(int i=0;i<bag.supplies.Length;i++)
                    if (bag.supplies[i]>0) Items.Add(new Entry{Supply=i});
            Arrange(true);
            // If an automatic pickup would fragment a legal bag, compact it.
            if (Pages>1 && bag.FreeCells>=0) Arrange(false);
        }

        int Saved(Entry e) => e.Item==null ? bag.supplyCells[e.Supply] : e.Item.bagCell;
        void Set(Entry e,int value)
        {
            if (e.Item==null) bag.supplyCells[e.Supply]=value;
            else e.Item.bagCell=value;
        }

        void Arrange(bool remember)
        {
            used.Clear();
            Pages=1;
            foreach(var e in Items)
            {
                int cell=remember ? Saved(e)-1 : -1;
                e.Cell=-1;
                if ((uint)cell<Inventory.Capacity && Fits(e,cell)) Place(e,cell);
            }
            int next=0;
            foreach(var e in Items)
            {
                if (e.Cell>=0) continue;
                if (e.W==1 && next>0) next=0;
                while(!Fits(e,next)) next++;
                Place(e,next++);
            }
        }

        bool Fits(Entry e,int at)
        {
            if (at<0 || at%12+e.W>12 || at%72/12+e.H>6) return false;
            for(int j=0;j<e.H;j++)
                for(int i=0;i<e.W;i++)
                    if (used.Contains(at+j*12+i)) return false;
            return true;
        }

        void Place(Entry e,int at)
        {
            e.Cell=at;
            Pages=Math.Max(Pages,e.Page+1);
            for(int j=0;j<e.H;j++)
                for(int i=0;i<e.W;i++) used.Add(at+j*12+i);
        }

        public bool Move(Entry entry,int cell,Func<bool> save)
        {
            if (!Items.Contains(entry) || entry.Page!=0 || (uint)cell>=Inventory.Capacity) return false;
            int was=entry.Cell;
            for(int j=0;j<entry.H;j++)
                for(int i=0;i<entry.W;i++) used.Remove(was+j*12+i);
            bool fits=Fits(entry,cell);
            Place(entry,fits ? cell : was);
            if (!fits) return false;
            var old=Items.ConvertAll(Saved);
            foreach(var e in Items) Set(e,e.Page==0 ? e.Cell+1 : 0);
            bool ok=false;
            try { return ok=save(); }
            finally
            {
                if (!ok)
                {
                    for(int i=0;i<Items.Count;i++) Set(Items[i],old[i]);
                    Arrange(true);
                }
            }
        }
    }
}
