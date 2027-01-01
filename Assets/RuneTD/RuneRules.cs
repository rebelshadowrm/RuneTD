using System;
using System.Collections.Generic;

namespace RuneTD
{
    public enum Operation
    {
        None, Splash, Burn, Arc, Expose, PowerAura, FlameAura, TempoAura, ShockAura,
        IntervalRate, FasterShots, HeavyHit
    }

    [Serializable]
    public sealed class RuneCatalog
    {
        public RuneRow[] runes;
    }

    [Serializable]
    public sealed class RuneRow
    {
        public Modifier[] modifiers;
        public string id, slot, element, tag, attack, guard, support, effect;
        public int amount, radius, duration, period, reach, faster, aura, slower;
    }

    // Resolve and validate the entire asset before exposing it to inventory or combat.
    public sealed class RuneRule
    {
        static Dictionary<RuneBase,RuneRule> active;
        public readonly Modifier[] Modifiers;
        public readonly Socket Slot;
        public readonly Tags Tags;
        public readonly string Element;
        public readonly Operation Attack, Guard, Support;
        public readonly int Amount, Radius, Duration, Period, Reach, Faster, Aura, Slower;

        static T Named<T>(string value) where T:struct
        {
            if (!Enum.TryParse(value,out T result) || Enum.GetName(typeof(T),result)!=value)
                throw new ArgumentException($"Unknown {typeof(T).Name} '{value}'");
            return result;
        }

        public static void Install(RuneCatalog catalog)
        {
            var next=new Dictionary<RuneBase,RuneRule>();
            if (catalog?.runes==null) throw new ArgumentException("Missing rune definitions");
            foreach(var row in catalog.runes)
            {
                if (row==null) throw new ArgumentException("Empty rune definition");
                next.Add(Named<RuneBase>(row.id),new RuneRule(row));
            }
            if (next.Count!=Enum.GetValues(typeof(RuneBase)).Length)
                throw new ArgumentException("Missing live rune");
            active=next;
        }

        public static RuneRule For(RuneBase id) => active[id];

        RuneRule(RuneRow row)
        {
            Modifiers=row.modifiers ?? Array.Empty<Modifier>();
            foreach(var entry in Modifiers) entry.Compile();
            Slot=Named<Socket>(row.slot);
            Tags=Tags.Weapon | Named<Tags>(row.tag);
            Element=row.element;
            Amount=row.amount;
            Radius=row.radius;
            Duration=row.duration;
            Period=row.period;
            Reach=row.reach;
            Faster=row.faster;
            Aura=row.aura;
            Slower=row.slower;
            if (Slot==Socket.Type)
            {
                Attack=Named<Operation>(row.attack);
                Guard=Named<Operation>(row.guard);
                Support=Named<Operation>(row.support);
                if (string.IsNullOrEmpty(Element) || !ValidHit(Attack) || !ValidHit(Guard) ||
                    (int)Support<(int)Operation.PowerAura || (int)Support>(int)Operation.ShockAura || Aura<1 || Aura>100 ||
                    Support==Operation.FlameAura && (Period<1 || Period>100) || !string.IsNullOrEmpty(row.effect))
                    throw new ArgumentException("Incomplete conversion for "+row.id);
            }
            else
            {
                Attack=Guard=Support=Named<Operation>(row.effect);
                bool valid=Slot==Socket.Augment ?
                    Attack==Operation.IntervalRate && Amount>=2 && Amount<=5 ||
                    Attack==Operation.FasterShots && Amount>0 && Amount<100 :
                    Attack==Operation.HeavyHit && Amount>0 && Amount<=300 && Slower>0 && Slower<=300;
                if (!valid) throw new ArgumentException("Invalid scaling for "+row.id);
            }
        }

        bool ValidHit(Operation op)
        {
            switch(op)
            {
                case Operation.Splash: return Radius>0 && Radius<=1000;
                case Operation.Arc: return Amount>0 && Amount<=8 &&
                    Reach>=0 && Reach<=500 && Faster>=0 && Faster<=10;
                case Operation.Burn: return Amount>0 && Amount<=200 && Period>0 && Duration>=Period &&
                    Duration<=300 && Duration%Period==0 && Radius>0 && Radius<=1000;
                case Operation.Expose: return Amount>0 && Amount<=100 && Duration>0 && Duration<=300;
                default: return false;
            }
        }

        public Operation On(TowerBase family) => family==TowerBase.Chime ? Support :
            family==TowerBase.Vanguard ? Guard : Attack;

        public string Describe(TowerBase family)
        {
            switch(On(family))
            {
                case Operation.Splash: return $"+{Radius/50f:0.##} m splash at half hit damage";
                case Operation.Burn: return $"{Amount}% hit per tick for {Duration/10f:0.#} s · spreads";
                case Operation.Arc: return $"+{Amount} arc per hit · +{Reach/50f:0.#} m · faster";
                case Operation.Expose: return $"+{Amount}% damage taken for {Duration/10f:0.#} s";
                case Operation.PowerAura: return $"Aura · allies deal {Aura}% more damage";
                case Operation.TempoAura: return $"Aura · allies attack {Aura}% faster";
                case Operation.ShockAura: return $"Aura · foes take {Aura}% more damage";
                case Operation.FlameAura: return $"Aura · {Aura} fire every {Period/10f:0.#} s";
                case Operation.FasterShots: return $"{Amount}% shorter shot interval";
                case Operation.IntervalRate: return $"{Amount}× periodic tick rate";
                case Operation.HeavyHit: return $"+{Amount}% hit · +{Slower}% shot interval";
                default: throw new InvalidOperationException();
            }
        }
    }
}
