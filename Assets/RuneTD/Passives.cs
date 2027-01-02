using System;
using System.Collections.Generic;

namespace RuneTD
{
    // The first twelve ids are the original save bits. Keep the remaining ids
    // stable too. Positions are in world units independent of the viewport.
    public enum Focus { Life, Armor, Damage, Range, Area, Periodic, Healing, Fire, Cold, Lightning, Mystic }

    public sealed class Passive
    {
        public readonly string Name, Effect;
        public readonly double X,Y;
        public readonly Focus Stat;
        public readonly int Amount, Region;
        public readonly bool Notable;
        public readonly List<int> Links=new List<int>();

        public Passive(int region,double angle,double radius,double offset,Focus stat,int amount,bool major,
            string name=null,string effect=null)
        {
            double a=angle*Math.PI/180;
            X=radius*Math.Cos(a)-offset*Math.Sin(a);
            Y=radius*Math.Sin(a)+offset*Math.Cos(a);
            Stat=stat;
            Amount=amount;
            Notable=major;
            Region=region;
            Name=name ?? Atlas.Labels[(int)stat];
            Effect=effect ?? Atlas.Describe(stat,amount);
        }
    }

    public static class Atlas
    {
        public static readonly string[] Labels={"Foundation","Plating","Impact","Sight","Blast","Afterglow",
            "Renewal","Embers","Rime","Storm","Veil"};
        static readonly string[] stats={"tower health","armor","hit damage","range","area radius","damage over time",
            "healing","fire resistance","cold resistance","lightning resistance","mystic resistance"};
        static readonly int[] small={8,15,12,4,8,15,15,3,3,3,2};
        static readonly Focus[][] themes={
            new[]{Focus.Life,Focus.Armor,Focus.Damage,Focus.Fire,Focus.Life,Focus.Cold,Focus.Armor,Focus.Healing},
            new[]{Focus.Damage,Focus.Range,Focus.Area,Focus.Lightning,Focus.Damage,Focus.Area,Focus.Life,Focus.Range},
            new[]{Focus.Periodic,Focus.Healing,Focus.Mystic,Focus.Periodic,Focus.Fire,Focus.Healing,Focus.Area,Focus.Life}
        };
        static readonly string[] ranks={"First","Deep","Ancient","Eternal","Sovereign"};
        public static readonly List<Passive> Nodes=new List<Passive>();
        public static string Describe(Focus f,int amount) =>
            (int)f>=(int)Focus.Fire ? $"+{amount}% {stats[(int)f]}" : $"{amount}% increased {stats[(int)f]}";
        static void Connect(int i,int j)
        {
            Nodes[i].Links.Add(j);
            Nodes[j].Links.Add(i);
        }

        static Atlas()
        {
            for(int i=0;i<12;i++)
            {
                int r=i/4, k=i%4;
                Nodes.Add(new Passive(r,120*r-90,k<2 ? 152 : 226,k%2==0 ? -46 : 46,
                    themes[r][k],0,k==3,Grid.Names[i],Grid.Effects[i]));
                for(int j=0;j<i;j++) if (Grid.Linked(i,j)) Connect(i,j);
            }
            // Two outward paths per origin lead to forks. Outer notables bridge sectors.
            for(int r=0;r<3;r++)
            for(int side=0;side<2;side++)
            for(int j=0;j<3;j++)
            {
                var stat=themes[r][side];
                int id=Nodes.Count;
                Nodes.Add(new Passive(r,r*120-90+(side==0 ? -1 : 1)*(16+j*7),298+j*76,0,
                    stat,small[(int)stat]*(j==2 ? 2 : 1),j==2));
                Connect(id,j==0 ? r*4+2+side : id-1);
            }
            int[] parents={14,17,20,23,26,29};
            for(int ring=0;ring<5;ring++)
            {
                int count=ring+2;
                var next=new int[3*count];
                for(int r=0;r<3;r++)
                for(int j=0;j<count;j++)
                {
                    double angle=r*120-150+(j+.5)*120/count;
                    int radius=647+ring*277;
                    var theme=themes[r];
                    var main=theme[(ring*3+j)%theme.Length];
                    var other=theme[(ring*3+j+2)%theme.Length];
                    int id=Nodes.Count;
                    for(int k=0;k<7;k++)
                    {
                        double a=k*Math.PI/3;
                        bool major=k==3;
                        var f=k>3 ? other : main;
                        int amount=small[(int)f]*(major ? 2 : 1);
                        Nodes.Add(new Passive(r,angle,k==6 ? radius : radius-93*Math.Cos(a),
                            k==6 ? 0 : 93*Math.Sin(a),f,amount,major,
                            major ? ranks[ring]+" "+Labels[(int)f] : null));
                        if (k>0 && k<6) Connect(id+k-1,id+k);
                    }
                    Connect(id+5,id);
                    Connect(id+6,id+1);
                    Connect(id+6,id+4);
                    int prev=parents.Length/3;
                    int parent=r*prev+(int)((j+.5)*prev/count);
                    Connect(parents[parent],id);
                    next[r*count+j]=id+3;
                }
                if (ring==1 || ring==4)
                    for(int i=0;i<next.Length;i++) Connect(next[i]-1,next[(i+1)%next.Length]+1);
                parents=next;
            }
        }
    }

    public sealed partial class Mastery
    {
        public int[] learned=Array.Empty<int>();
        public bool Knows(int id) => id<12 ? Has((Gift)id) : learned!=null && Array.IndexOf(learned,id)>=0;
        public bool Available(Builder role,int id)
        {
            if ((uint)id>=Atlas.Nodes.Count || Knows(id)) return false;
            if (id<12 && id/4==Guild.Region(role) && id%4<2) return true;
            foreach(int adjacent in Atlas.Nodes[id].Links) if (Knows(adjacent)) return true;
            return false;
        }

        public bool ValidPath(Builder role)
        {
            if ((passives & ~4095)!=0) return false;
            if (learned==null || learned.Length==0) return Grid.Connected(role,passives);
            var unique=new HashSet<int>();
            foreach(int i in learned) if (i<12 || i>=Atlas.Nodes.Count || !unique.Add(i)) return false;
            var seen=new HashSet<int>();
            var queue=new Queue<int>();
            int start=Guild.Region(role)*4;
            for(int i=start;i<start+2;i++) if (Knows(i)) queue.Enqueue(i);
            while(queue.Count>0)
            {
                int i=queue.Dequeue();
                if (!seen.Add(i)) continue;
                foreach(int j in Atlas.Nodes[i].Links) if (Knows(j)) queue.Enqueue(j);
            }
            return seen.Count==Spent;
        }

        public int Increase(Focus f)
        {
            int value=f==Focus.Periodic ? Bonus(Gift.Kindle,25) : f==Focus.Healing ? Bonus(Gift.Rhythm,25) : 0;
            if (learned!=null)
                foreach(int id in learned)
                {
                    var node=Atlas.Nodes[id];
                    if (node.Stat==f) value+=node.Amount;
                }
            return value;
        }
    }
}
