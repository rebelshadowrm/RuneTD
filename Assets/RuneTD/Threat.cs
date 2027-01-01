using System;
using System.Collections.Generic;

namespace RuneTD
{
    public sealed partial class Defender
    {
        public bool Tank => Item.family==TowerBase.Vanguard;
        public bool Support => Item.family==TowerBase.Chime;
        public int ExtraHP, Debt;
        public int MaxHP => ExtraHP+Item.Base.health;
        public int HP, Ward, Taken, Aid, WaveTaken, WaveAid, TauntCooldown;
        public Defender Protector;
        public string LastHit;

        public void Restore()
        {
            HP=MaxHP;
            avoidance=default;
            remainder=0;
            stripStacks=stripExpiry=nextStrip=0;
            Debt=Ward=WaveTaken=WaveAid=Cooldown=Shots=WaveDamage=WaveKills=TauntCooldown=0;
            Protector=null;
            LastHit=null;
        }

        public int WaveCredit(int insight)
        {
            int total=WaveDamage+WaveTaken+WaveAid;
            return total*(1+insight)+2*(Tank ? WaveTaken : Support ? WaveAid : WaveDamage);
        }
    }

    public enum Attack { None, Slash, Spit }

    public sealed partial class Crawler
    {
        public int Number, Windup, Recovery, Attacks, ForceTime;
        public bool Hateful;
        public Attack Attack;
        public Defender Target, Second, Forced;
        readonly Dictionary<Defender,int> scores=new Dictionary<Defender,int>();
        public int Threat(Defender d) => d!=null && scores.TryGetValue(d,out int n) ? n : 0;
        public void AddThreat(Defender d, int amount)
        {
            if (d!=null && d.HP>0 && amount>0) scores[d]=Threat(d)+amount;
        }

        public bool Reaches(Defender d)
        {
            if (d==null || d.HP<=0 || Attack==Attack.None) return false;
            return Attack==Attack.Spit ? Position.Distance(d.Position)<=255+ExtraReach :
                d.Surface==Surface.Floor && Position.Distance(d.Position)<=157+ExtraReach;
        }

        public static int Pulse(float distance) => TowerCatalog.Action("Challenge").Threat(distance);

        // Rank the living list before checking reach. Forced focus temporarily wins
        // without overwriting organic threat. Equal scores keep the lower slot.
        public void Rank(MineDefense g, out Defender first, out Defender second)
        {
            first=ForceTime>0 && Forced!=null && Forced.HP>0 ? Forced : null;
            bool forced=first!=null;
            second=null;
            for(int i=0;i<Expedition.Capacity;i++)
            {
                var d=g.At(i);
                if (d==null || d.HP==0 || d==first || Threat(d)==0) continue;
                if (!forced && Threat(d)>Threat(first)) { second=first; first=d; }
                else if (Threat(d)>Threat(second)) second=d;
            }
        }
    }

    public sealed partial class MineDefense
    {
        public readonly bool Drill;
        public readonly List<string> Trace=new List<string>();
        public event Action<Crawler,Defender,int,bool> Impact;
        public int Pressure(Defender d)
        {
            int sum=0;
            foreach (var e in Enemies) sum+=e.Threat(d);
            return sum;
        }

        void Log(Crawler e,string note,string move=null) => Trace.Add($"{Clock/10f:0.0}s   #{e.Number} {move ?? e.MoveName}   {note}");
        string Name(Defender d) => d==null ? "none" : $"{Line.SlotOf(d.Item.id)+1} {d.Item.family}";

        public bool Taunt(Defender d)
        {
            if (Phase!=Phase.Fight || d==null || !d.Tank || d.HP==0 || d.TauntCooldown>0 ||
                Record(d.Item.id)!=d || Line.SlotOf(d.Item.id)<0) return false;
            bool success=false;
            foreach (var e in Enemies)
            {
                if (e.Position.Distance(d.Position)>220 || e.Health<=0) continue;
                e.Forced=d;
                e.ForceTime=19;
                success=true;
                Log(e,"Taunt by "+Name(d));
            }
            if (success) d.TauntCooldown=65;
            return success;
        }

        void Assist(Defender d,Keyword rule)
        {
            Defender ally=null;
            for(int i=0;i<Expedition.Capacity;i++)
            {
                var other=At(i);
                if (other==null || other==d || other.HP==0 || d.Position.Distance(other.Position)>rule.radius) continue;
                if (other.HP==other.MaxHP && other.Ward>0) continue;
                if (ally==null || other.MaxHP-other.HP>ally.MaxHP-ally.HP) ally=other;
            }
            if (ally==null) return;
            ApplyAid(d,ally,rule.amount+Mastery.Bonus(Gift.Salve,2),ally.Ward==0 ? rule.ward+(Mastery.Has(Discipline.Chorus) ? 5 : 0) : 0);
        }

        internal void Strike(Crawler e,Defender d,bool secondary)
        {
            if (d==null) return;
            if (!e.Reaches(d)) { Log(e,"Missed "+Name(d)); return; }
            int baseHit=e.Moves!=null ? e.Move.Power : Drill ? 12 : 10;
            int damage=(secondary ? (baseHit+1)/2 : baseHit)+e.ExtraDamage;
            var weapon=Stats(d.Item);
            var body=d.Item.Base;
            int key=((int)Mission*100+Wave)*10+Line.SlotOf(d.Item.id);
            if (!body.counterOnly && !d.avoidance.Connect(Defenses.HitChanceBP(weapon.Evasion),Clock,key))
            {
                Log(e,"Evaded by "+Name(d));
                return;
            }
            if (d.avoidance.Block(body.block,key))
            {
                Log(e,"Blocked by "+Name(d));
                return;
            }
            int absorbed=Math.Min(d.Ward,damage);
            d.Ward-=absorbed;
            if (absorbed>0)
            {
                d.Protector.WaveAid+=absorbed;
                d.Protector.Meter.absorbed+=absorbed;
            }
            int resistance=weapon.Resistance(e.Element)-(e.Element==Element.Mystic ? d.Stripped(Clock) : 0);
            double exact=Defenses.Taken(damage-absorbed,e.Element,weapon.Armor,resistance)+d.remainder;
            int net=Defenses.Round(exact);
            d.remainder=exact-net;
            if (e.Element==Element.Mystic && net>0)
            {
                if (d.Strip(Clock)) Log(e,$"{Name(d)} Mystic resistance −{d.Stripped(Clock)} for 4 s");
            }
            if (damage-absorbed!=net || absorbed>0)
                Log(e,$"{e.Element} {damage} to {Name(d)}   ·   ward {absorbed}   ·   after defense {net}");
            // Stack independent delays on the remaining fraction of the hit.
            int debt=net*(Builder==Builder.Hag ? 50+body.stagger/2 : body.stagger)/100;
            if (debt>0)
            {
                d.Debt+=debt;
                Repeat(new Echo { Source=d, Ally=d, Enemy=e, Debt=debt, Secondary=secondary, Move=e.MoveName });
            }
            Wound(e,d,net-debt,secondary,false);
            if (d.HP>0 && body.counterOnly && d.Cooldown==0 && e.Health>0 && d.Covers(e.Position,weapon))
            {
                d.Cooldown=weapon.Interval;
                Resolve(d,e,weapon);
            }
            if (d.HP>0 && net>0) RunPassives(d,Trigger.Hurt,e,net);
        }

        // A melee unit cannot follow threat onto a ridge. Preserve the full
        // threat table for telemetry and never promote rank three for a hateful.
        internal Defender ReachableFallback(Crawler enemy)
        {
            Defender best=null;
            for(int i=0;i<Expedition.Capacity;i++)
            {
                var d=At(i);
                if (enemy.Reaches(d) && enemy.Threat(d)>enemy.Threat(best)) best=d;
            }
            return best;
        }

        // A wind-up stops movement. Each enemy has a finite attack budget, so even
        // alternating taunts cannot strand it away from the objective.
        bool Attacking(Crawler e)
        {
            if (e.Attack==Attack.None) return false;
            if (e.ForceTime>0) e.ForceTime--;
            if (e.Windup>0)
            {
                if (--e.Windup==0)
                {
                    Strike(e,e.Target,false);
                    Strike(e,e.Second,true);
                    e.Recovery=20;
                }
                return true;
            }
            if (e.Attacks>=e.AttackLimit) return false;
            if (e.Recovery==1) e.ReadyMove();
            e.Rank(this,out var first,out var second);
            if (e.Attack==Attack.Slash && first!=null && first.Surface==Surface.Ridge)
            {
                first=ReachableFallback(e);
                second=null;
            }
            if (e.Target!=first)
            {
                Log(e,$"{Name(e.Target)} → {Name(first)}  {e.Threat(first)} threat");
                e.Target=first;
            }
            if (e.Recovery>0) { e.Recovery--; return false; }
            if (!e.Reaches(first)) return false;
            e.Windup=8;
            e.Attacks++;
            e.Second=e.Hateful && e.Reaches(second) ? second : null;
            string status=!e.Hateful ? "" : second==null ? " • no second" :
                e.Second==null ? $" • {Name(second)} out of reach" : $" + {Name(second)} ({e.Threat(second)})";
            Log(e,$"→ {Name(first)} ({e.Threat(first)})"+status);
            return true;
        }
    }
}
