using System;

namespace RuneTD
{
    public enum SupplyKind { Ink, Pin, Seal, Crest, Scrap }

    public sealed partial class Mastery
    {
        public int[] stock=new int[5];
        public bool ValidStock() => stock!=null && stock.Length==5 && Array.TrueForAll(stock,n=>n>=0 && n<1000000000);
        public bool Workshop => Progress(Contract.Foundry)?.paid>0 || Progress(Contract.Foundry)?.runs>0;

        public string Supply(int wave)
        {
            if (wave==1)
            {
                for(int i=0;i<4;i++) stock[i]++;
                stock[4]+=2;
                return "Workbench unlocked   ·   1 Ink, Pin, Seal and Crest   ·   2 Scrap";
            }
            int index=(wave-2)%5;
            int quantity=index==4 ? 2 : 1;
            stock[index]+=quantity;
            return "+"+quantity+" "+(SupplyKind)index;
        }
    }

    public sealed partial class MineDefense
    {
        public static int Price(SupplyKind mat) => mat==SupplyKind.Scrap ? 2 : 1;
        public static SupplyKind NextStep(Gear item) => (SupplyKind)item.rolls.Length;

        public string CannotCraft(Gear item,SupplyKind mat)
        {
            if (Phase!=Phase.Plan || Drill || !Mastery.Workshop) return "Open the workbench during preparation.";
            if ((uint)mat>=5 || item==null || !(item is TowerItem t ? Pack.towers.Contains(t) : Pack.runes.Contains(item as RuneItem)))
                return "Choose an owned item.";
            if (mat==SupplyKind.Scrap && item.rolls.Length==0) return "There is no affix to repair.";
            if (mat!=SupplyKind.Scrap && NextStep(item)!=mat) return "Use the next material for this item.";
            if (Mastery.stock[(int)mat]<Price(mat)) return "Earn more "+mat+" at the Foundry.";
            return null;
        }

        public WorkOrder PreviewCraft(Gear item,SupplyKind mat)
        {
            if (CannotCraft(item,mat)!=null) return null;
            return new WorkOrder(this,item,mat);
        }

        public sealed class WorkOrder
        {
            readonly MineDefense run;
            readonly Affix[] original;
            readonly int revision,wave;
            public readonly Gear Item,Result;
            public readonly SupplyKind Cost;
            bool closed;

            internal WorkOrder(MineDefense run,Gear item,SupplyKind mat)
            {
                this.run=run;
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
                    run.CannotCraft(Item,Cost)!=null) return false;
                closed=true;
                var next=Roll();
                run.Mastery.stock[(int)Cost]-=Price(Cost);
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
                        run.Mastery.stock[(int)Cost]+=Price(Cost);
                        if (Cost==SupplyKind.Scrap) run.Mastery.stock[next.rolls.Length]--;
                        Item.rolls=original;
                        Item.refits=revision;
                    }
                    else if (Item is TowerItem t && run.Line.SlotOf(t.id)>=0)
                    {
                        var d=run.Record(t.id);
                        d.ExtraHP=run.ExtraHealth(t,run.Chosen(t));
                        d.Restore();
                    }
                }
            }
        }
    }
}
