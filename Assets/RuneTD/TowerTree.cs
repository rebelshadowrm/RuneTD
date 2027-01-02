using System;
using System.Collections.Generic;

namespace RuneTD
{
    [Flags]
    public enum Tags { None=0, Weapon=1, Projectile=2, Area=4, Guard=8, Aid=16, Elemental=32, Periodic=64 }

    // Values are persisted. A wild draw can copy a node already on the same item.
    public enum Knack { Punch, Sights, Masonry, Spring, Shell, Flint, Skip, Spark, Bastion, Overdrive, Furnace, Volley, Bracing, Reinforce, Calibration, Rampart, VolleyFire, Scorch, BastionPlate, Overwatch, Fortitude, Precision, HeatSink }

    public sealed class Trait
    {
        public readonly string Name, Effect;
        public readonly Tags Tag;
        public readonly int Depth, Weight;

        public Trait(string name,string effect,Tags tag,int depth,int weight)
        {
            Name=name;
            Effect=effect;
            Tag=tag;
            Depth=depth;
            Weight=weight;
        }
    }

    [Serializable]
    public sealed class TowerTree
    {
        public static readonly Trait[] Pool={
            new Trait("Iron tip","+2 hit damage",Tags.Weapon,0,10),
            new Trait("Long sight","+0.5 m range",Tags.Projectile,0,9),
            new Trait("Masonry","+12 health",Tags.Guard,0,10),
            new Trait("Clockwork","Attack interval −0.1 s",Tags.Weapon,0,7),
            new Trait("Shrapnel","+1.4 m splash radius",Tags.Area,0,7),
            new Trait("Cinders","+1 burn per tick for 3 s",Tags.Elemental,0,6),
            new Trait("Ricochet","+1 primary bounce",Tags.Projectile,1,4),
            new Trait("Arc","+1 chain per contact",Tags.Elemental,1,4),
            new Trait("Buttress","+22 health",Tags.Guard,1,6),
            new Trait("Overdrive","Attack interval −0.2 s",Tags.Aid,1,5),
            new Trait("Furnace","+3 burn per tick for 3 s",Tags.Area,2,4),
            new Trait("Deadeye","+5 hit damage",Tags.Weapon,2,5),
            new Trait("Bracing","+8 health",Tags.Weapon,0,7),
            new Trait("Reinforce","18% increased health",Tags.Weapon,1,7),
            new Trait("Calibration","16% increased hit damage",Tags.Weapon,1,6),
            new Trait("Rampart","+3 armor",Tags.Guard,2,4),
            new Trait("Follow-up","+6 damage on every fourth attack",Tags.Weapon,2,6),
            new Trait("Scorch","+2 burn per tick for 3 s",Tags.Elemental,2,5),
            new Trait("Ironclad","+6 armor and 25% increased health",Tags.Guard,3,6),
            new Trait("Overwatch","20% increased range and +1 bounce",Tags.Projectile,3,5),
            new Trait("Fortitude","30% more health",Tags.Weapon,3,4),
            new Trait("Precision","30% more hit damage",Tags.Weapon,3,4),
            new Trait("Heat sink","+15% fire resistance and +4 armor",Tags.Weapon,3,3)
        };

        public Knack[] nodes;
        public int wild;
        public int[] links;
        public bool Wild(int i) => (wild&(1<<i))!=0;
        public Trait Info(int i) => Pool[(int)nodes[i]];

        public static Tags Family(TowerBase family)
        {
            switch(family)
            {
                case TowerBase.Arrow: return Tags.Weapon|Tags.Projectile;
                case TowerBase.Cannon: return Tags.Weapon|Tags.Area;
                case TowerBase.Bounce: return Tags.Weapon|Tags.Projectile|Tags.Elemental;
                case TowerBase.Vanguard: return Tags.Weapon|Tags.Guard;
                case TowerBase.Chime: return Tags.Weapon|Tags.Aid|Tags.Elemental;
                default: throw new ArgumentException("Unknown tower family");
            }
        }

        public int Rows => nodes.Length==6 ? 2 : 3;
        public int Budget => nodes.Length/Rows;
        const int Width=3, Depths=4;

        // Roll one wildcard per column. A wildcard can duplicate any talent.
        // Lower bands retain a small chance until the final capstone pool.
        public static int DrawWeight(Trait trait,int depth)
        {
            if (depth==Depths-1) return trait.Depth==depth ? trait.Weight : 0;
            if (trait.Depth==Depths-1) return 0;
            int distance=depth-trait.Depth;
            return distance< -1 ? 0 : trait.Weight*(distance==0 ? 12 : distance==1 ? 3 : 1);
        }

        public static TowerTree Generate(TowerItem item)
        {
            var rnd=new Random(Convert.ToInt32(item.id.Substring(0,7),16));
            var tree=new TowerTree { nodes=new Knack[Width*Depths], links=new int[Width*Depths] };
            var used=new HashSet<Knack>();
            for (int col=0;col<Depths;col++)
            {
                tree.wild|=1<<(col*Width+rnd.Next(Width));
                for(int row=0;row<Width;row++)
                {
                    int i=col*Width+row;
                    bool wild=tree.Wild(i);
                    int total=0, pick=-1;
                    for(int k=0;k<Pool.Length;k++)
                    {
                        var trait=Pool[k];
                        if (!wild && ((item.Tags&trait.Tag)==0 || used.Contains((Knack)k))) continue;
                        int w=DrawWeight(trait,col);
                        if (w==0) continue;
                        total+=w;
                        if (rnd.Next(total)<w) pick=k;
                    }
                    if (pick<0) throw new InvalidOperationException("No eligible tower talent");
                    tree.nodes[i]=(Knack)pick;
                    if (!wild) used.Add(tree.nodes[i]);
                    if (col==0) continue;
                    int previous=i-Width;
                    tree.links[i]=1<<previous;
                    int delta=row==0 ? 1 : row==Width-1 ? -1 : rnd.Next(2)*2-1;
                    if (rnd.Next(2)==0) tree.links[i]|=1<<(previous+delta);
                }
            }
            return tree;
        }

        public bool Valid(Tags tags)
        {
            if (nodes==null || nodes.Length!=6 && nodes.Length!=Width*Depths ||
                links==null || links.Length!=nodes.Length || (uint)wild>=(1<<nodes.Length)) return false;
            int wildCount=0;
            var used=new HashSet<Knack>();
            for (int i=0;i<nodes.Length;i++)
            {
                if ((uint)nodes[i]>=Pool.Length) return false;
                var trait=Info(i);
                if (Rows==2 ? trait.Depth>i/2 || (int)nodes[i]>(int)Knack.Bracing : DrawWeight(trait,i/Rows)==0) return false;
                if (Wild(i)) wildCount++;
                else if ((trait.Tag&tags)==0 || !used.Add(nodes[i])) return false;
                if (Rows==3 && i%Rows==Rows-1 && wildCount!=1+i/Rows) return false;
                if (i<Rows)
                {
                    if (links[i]!=0) return false;
                }
                else
                {
                    int previous=((1<<Rows)-1)<<((i/Rows-1)*Rows);
                    if ((links[i]&~previous)!=0 || (links[i]&(1<<(i-Rows)))==0) return false;
                }
            }
            return wildCount==nodes.Length/3;
        }

        public int Value(int mask,Knack kind)
        {
            int result=0;
            for(int i=0;i<nodes.Length;i++) if ((mask&(1<<i))!=0 && nodes[i]==kind) result++;
            return result;
        }

        public int Life(int mask) => 12*Value(mask,Knack.Masonry)+22*Value(mask,Knack.Bastion)+8*Value(mask,Knack.Bracing);
        public bool Connected(int mask,int i) => i>=0 && i<nodes.Length && (links[i]==0 || (mask&links[i])!=0);
    }

    public sealed partial class MineDefense
    {
        readonly Dictionary<string,int> choices=new Dictionary<string,int>();
        public int Chosen(TowerItem t) => choices.TryGetValue(t.id,out int bits) ? bits : 0;
        public int Unspent(TowerItem t)
        {
            int points=Math.Min(t.tree.Budget,Level(t)/2);
            for(int mask=Chosen(t);mask>0;mask&=mask-1) points--;
            return points;
        }

        public string Blocked(TowerItem item,int index)
        {
            if (item==null || Pack.FindTower(item.id)!=item || Line.SlotOf(item.id)<0) return "Deploy this tower to learn a talent.";
            if (Phase!=Phase.Plan) return "Choose between waves.";
            int mask=Chosen(item);
            if (!item.tree.Connected(mask,index)) return "Learn a connected talent first.";
            if ((mask&(1<<index))!=0) return "Learned for this map.";
            if (Unspent(item)<=0) return Level(item)>=item.tree.Budget*2 ? "All points spent." : "Earn one point every two tower levels.";
            return null;
        }

        public bool Allocate(TowerItem item,int index)
        {
            if (Blocked(item,index)!=null) return false;
            choices[item.id]=Chosen(item)|(1<<index);
            var unit=Record(item.id);
            unit.ExtraHP=ExtraHealth(item,Chosen(item));
            unit.HP=unit.MaxHP;
            return true;
        }

        public int ExtraHealth(TowerItem item,int mask) => Project(item,mask,null,false).Health-item.Base.health;
    }
}
