using System;
using System.Collections.Generic;

namespace RuneTD
{
    public sealed partial class Defender
    {
        public bool Tank => Item.family==TowerBase.Vanguard;
        public bool Support => Item.family==TowerBase.Chime;
        public int MaxHP => Tank ? 68 : Support ? 25 : 32;
        public int HP, Ward, Taken, Aid, WaveTaken, WaveAid, TauntCooldown;
        public Defender Protector;
        public string LastHit;

        public void Restore()
        {
            HP=MaxHP;
            Ward=WaveTaken=WaveAid=Cooldown=Shots=WaveDamage=WaveKills=TauntCooldown=0;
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
            return Attack==Attack.Spit ? Position.Distance(d.Position)<=255 :
                d.Surface==Surface.Floor && Position.Distance(d.Position)<=157;
        }

        public static int Pulse(float distance) => Math.Max(0, (int)Math.Ceiling((220-distance)/26));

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

        void Log(Crawler e,string note) => Trace.Add($"{Clock/10f:0.0}s   #{e.Number} {e.Attack}   {note}");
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

        void Assist(Defender d)
        {
            Defender ally=null;
            for(int i=0;i<Expedition.Capacity;i++)
            {
                var other=At(i);
                if (other==null || other==d || other.HP==0 || d.Position.Distance(other.Position)>240) continue;
                if (other.HP==other.MaxHP && other.Ward>0) continue;
                if (ally==null || other.MaxHP-other.HP>ally.MaxHP-ally.HP) ally=other;
            }
            if (ally==null) return;
            int healed=Math.Min(4,ally.MaxHP-ally.HP);
            ally.HP+=healed;
            d.WaveAid+=healed;
            if (ally.Ward==0)
            {
                ally.Ward=3;
                ally.Protector=d;
            }
            foreach (var enemy in Enemies)
                if (enemy.Position.Distance(ally.Position)<250) enemy.AddThreat(d,healed);
        }

        void Strike(Crawler e,Defender d,bool secondary)
        {
            if (d==null) return;
            if (!e.Reaches(d)) { Log(e,"Missed "+Name(d)); return; }
            int damage=secondary ? 6 : 10;
            int absorbed=Math.Min(d.Ward,damage);
            d.Ward-=absorbed;
            if (absorbed>0) d.Protector.WaveAid+=absorbed;
            int taken=Math.Min(d.HP,damage-absorbed);
            d.WaveTaken+=taken;
            d.HP-=taken;
            d.LastHit=$"#{e.Number} {e.Attack}"+(secondary ? " • hateful" : "")+$"  −{taken}";
            Log(e,(secondary ? "Hateful " : "")+Name(d)+$" −{taken} HP"+(d.HP==0 ? " destroyed" : ""));
            Impact?.Invoke(e,d,taken,secondary);
        }

        // A wind-up stops movement. Each enemy commits at most twice, so even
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
            if (e.Attacks>=2) return false;
            e.Rank(this,out var first,out var second);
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
