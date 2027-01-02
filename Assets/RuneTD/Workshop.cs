using System;

namespace RuneTD
{
    public enum SupplyKind { Ink, Pin, Seal, Crest, Scrap }

    // Keep stock indices and old identifiers stable for existing inventories.
    public static class Inclusions
    {
        static readonly string[] names={"Seedstone","Twinshard","Crownstone","Starshard","Grit"};
        public static string Name(this SupplyKind supply) => names[(int)supply];
    }

    public sealed partial class Mastery
    {
        public int[] stock=new int[5];
        public bool ValidStock() => stock!=null && stock.Length==5 && Array.TrueForAll(stock,n=>n>=0 && n<1000000000);
        public bool Workshop => rescued || Progress(Contract.Foundry)?.paid>0 || Progress(Contract.Foundry)?.runs>0;

        public void GrantSupply(int i,int quantity)
        {
            if (stock[i]==0 && pack.FreeCells<1 && vault[i]<=VaultLimit-quantity) vault[i]+=quantity;
            else stock[i]+=quantity;
        }

        public string Supply(int wave)
        {
            if (wave==1)
            {
                for(int i=0;i<4;i++) GrantSupply(i,1);
                GrantSupply(4,2);
                return "Four inclusions   ·   +2 Grit";
            }
            int index=(wave-2)%5;
            int quantity=index==4 ? 2 : 1;
            GrantSupply(index,quantity);
            return "+"+quantity+" "+((SupplyKind)index).Name();
        }
    }

    public sealed partial class MineDefense
    {
        public bool InTown {get; private set;}
        public static MineDefense VisitTown(Builder builder,Mastery m)
        {
            if (!m.rescued || m.pack.towers.Count==0 || m.ticket.Active) return null;
            m.PrepareKit(builder);
            return new MineDefense(builder,m) { InTown=true };
        }

        public static int Price(SupplyKind mat) => mat==SupplyKind.Scrap ? 2 : 1;
        public static SupplyKind NextStep(Gear item) => (SupplyKind)item.rolls.Length;

        public bool Editable(TowerItem tower) => Phase==Phase.Plan ||
            Phase==Phase.Fight && (tower==null || tower.kitSlot<=0 && Line.SlotOf(tower.id)<0);

        public bool SocketChange(Inventory.Transfer move,Func<bool> save)
        {
            if (move==null || !Pack.runes.Contains(move.Rune) || !Editable(Pack.FindTower(move.From)) ||
                !Editable(Pack.FindTower(move.To)) || !move.Confirm(save)) return false;
            RefreshHealth();
            return true;
        }

        public string CannotCraft(Gear item,SupplyKind mat,bool stored=false)
        {
            if (Phase==Phase.Report || Drill || !Mastery.Workshop) return "Crafting is unavailable.";
            if (!Editable(item is RuneItem gem ? Pack.FindTower(gem.towerId) : item as TowerItem))
                return "Equipped towers and their sockets are locked during combat.";
            if (stored && (!InTown || Mastery.ticket.Active)) return "Storage is closed.";
            if ((uint)mat>=5 || item==null || !(item is TowerItem t ? Pack.towers.Contains(t) : Pack.runes.Contains(item as RuneItem)))
                return "Choose an owned item.";
            // Rarity is derived from affix count. Repairs cannot undo promotion
            // or restore a pristine base by peeling off one roll at a time.
            if (mat==SupplyKind.Scrap && Mastery.stock[3]==0 && Pack.FreeCells<1 && (stored || Mastery.stock[4]!=2))
                return "Make room for a Starshard.";
            if (mat==SupplyKind.Scrap && item.rolls.Length!=Forge.Slots)
                return "Repair only removes the fourth affix of a rare item.";
            if (mat!=SupplyKind.Scrap && NextStep(item)!=mat) return "Use the next material for this item.";
            if ((stored ? Mastery.vault : Mastery.stock)[(int)mat]<Price(mat)) return "Earn more "+mat.Name()+" at the Foundry.";
            return null;
        }

        public WorkOrder PreviewCraft(Gear item,SupplyKind mat,bool stored=false)
        {
            if (CannotCraft(item,mat,stored)!=null) return null;
            return new WorkOrder(this,item,mat,stored);
        }

        public sealed class WorkOrder
        {
            readonly MineDefense run;
            readonly Affix[] original;
            readonly int revision,wave;
            readonly bool stored;
            public readonly Gear Item,Result;
            public readonly SupplyKind Cost;
            bool closed;

            internal WorkOrder(MineDefense run,Gear item,SupplyKind mat,bool stored)
            {
                this.run=run;
                this.stored=stored;
                Item=item;
                original=item.rolls;
                revision=item.refits;
                wave=run.Wave;
                Cost=mat;
                Result=Roll();
            }

            Gear Roll()
            {
                var draft=Item.Copy();
                bool repair=Cost==SupplyKind.Scrap;
                int index=original.Length-(repair ? 1 : 0);
                Array.Resize(ref draft.rolls,index);
                int seed=Convert.ToInt32(Item.id.Substring(17,7),16)^unchecked((revision+1)*7919);
                var rng=new Random(seed);
                if (!repair)
                {
                    Affix next=Forge.Draw(draft,rng);
                    Array.Resize(ref draft.rolls,index+1);
                    draft.rolls[index]=next;
                }
                draft.refits++;
                return draft;
            }

            public void Cancel() => closed=true;
            public bool Confirm(Func<bool> persist)
            {
                if (closed || Result==null || run.Wave!=wave || Item.rolls!=original || Item.refits!=revision ||
                    run.CannotCraft(Item,Cost,stored)!=null) return false;
                closed=true;
                var next=Roll();
                var funds=stored ? run.Mastery.vault : run.Mastery.stock;
                funds[(int)Cost]-=Price(Cost);
                if (Cost==SupplyKind.Scrap) run.Mastery.stock[next.rolls.Length]++;
                Item.rolls=next.rolls;
                Item.refits=next.refits;
                bool saved=false;
                try
                {
                    saved=persist();
                    return saved;
                }
                finally
                {
                    if (!saved)
                    {
                        funds[(int)Cost]+=Price(Cost);
                        if (Cost==SupplyKind.Scrap) run.Mastery.stock[next.rolls.Length]--;
                        Item.rolls=original;
                        Item.refits=revision;
                    }
                    else run.RefreshHealth();
                }
            }
        }
    }
}
