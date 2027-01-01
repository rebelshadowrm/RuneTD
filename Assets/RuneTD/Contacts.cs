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

        Crawler Nearest(Crawler source, HashSet<Crawler> visited, int radius)
        {
            Crawler found=null;
            float best=radius;
            foreach (var other in Enemies)
            {
                if (other.Health<=0 || other==source || (visited!=null && visited.Contains(other))) continue;
                float distance=other.Position.Distance(source.Position);
                if (distance>best || (distance==best && found!=null)) continue;
                found=other;
                best=distance;
            }
            return found;
        }

        // Only primary contacts start chains. Each branch gets a fresh visited set.
        internal void Resolve(Defender d,Crawler first,Weapon weapon)
        {
            var visited=new HashSet<Crawler>();
            Crawler primary=first, previous=null;
            int bonus=++d.Shots%4==0 ? weapon.Fourth : 0;
            if (Builder==Builder.Fletch && d.Shots==1) bonus+=Mastery.Has(Discipline.FirstFlight) ? 19 : 4;
            for(int i=0;i<=weapon.Bounces && primary!=null;i++)
            {
                visited.Add(primary);
                Contacts.Add(new Contact(primary.Number,previous?.Number ?? 0,primary.Number,false));
                if (previous!=null) Jump?.Invoke(previous.Position,primary.Position,false);
                Damage(d,primary,weapon.Hit+bonus,i==0);
                if (primary.Health>0) ApplyPrimary(d,primary,weapon,weapon.Hit+bonus);
                if (weapon.Splash>0)
                    foreach (var other in Enemies)
                        if (other!=primary && primary.Position.Distance(other.Position)<=weapon.Splash)
                            Damage(d,other,Math.Max(1,weapon.Hit/2),false);

                if (weapon.Chains>0)
                {
                    var branch=new HashSet<Crawler>{primary};
                    var from=primary;
                    for (int j=0;j<weapon.Chains;j++)
                    {
                        var target=Nearest(from,branch,weapon.ArcRadius);
                        if (target==null) break;
                        branch.Add(target);
                        Contacts.Add(new Contact(primary.Number,from.Number,target.Number,true));
                        Jump?.Invoke(from.Position,target.Position,true);
                        int before=target.Health;
                        Damage(d,target,Math.Max(1,weapon.Hit/2),false);
                        RecordRune(d,weapon.Effect==Operation.Arc ? weapon.RuneId : null,target,"Arc",before-target.Health,
                            primary.Number,j+1);
                        from=target;
                    }
                }
                previous=primary;
                if (i<weapon.Bounces) primary=Nearest(previous,visited,160);
            }
        }
    }
}
