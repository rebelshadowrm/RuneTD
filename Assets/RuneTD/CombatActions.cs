using System;
using System.Collections.Generic;

namespace RuneTD
{
    public enum Element { Physical, Fire, Ice, Lightning, Mystic }

    public sealed partial class Crawler
    {
        public Habitat Habitat;
        public Element Element;
        public int Resistance(Element type) =>
            Habitat!=null && type!=Element.Physical && type==Habitat.Shot ? Habitat.Resistance : 0;
    }

    public static class Defenses
    {
        // Reductions affect uncapped resistance. Penetration belongs to one hit only.
        public static int AfterResistance(int amount,int resistance,int reduction=0,int penetration=0,bool hit=true)
        {
            int capped=Math.Min(75,resistance-reduction);
            int effective=Math.Max(-100,capped-(hit ? Math.Max(0,penetration) : 0));
            return (amount*(100-effective)+50)/100;
        }
    }

    public sealed class Flight
    {
        public Point Position;
        public Defender Source;
        public Crawler Target;
        public Weapon Shot;
        public int Bonus;
    }

    public sealed partial class MineDefense
    {
        public readonly List<Flight> Flights=new List<Flight>();

        internal Crawler Acquire(Point center,int radius,Target order,HashSet<Crawler> skip=null,Crawler except=null)
        {
            Crawler best=null;
            float score=float.MaxValue;
            foreach(var other in Enemies)
            {
                if (other.Health<=0 || other==except || skip!=null && skip.Contains(other)) continue;
                float distance=center.Distance(other.Position);
                if (distance>radius) continue;
                float value=order==Target.LowestHealth ? other.Health : order==Target.HighestHealth ? -other.Health :
                    order==Target.FurthestAlong ? -other.Progress : distance;
                if (value>=score) continue;
                best=other;
                score=value;
            }
            return best;
        }

        internal void Shoot(Defender d,Crawler target,Weapon shot)
        {
            if (shot.Speed==0) { Resolve(d,target,shot); return; }
            Flights.Add(new Flight { Position=d.Position,Source=d,Target=target,Shot=shot,Bonus=ShotBonus(d,shot) });
        }

        internal void AdvanceFlights()
        {
            for(int i=0;i<Flights.Count;)
            {
                var f=Flights[i];
                if (f.Target.Health<=0 || !Enemies.Contains(f.Target)) { Flights.RemoveAt(i); continue; }
                float distance=f.Position.Distance(f.Target.Position),step=f.Shot.Speed/10f;
                if (distance>step)
                {
                    f.Position=f.Position.Between(f.Target.Position,step/distance);
                    i++;
                    continue;
                }
                Flights.RemoveAt(i);
                ImpactShot(f.Source,f.Target,f.Shot,f.Bonus);
            }
        }

        public int Frequency(Keyword rule) => rule.Action==Payload.Threat && Mastery.Has(Discipline.Rally)
            ? Math.Max(1,rule.period/2) : rule.period;

        public IEnumerable<Keyword> Passives(TowerItem t)
        {
            foreach(var rule in t.Base.Effects) yield return rule;
            foreach(var link in TowerCatalog.Grants)
            {
                if (link.Effects.Length==0) continue;
                int count=link.Copies(t,Mastery,Chosen(t),Pack.Equipped(t.id,Socket.Type),
                    Pack.Equipped(t.id,Socket.Augment),Pack.Equipped(t.id,Socket.Modification));
                for(int n=0;n<count;n++)
                    foreach(var rule in link.Effects) yield return rule;
            }
        }

        internal void RunPassives(Defender d,Trigger when,Crawler trigger,int basis)
        {
            foreach(var rule in Passives(d.Item))
            {
                if (rule.When!=when || when==Trigger.Pulse && Clock%Frequency(rule)!=0) continue;
                if (rule.Action==Payload.Aid) { Assist(d,rule); continue; }
                Point center=when==Trigger.PrimaryDamage ? trigger.Position : d.Position;
                if (rule.Select==Target.All)
                {
                    foreach(var e in Enemies)
                    {
                        float distance=center.Distance(e.Position);
                        if (distance>rule.radius || e.Health<=0 || when==Trigger.PrimaryDamage && e==trigger) continue;
                        if (rule.Action==Payload.Threat)
                            e.AddThreat(d,rule.Threat(distance)*Stats(d.Item).Threat/100);
                        else Secondary(d,e,rule,basis);
                    }
                }
                else
                {
                    var target=rule.Select==Target.Attacker ? trigger :
                        Acquire(center,rule.radius,rule.Select,null,when==Trigger.PrimaryDamage ? trigger : null);
                    if (target!=null && center.Distance(target.Position)<=rule.radius) Secondary(d,target,rule,basis);
                }
            }
        }

        // Secondary payouts cannot dispatch another primary trigger.
        int Secondary(Defender d,Crawler target,Keyword rule,int basis,Delivery delivery=Delivery.Passive)
        {
            int hp=target.Health;
            if (hp<=0) return 0;
            int amount=rule.amount+rule.percent*basis/100;
            if (amount<=0 && basis<=0) return 0;
            Damage(d,target,Math.Max(1,amount),false,delivery);
            return hp-target.Health;
        }

        internal int Mitigate(Defender d,Element element,int damage)
        {
            var w=Stats(d.Item);
            return element==Element.Physical ? Math.Max(0,damage-w.Armor) :
                Defenses.AfterResistance(damage,w.Resistance(element));
        }
    }
}
