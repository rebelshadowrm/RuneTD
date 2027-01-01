using System;

namespace RuneTD
{
    public static class Defenses
    {
        // Inputs are ratings and damage per contact, before rounding.
        public static double Armoured(double amount,double armour)
        {
            if (amount<0 || armour<0) throw new ArgumentOutOfRangeException();
            return amount==0 ? 0 : amount*(1-Math.Min(.8,armour/(armour+2*amount)));
        }

        // Percentages use points. Pass the strongest active exposure, not their sum.
        public static double Effective(double raw,bool hit=true,double maximum=75,double exposure=0,
            double curse=0,double strip=0,double amplification=0,double penetration=0,bool belowZero=false)
        {
            if (exposure<0 || curse<0 || strip<0 || amplification<0 || penetration<0)
                throw new ArgumentOutOfRangeException();
            double value=raw-exposure-curse-strip;
            if (value<0) value*=1+amplification;
            value=Math.Max(-100,Math.Min(Math.Max(0,Math.Min(90,maximum)),value));
            if (!hit) return value;
            return belowZero ? Math.Max(-100,value-penetration) : value-Math.Min(Math.Max(0,value),penetration);
        }

        public static double Taken(double raw,Element type,double armour,double resistance,
            bool hit=true,double pen=0,double elementalArmour=0)
        {
            if (raw<0 || elementalArmour<0 || elementalArmour>1) throw new ArgumentOutOfRangeException();
            if (type==Element.Physical) return hit ? Armoured(raw,armour) : raw;
            if (type==Element.Mystic) raw*=.625;
            else if (hit && elementalArmour>0) raw=Armoured(raw,armour*elementalArmour);
            return raw*(1-Effective(resistance,hit,penetration:pen)/100);
        }

        public static int Round(double amount) => (int)Math.Floor(amount+.500000001);
        public static int AfterResistance(int amount,int resistance,int reduction=0,int penetration=0,bool hit=true) =>
            Round(amount*(1-Effective(resistance,hit,exposure:reduction,penetration:penetration)/100));

        public static int HitChanceBP(int evasion,int accuracy=100)
        {
            if (evasion<0 || accuracy<=0) throw new ArgumentOutOfRangeException();
            return Math.Max(2500,Round(10000.0*accuracy/(accuracy+(double)evasion)));
        }
    }

    // Local to one defender for the wave. No draws from the loot or tower RNG.
    public struct Avoidance
    {
        int entropy;
        int last, seeds, blocks;
        static int Roll(int key,int index)
        {
            unchecked
            {
                uint x=(uint)key+0x9e3779b9u*(uint)index;
                x=(x^(x>>16))*0x7feb352du;
                x=(x^(x>>15))*0x846ca68bu;
                return (int)((x^(x>>16))%10000);
            }
        }

        public bool Connect(int hitPoints,int tick,int key)
        {
            if (hitPoints<0 || hitPoints>10000 || tick<last) throw new ArgumentOutOfRangeException();
            if (seeds==0 || tick-last>=100) entropy=Roll(key,++seeds);
            last=tick;
            entropy+=hitPoints;
            if (entropy<10000) return false;
            entropy-=10000;
            return true;
        }

        public bool Block(int chance,int key) =>
            chance>0 && Roll(key^0x347919,++blocks)<100*Math.Min(50,chance);
    }

    public sealed partial class Defender
    {
        internal Avoidance avoidance;
        internal double remainder;
        internal int stripStacks, stripExpiry, nextStrip;
        public int Stripped(int tick) => tick<stripExpiry ? 20*stripStacks : 0;
        internal bool Strip(int tick)
        {
            if (tick<nextStrip) return false;
            stripStacks=tick>=stripExpiry ? 1 : Math.Min(4,stripStacks+1);
            nextStrip=tick+10;
            stripExpiry=tick+40;
            return true;
        }
    }
}
