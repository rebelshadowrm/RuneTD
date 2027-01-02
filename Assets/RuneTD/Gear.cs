using System;
using System.Collections.Generic;

namespace RuneTD
{
    public enum FrameKind { Standard, Repeater, Longbow }
    public enum Quality { Common, Magic, Rare }
    public enum Stat { Impact, Reach, Speed, Volley, Blast, Cinders, Armor, Arc, FireWard }

    [Serializable]
    public sealed class Affix
    {
        public Stat stat;
        public int tier, value;

        public string Description
        {
            get
            {
                switch(stat)
                {
                    case Stat.Impact: return "+"+value+" hit damage";
                    case Stat.Reach: return $"+{value/50f:0.00} m range";
                    case Stat.Speed: return $"-{value/10f:0.0} s shot interval";
                    case Stat.Volley: return "+"+value+" damage every fourth shot";
                    case Stat.Blast: return $"+{value/50f:0.00} m splash radius";
                    case Stat.Cinders: return "+"+value+" burn per tick for 3 s";
                    case Stat.Armor: return "+"+value+" tower health";
                    case Stat.FireWard: return "+"+value+"% fire resistance";
                    default: return "+"+value+" chain per contact";
                }
            }
        }
    }

    [Serializable]
    public abstract class Gear
    {
        public string id;
        public int itemLevel=1;
        public int refits;
        public int bagCell; // One-based, zero for automatic placement.
        internal Gear Copy() => (Gear)MemberwiseClone();
        public Affix[] rolls=Array.Empty<Affix>();
        public abstract Tags Tags {get;}
        public Quality Rarity => rolls.Length==0 ? Quality.Common : rolls.Length<3 ? Quality.Magic : Quality.Rare;
        public int Bonus(Stat stat)
        {
            foreach (var a in rolls) if (a.stat==stat) return a.value;
            return 0;
        }
    }

    public static class Forge
    {
        public const int Slots=4;

        sealed class Rule
        {
            public readonly int Weight, First, Last, Step, MaxTier;
            public readonly Tags Tags;
            public Rule(int weight,int first,int last,int step,Tags tags=Tags.Weapon,int maxTier=3)
            {
                Weight=weight;
                First=first;
                Last=last;
                Step=step;
                Tags=tags;
                MaxTier=maxTier;
            }
        }

        // Tier numbers increase in strength. Four universal rolls keep every pool viable.
        static readonly Rule[] Rules={
            new Rule(15,1,2,1), new Rule(12,8,16,8), new Rule(6,1,1,1,Tags.Weapon,2),
            new Rule(10,2,4,2), new Rule(9,20,35,15,Tags.Area), new Rule(7,1,1,1,Tags.Periodic),
            new Rule(15,8,14,6,Tags.Guard), new Rule(3,1,1,0,Tags.Elemental,1),
            new Rule(10,10,16,6,Tags.Guard|Tags.Elemental)
        };

        // Legacy tiers increase with item level. Keep the same numbering everywhere.
        public static string Detail(Affix roll)
        {
            var rule=Rules[(int)roll.stat];
            int lo=rule.First+(roll.tier-1)*rule.Step, hi=lo+rule.Last-rule.First;
            bool suffix=roll.stat==Stat.Speed || roll.stat==Stat.Reach || roll.stat==Stat.FireWard || roll.stat==Stat.Armor;
            Func<int,string> Unit=n=> roll.stat==Stat.Speed ? $"{n/10f:0.0} s" :
                roll.stat==Stat.Reach || roll.stat==Stat.Blast ? $"{n/50f:0.##} m" :
                roll.stat==Stat.FireWard ? n+"%" : n.ToString();
            string range=lo==hi ? "Fixed" : Unit(lo)+" – "+Unit(hi);
            return $"{(suffix ? "Suffix" : "Prefix")}   ·   T{roll.tier}   ·   {rule.Tags}   ·   {range}";
        }

        static int Ceiling(Gear item,Rule rule) => Math.Min(rule.MaxTier,item.itemLevel>=5 ? 3 : item.itemLevel>=3 ? 2 : 1);

        public static bool Valid(Gear item)
        {
            if (item.refits<0 || item.refits>=1000000000 || item.itemLevel<1 || item.rolls==null || item.rolls.Length>Slots) return false;
            var used=new HashSet<Stat>();
            foreach (var roll in item.rolls)
            {
                if (roll==null || (uint)roll.stat>=Rules.Length || !used.Add(roll.stat)) return false;
                var rule=Rules[(int)roll.stat];
                if ((item.Tags&rule.Tags)==0 || roll.tier<1 || roll.tier>Ceiling(item,rule)) return false;
                int added=(roll.tier-1)*rule.Step;
                if (roll.value<rule.First+added || roll.value>rule.Last+added) return false;
            }
            return true;
        }

        static bool Eligible(Gear item,int i) =>
            (item.Tags&Rules[i].Tags)!=0 && item.Bonus((Stat)i)==0;

        public static IEnumerable<string> Options(Gear item)
        {
            if (item.rolls.Length>=Slots) yield break;
            int total=0;
            for (int i=0;i<Rules.Length;i++) if (Eligible(item,i)) total+=Rules[i].Weight;
            for (int i=0;i<Rules.Length;i++)
            {
                if (!Eligible(item,i)) continue;
                var r=Rules[i];
                int cap=Ceiling(item,r);
                string tier=cap==1 ? "T1" : "T1–"+cap;
                yield return $"{(Stat)i}     ·     {tier}     ·     {100f*r.Weight/total:0.#}%";
            }
        }

        public static Affix Draw(Gear item,Random rng)
        {
            if (!Valid(item) || item.rolls.Length>=Slots) return null;
            int pick=-1, weight=0;
            for (int i=0;i<Rules.Length;i++)
            {
                var rule=Rules[i];
                if (!Eligible(item,i)) continue;
                weight+=rule.Weight;
                if (rng.Next(weight)<rule.Weight) pick=i;
            }
            if (pick<0) return null;
            var selected=Rules[pick];
            int tier=1, cap=Ceiling(item,selected);
            while (tier<cap && rng.Next(100)<38) tier++;
            int value=rng.Next(selected.First,selected.Last+1)+(tier-1)*selected.Step;
            return new Affix {stat=(Stat)pick,tier=tier,value=value};
        }

        public static void RollDrop(Gear item,int minimum=0)
        {
            if (item.rolls.Length!=0 || minimum<0 || minimum>Slots) throw new ArgumentException("Invalid drop");
            var rng=new Random(Convert.ToInt32(item.id.Substring(8,7),16));
            if (item is TowerItem t && t.family==TowerBase.Arrow && string.IsNullOrEmpty(t.baseKey) && t.itemLevel>=3)
                t.frame=(FrameKind)rng.Next(3);
            int chance=rng.Next(100);
            int count=Math.Max(minimum,chance<7 ? 3 : chance<20 ? 2 : chance<50 ? 1 : 0);
            for (int i=0;i<count;i++)
            {
                var affix=Draw(item,rng);
                Array.Resize(ref item.rolls,i+1);
                item.rolls[i]=affix;
            }
        }
    }
}
