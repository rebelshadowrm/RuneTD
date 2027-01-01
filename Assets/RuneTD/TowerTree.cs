using System;
using System.Collections.Generic;

namespace RuneTD
{
    [Flags]
    public enum Tags { None=0, Weapon=1, Projectile=2, Area=4, Guard=8, Aid=16, Elemental=32, Periodic=64 }

    // Values are persisted. A wild draw can copy a node already on the same item.
    public enum Knack { Punch, Sights, Masonry, Spring, Shell, Flint, Skip, Spark, Bastion, Overdrive, Furnace, Volley, Bracing }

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
            new Trait("Clockwork","Fire 0.1 s sooner",Tags.Weapon,0,7),
            new Trait("Shrapnel","+1.4 m splash radius",Tags.Area,0,7),
            new Trait("Cinders","+1 burn per tick for 3 s",Tags.Elemental,0,6),
            new Trait("Ricochet","+1 primary bounce",Tags.Projectile,1,4),
            new Trait("Arc","+1 chain per contact",Tags.Elemental,1,4),
            new Trait("Buttress","+22 health",Tags.Guard,1,6),
            new Trait("Overdrive","Fire 0.2 s sooner",Tags.Aid,1,5),
            new Trait("Furnace","+3 burn per tick for 3 s",Tags.Area,2,4),
            new Trait("Deadeye","+5 hit damage",Tags.Weapon,2,5),
            new Trait("Bracing","+8 health",Tags.Weapon,0,7)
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

        public static TowerTree Generate(TowerItem item)
        {
            var rnd=new Random(Convert.ToInt32(item.id.Substring(0,7),16));
            var tree=new TowerTree { nodes=new Knack[6], links=new int[6] };
            var used=new HashSet<Knack>();
            var tags=Family(item.family);
            int a=rnd.Next(6), b=rnd.Next(5);
            tree.wild=(1<<a)|(1<<(b>=a ? b+1 : b));
            for (int i=0;i<6;i++)
            {
                bool wild=tree.Wild(i);
                int weight=0, key=-1;
                for (int k=0;k<Pool.Length;k++)
                {
                    var trait=Pool[k];
                    if (trait.Depth>i/2 || (!wild && ((tags&trait.Tag)==0 || used.Contains((Knack)k)))) continue;
                    int w=trait.Weight*(trait.Depth==i/2 ? 3 : 1);
                    weight+=w;
                    if (rnd.Next(weight)<w) key=k;
                }
                if (key<0) throw new InvalidOperationException("No eligible tower node at depth "+(i/2));
                tree.nodes[i]=(Knack)key;
                if (!wild) used.Add(tree.nodes[i]);
            }
            for (int i=2;i<6;i+=2)
            {
                int left=1<<(i-2), right=1<<(i-1);
                tree.links[i]=left;
                tree.links[i+1]=right;
                if (rnd.Next(2)==0) tree.links[i]|=right;
                else tree.links[i+1]|=left;
            }
            return tree;
        }

        public bool Valid(Tags tags)
        {
            if (nodes==null || nodes.Length!=6 || links==null || links.Length!=6 || wild<0 || wild>=64) return false;
            int wildCount=0;
            var used=new HashSet<Knack>();
            for (int i=0;i<nodes.Length;i++)
            {
                if ((uint)nodes[i]>=Pool.Length || Info(i).Depth>i/2) return false;
                if (Wild(i)) wildCount++;
                else if ((Info(i).Tag&tags)==0 || !used.Add(nodes[i])) return false;
                if (i<2 && links[i]!=0) return false;
                if (i>=2)
                {
                    int previous=3<<((i/2-1)*2);
                    if ((links[i]&~previous)!=0 || (links[i]&(1<<(i-2)))==0) return false;
                }
            }
            return wildCount==2;
        }

        public int Value(int mask,Knack kind)
        {
            int result=0;
            for(int i=0;i<6;i++) if ((mask&(1<<i))!=0 && nodes[i]==kind) result++;
            return result;
        }

        public int Life(int mask) => 12*Value(mask,Knack.Masonry)+22*Value(mask,Knack.Bastion)+8*Value(mask,Knack.Bracing);
        public bool Connected(int mask,int i) => i>=0 && i<6 && (links[i]==0 || (mask&links[i])!=0);
    }

    public sealed partial class MineDefense
    {
        readonly Dictionary<string,int> choices=new Dictionary<string,int>();
        public int Chosen(TowerItem t) => choices.TryGetValue(t.id,out int bits) ? bits : 0;
        public int Unspent(TowerItem t)
        {
            int points=Math.Min(3,Level(t)/2);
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
            if (Unspent(item)<=0) return Level(item)>=6 ? "All three points spent." : "Points unlock at levels 2, 4 and 6.";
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

        public int ExtraHealth(TowerItem item,int mask) => (Builder==Builder.Warden ? 10 : 0)+
            Mastery.Bonus(Gift.Hearth,6)+(item.family==TowerBase.Vanguard ? Mastery.Bonus(Gift.Bastion,10) : 0)+
            (Mastery.Has(Discipline.Stonework) ? 16 : 0)+
            (Mastery.Has(Discipline.Rally) && item.family==TowerBase.Vanguard ? 30 : 0)+
            item.tree.Life(mask)+item.Bonus(Stat.Armor);
    }
}
