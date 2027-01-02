using System;
using System.Collections.Generic;

namespace RuneTD
{
    // Serialized values are stable. New bases get new IDs even if the UI order changes.
    public enum TowerBase { Arrow = 1, Cannon = 2, Bounce = 3, Vanguard = 4, Chime = 5 }
    public enum Socket { Type, Augment, Modification }
    public enum RuneBase { Fireburst = 1, Ignite = 2, Chain = 3, Cadence = 4, Haste = 5, Payload = 6, Shock = 7 }

    [Serializable]
    public sealed class TowerItem : Gear
    {
        public TowerBase family;
        public FrameKind frame;
        public string baseKey="";
        public string Name => !string.IsNullOrEmpty(baseKey) ? baseKey :
            frame==FrameKind.Standard ? family.ToString() : frame.ToString();
        public Blueprint Base => TowerCatalog.Get(Name);
        public int Required => Base.level;
        public string Requirements => "Lv "+Required+
            (Base.command>0 ? "   "+Base.command+" Command" : "")+
            (Base.precision>0 ? "   "+Base.precision+" Precision" : "")+
            (Base.attunement>0 ? "   "+Base.attunement+" Attunement" : "");
        public int kitSlot; // 0 new, -1 reserve, 1..8 paper doll
        public TowerTree tree;
        public override Tags Tags => TowerTree.Family(family);
    }

    [Serializable]
    public sealed class RuneItem : Gear
    {
        public RuneBase family;
        public string towerId;
        public RuneRule Rule => RuneRule.For(family);
        public override Tags Tags => Rule.Tags;
        public Socket Slot => Rule.Slot;
    }

    [Serializable]
    public sealed class Inventory
    {
        public const int Columns=12,Rows=6,TowerWidth=2,TowerHeight=3;
        public const int Capacity=Columns*Rows;
        // Uniform upright frames pack into bands before single-cell runes.
        public static bool Fits(int towers,int runes,int width=Columns,int height=Rows,
            int towerWidth=TowerWidth,int towerHeight=TowerHeight) =>
            towers<=width/towerWidth*(height/towerHeight) && towers*towerWidth*towerHeight+runes<=width*height;
        public int LooseTowers => towers.FindAll(t=>t.kitSlot<=0).Count;
        public int LooseRunes => runes.FindAll(r=>string.IsNullOrEmpty(r.towerId)).Count;
        [NonSerialized] internal int[] supplies;
        public int[] supplyCells=new int[5];
        public int Stacks => supplies==null ? 0 : Array.FindAll(supplies,n=>n>0).Length;
        public int FreeCells => Capacity-LooseTowers*TowerWidth*TowerHeight-LooseRunes-Stacks;
        public bool RoomFor(Gear item) => Fits(LooseTowers+(item is TowerItem ? 1 : 0),LooseRunes+Stacks+(item is RuneItem ? 1 : 0));

        public List<TowerItem> towers = new List<TowerItem>();
        public List<RuneItem> runes = new List<RuneItem>();

        public TowerItem Add(TowerBase family, int itemLevel = 1)
        {
            if (itemLevel < 1 || !Enum.IsDefined(typeof(TowerBase), family))
                throw new ArgumentException("Invalid tower drop");
            var item = new TowerItem { id = Guid.NewGuid().ToString("N"), family = family, itemLevel = itemLevel };
            item.tree=TowerTree.Generate(item);
            towers.Add(item);
            return item;
        }

        public TowerItem AddBase(string key,int itemLevel)
        {
            var entry=TowerCatalog.Get(key);
            if (entry.level>itemLevel) throw new ArgumentException("Base level exceeds item level");
            var t=Add(entry.RoleFamily,itemLevel);
            t.baseKey=entry.key;
            return t;
        }

        public RuneItem Add(RuneBase family,int itemLevel=1)
        {
            if (itemLevel<1 || !Enum.IsDefined(typeof(RuneBase), family)) throw new ArgumentException("Invalid rune drop");
            var item = new RuneItem { id = Guid.NewGuid().ToString("N"), family = family, towerId = "", itemLevel=itemLevel };
            runes.Add(item);
            return item;
        }

        public TowerItem FindTower(string id) => towers.Find(t => t.id == id);
        public RuneItem Equipped(string towerId, Socket slot) => string.IsNullOrEmpty(towerId)
            ? null : runes.Find(r => r.towerId == towerId && r.Slot == slot);

        // Preview never moves an item. Discard the returned operation to cancel.
        public Transfer Preview(string runeId, string destination)
        {
            var rune = runes.Find(r => r.id == runeId);
            if (rune == null || destination == null || destination == rune.towerId ||
                (destination != "" && FindTower(destination) == null)) return null;
            return new Transfer(this, rune, destination);
        }

        public sealed class Transfer
        {
            readonly Inventory pack;
            public readonly RuneItem Rune, Displaced;
            public readonly string From, To;
            bool used;

            internal Transfer(Inventory owner, RuneItem rune, string destination)
            {
                pack = owner;
                Rune = rune;
                From = rune.towerId;
                To = destination;
                Displaced = pack.Equipped(To, rune.Slot);
            }

            public bool Confirm(Func<bool> persist=null)
            {
                if (used || Rune.towerId != From || !pack.runes.Contains(Rune) ||
                    (To != "" && pack.FindTower(To) == null) || pack.Equipped(To, Rune.Slot) != Displaced)
                    return false;
                bool releases=string.IsNullOrEmpty(To) || Displaced!=null;
                if (releases && !string.IsNullOrEmpty(From) && !pack.RoomFor(Rune)) return false;
                used = true;
                if (Displaced != null) Displaced.towerId = "";
                Rune.towerId = To;
                bool ok=false;
                try { return ok=persist==null || persist(); }
                finally
                {
                    if (!ok)
                    {
                        Rune.towerId=From;
                        if (Displaced!=null) Displaced.towerId=To;
                    }
                }
            }
        }

        public bool IsValid()
        {
            if (towers == null || runes == null) return false;
            var ids = new HashSet<string>();
            var sockets = new HashSet<(string, Socket)>();
            foreach (var t in towers)
                if (t == null || !Guid.TryParseExact(t.id, "N", out _) || !ids.Add(t.id) ||
                    t.itemLevel < 1 || !Enum.IsDefined(typeof(TowerBase), t.family) ||
                    !Enum.IsDefined(typeof(FrameKind),t.frame) || !TowerCatalog.Matches(t.Name,t.family) || t.Required>t.itemLevel ||
                    (t.frame!=FrameKind.Standard && t.family!=TowerBase.Arrow) || !Forge.Valid(t) ||
                    t.tree==null || !t.tree.Valid(t.Tags)) return false;
            foreach (var rune in runes)
            {
                if (rune == null || !Guid.TryParseExact(rune.id, "N", out _) || !ids.Add(rune.id) ||
                    !Enum.IsDefined(typeof(RuneBase), rune.family) || !Forge.Valid(rune)) return false;
                if (rune.towerId != "" && (FindTower(rune.towerId) == null ||
                    !sockets.Add((rune.towerId, rune.Slot)))) return false;
            }
            return true;
        }
    }

    // Lives for one map. Returning an item to the pack releases its slot but keeps its XP.
    public sealed class Deployment
    {
        readonly Inventory pack;
        readonly string[] active = new string[Expedition.Capacity];
        readonly Dictionary<string, int> experience = new Dictionary<string, int>();

        public Deployment(Inventory owner) { pack = owner; }
        public int SlotOf(string id) => string.IsNullOrEmpty(id) ? -1 : Array.IndexOf(active, id);
        public string At(int slot) => active[slot];
        public int XP(string id) => experience.TryGetValue(id, out int value) ? value : 0;

        internal void RestoreXP(string id,int xp) => experience[id]=xp;

        public bool Deploy(string id, int slot)
        {
            if (slot < 0 || slot >= active.Length || active[slot] != null ||
                pack.FindTower(id) == null || SlotOf(id) >= 0) return false;
            active[slot] = id;
            return true;
        }

        internal bool Replace(string outgoing,string incoming)
        {
            int slot=SlotOf(outgoing);
            if (slot<0 || SlotOf(incoming)>=0 || pack.FindTower(incoming)==null) return false;
            active[slot]=incoming;
            return true;
        }

        public bool Recall(string id)
        {
            int slot = SlotOf(id);
            if (slot < 0) return false;
            active[slot] = null;
            return true;
        }

        public void Credit(string id, int amount)
        {
            if (SlotOf(id) >= 0 && amount > 0) experience[id] = checked(XP(id) + amount);
        }
    }
}
