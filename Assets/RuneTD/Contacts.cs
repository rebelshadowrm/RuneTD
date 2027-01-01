using System;
using System.Collections.Generic;

namespace RuneTD
{
    public readonly struct Contact
    {
        public readonly int Root, From, Target;
        public readonly bool Chain;
        public Contact(int root, int from, int target, bool chain)
        {
            Root=root;
            From=from;
            Target=target;
            Chain=chain;
        }
    }

    public sealed partial class MineDefense
    {
        public readonly List<Contact> Contacts=new List<Contact>();
        public event Action<Point, Point, bool> Jump;

        int ShotBonus(Defender d,Weapon weapon)
        {
            int bonus=++d.Shots%4==0 ? weapon.Fourth : 0;
            if (Builder==Builder.Fletch && d.Shots==1) bonus+=Mastery.Has(Discipline.FirstFlight) ? 19 : 4;
            return bonus;
        }

        internal void Resolve(Defender d,Crawler first,Weapon weapon) =>
            ImpactShot(d,first,weapon,ShotBonus(d,weapon));

        // Only primary contacts start chains. Each branch gets a fresh visited set.
        internal void ImpactShot(Defender d,Crawler first,Weapon weapon,int bonus)
        {
            var visited=new HashSet<Crawler>();
            Crawler primary=first, previous=null;
            var chain=TowerCatalog.Action("Chain");
            var splash=TowerCatalog.Action("Splash");
            for(int i=0;i<=weapon.Bounces && primary!=null;i++)
            {
                visited.Add(primary);
                Contacts.Add(new Contact(primary.Number,previous?.Number ?? 0,primary.Number,false));
                if (previous!=null) Jump?.Invoke(previous.Position,primary.Position,false);
                int hp=primary.Health;
                Damage(d,primary,weapon.Hit+bonus,i==0 && weapon.Speed==0,i==0 ? Delivery.Hit : Delivery.Bounce);
                if (hp==primary.Health) break;
                RunPassives(d,Trigger.PrimaryDamage,primary,hp-primary.Health);
                if (primary.Health>0) ApplyPrimary(d,primary,weapon,weapon.Hit+bonus);
                if (weapon.Splash>0)
                    foreach (var other in Enemies)
                        if (other!=primary && primary.Position.Distance(other.Position)<=weapon.Splash)
                            Secondary(d,other,splash,weapon.Hit,Delivery.Splash);

                if (weapon.Chains>0)
                {
                    var branch=new HashSet<Crawler>{primary};
                    var from=primary;
                    for (int j=0;j<weapon.Chains;j++)
                    {
                        var target=Acquire(from.Position,weapon.ArcRadius,chain.Select,branch);
                        if (target==null) break;
                        branch.Add(target);
                        Contacts.Add(new Contact(primary.Number,from.Number,target.Number,true));
                        Jump?.Invoke(from.Position,target.Position,true);
                        int before=target.Health;
                        Secondary(d,target,chain,weapon.Hit,Delivery.Chain);
                        RecordRune(d,weapon.Effect==Operation.Arc ? weapon.RuneId : null,target,"Arc",before-target.Health,
                            primary.Number,j+1);
                        from=target;
                    }
                }
                previous=primary;
                if (i<weapon.Bounces) primary=Acquire(previous.Position,160,Target.Nearest,visited);
            }
        }
    }
}
