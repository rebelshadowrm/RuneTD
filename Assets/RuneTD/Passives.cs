using System;
using System.Collections.Generic;

namespace RuneTD
{
    // The first twelve ids are the original save bits.
    // Positions are in world units independent of the viewport.
    public enum Focus { Life, Armor, Damage, Range, Area, Periodic, Healing, Fire, Cold, Lightning, Mystic, Travel, Command, Precision, Attunement, Evasion, Speed, Arrows, Siege, Bounce, Guard, Chime, Flame, FireHit, Ignite, StormHit, Shock, BurnTime, FirePierce, StormPierce, Volley, Fireburst, Chain, Payload, Haste, Cadence, Elemental }
    public enum Aptitude { Command, Precision, Attunement }

    public sealed class Passive
    {
        public readonly string Name, Effect;
        public readonly double X,Y;
        public readonly Focus Stat;
        public readonly int Amount, Region;
        public readonly Focus Secondary;
        public readonly int Extra;
        public readonly bool Notable;
        public readonly List<int> Links=new List<int>();

        public Passive(int region,double angle,double radius,double offset,Focus stat,int amount,bool major,
            string name=null,string effect=null,Focus secondary=Focus.Life,int extra=0)
        {
            double a=angle*Math.PI/180;
            X=radius*Math.Cos(a)-offset*Math.Sin(a);
            Y=radius*Math.Sin(a)+offset*Math.Cos(a);
            Stat=stat;
            Amount=amount;
            Secondary=secondary;
            Extra=extra;
            Notable=major;
            Region=region;
            Name=name ?? Atlas.Label(stat);
            Effect=(effect ?? Atlas.Describe(stat,amount))+(extra==0 ? "" : "  ·  "+Atlas.Describe(secondary,extra));
        }
    }

    public static partial class Atlas
    {
        public static readonly string[] Labels={"Foundation","Plating","Impact","Sight","Blast","Afterglow",
            "Renewal","Fire ward","Cold ward","Storm ward","Mystic ward"};
        static readonly string[] stats={"tower health","armor","hit damage","range","area radius","damage over time",
            "healing","fire resistance","cold resistance","lightning resistance","mystic resistance"};
        // Starts pair a direct benefit with a second line. Give low-base attacks
        // a reach bonus when rounding absorbs the first damage increase.
        static readonly int[] opening={18,12,30,37,12,12,10,20,18,12,30,30};
        static readonly int[] small={8,15,12,4,8,15,15,3,3,3,2};
        public static readonly List<Passive> Nodes=new List<Passive>();
        static readonly string[] subjects={"evasion","projectile speed","Arrow hit damage","Cannon hit damage",
            "Bounce hit damage","Vanguard health","Chime health","fire damage","fire hit damage","burn damage",
            "lightning hits","Shock effect","burn duration","fire penetration on hit","lightning penetration on hit",
            "fourth-shot damage","Fireburst hits","Chain hits","Payload hits","Haste host range","Cadence host range","elemental damage"};
        public static string Label(Focus f)
        {
            if ((int)f<Labels.Length) return Labels[(int)f];
            if (f<Focus.Evasion) return f.ToString();
            string name=subjects[f-Focus.Evasion];
            return char.ToUpperInvariant(name[0])+name.Substring(1);
        }
        public static string Describe(Focus f,int amount)
        {
            if (f>=Focus.Command && f<=Focus.Attunement) return "+"+amount+" "+f;
            string target=f>=Focus.Evasion ? subjects[f-Focus.Evasion] : stats[(int)f];
            if (f==Focus.Volley) return "+"+amount+" "+target;
            bool flat=f>=Focus.Fire && f<=Focus.Mystic || f==Focus.FirePierce || f==Focus.StormPierce;
            return flat ? $"+{amount}% {target}" : $"{amount}% increased {target}";
        }
        static void Connect(int i,int j)
        {
            Nodes[i].Links.Add(j);
            Nodes[j].Links.Add(i);
        }

        public const int FirstRoad=24;
        static int Add(int r,int radius,int side,Focus f,string name=null,int amount=0,string effect=null)
        {
            bool notable=name!=null && f!=Focus.Travel;
            if (amount==0 && (int)f<small.Length) amount=small[(int)f]*(notable ? 2 : 1);
            Nodes.Add(new Passive(r,Guild.Angles[r],radius,side,f,amount,notable,name,effect));
            return Nodes.Count-1;
        }

        // Paths reference local points, never a nearby node in another origin.
        static void Figure(int r,Focus stat,string title,(int,int)[] points,params int[][] routes)
        {
            int first=Nodes.Count;
            for(int i=0;i<points.Length;i++)
            {
                bool tip=i==points.Length-1;
                // The two sides of the kiln specialize in impacts and burns.
                var focus=stat==Focus.Flame && i>=1 && i<=3 ? Focus.FireHit :
                    stat==Focus.Flame && i>=4 && i<=6 ? Focus.Ignite : stat;
                int amount=BaseValue(focus)*(tip ? 2 : 1);
                var bonus=stat==Focus.Flame ? Focus.FirePierce : stat==Focus.StormHit ? Focus.StormPierce :
                    stat==Focus.Ignite ? Focus.BurnTime : stat==Focus.Elemental ? Focus.Area : stat;
                Nodes.Add(new Passive(r,Guild.Angles[r],Expansion+points[i].Item1,points[i].Item2,
                    focus,amount,tip,tip ? title : null,null,bonus,tip && bonus!=stat ? BaseValue(bonus) : 0));
            }
            foreach (var route in routes)
                for(int i=1;i<route.Length;i++)
                    Connect(first+route[i-1],first+route[i]);
        }

        static int Road(int region,int radius,int side)
            => Add(region,radius,side,Focus.Travel,"Crossroads",5,"Choose +5 Command, Precision or Attunement");

        const int Expansion=685;
        static readonly HashSet<int> highway=new HashSet<int>();
        public static bool OnHighway(int id) => highway.Contains(id);
        public static readonly int FirstLane,FirstNearby;
        static readonly int[,] onward=new int[6,2];

        // Local radial distance and half-width trace each vocation around its motif.
        static readonly (int,int)[][] outlines={
            new[]{(476,198),(617,224),(865,380),(1190,485)}, // hammer
            new[]{(476,190),(640,244),(844,398),(1200,404)}, // compass
            new[]{(475,193),(625,273),(870,406),(1190,375)}, // crescent
            new[]{(482,195),(626,282),(845,393),(1210,490)}, // shield
            new[]{(475,192),(623,238),(852,410),(1190,440)}, // bow
            new[]{(474,193),(617,279),(848,383),(1180,430)}  // bell
        };

        static void Opening(int r,int side,Focus inner,Focus outer,int entrance)
        {
            int start=4*r+side,sign=2*side-1,goal=start+2;
            Chain(start,Add(r,475,sign*36,inner,null,BaseValue(inner)),
                Add(r,575,sign*40,inner,null,BaseValue(inner)),
                Add(r,677,sign*65,inner,null,BaseValue(inner)),goal);
            // Keep the two original outer nodes and connector at their v19 ids.
            int second=Add(r,553,sign*151,outer,null,BaseValue(outer));
            int third=Add(r,657,sign*163,outer,null,BaseValue(outer));
            onward[r,side]=Road(r,1110,sign*130);
            Connect(onward[r,side],entrance);
            outerLanes.Add((start,second,third,goal));
        }

        static readonly List<(int start,int second,int third,int goal)> outerLanes=
            new List<(int,int,int,int)>();

        // Each sector spans six edges. The midpoint feeds the existing outer fork.
        static void Highway(int[] order,int[,] turns)
        {
            for(int i=0;i<order.Length;i++)
            {
                int r=order[i],next=order[(i+1)%order.Length];
                int left=Road(r,1434,516);
                int middle=Place(r,Guild.Angles[r]+30,845,0,Focus.Travel,5);
                int right=Road(next,1434,-516);
                Chain(turns[r,1],left,middle,right,turns[next,0]);
                Connect(middle,forks[r]);
                highway.UnionWith(new[]{gateways[r],turns[r,0],turns[r,1],left,middle,right});
            }
        }

        static Atlas()
        {
            Focus[] gifts={
                Focus.Life,Focus.Siege,Focus.Armor,Focus.Siege,
                Focus.Range,Focus.Damage,Focus.Damage,Focus.Damage,
                Focus.Periodic,Focus.Healing,Focus.Periodic,Focus.Healing,
                Focus.Damage,Focus.Life,Focus.Damage,Focus.Armor,
                Focus.Damage,Focus.Life,Focus.Range,Focus.Life,
                Focus.Elemental,Focus.Life,Focus.Periodic,Focus.Healing
            };
            string[] titles={"Iron Oath","Hold the Line","Eagle Eye","Broadheads","Dawn Chorus","Sanctuary"};
            for(int i=0;i<24;i++)
            {
                int r=i/4,k=i%4;
                bool major=k>=2;
                Nodes.Add(new Passive(r,Guild.Angles[r],major ? 760 : 385,(k%2==0 ? -1 : 1)*(major ? 122 : 54),
                    gifts[i],i<12 ? 0 : opening[i-12],major,
                    i<12 ? Grid.Names[i] : major ? titles[(r-3)*2+k-2] : null,i<12 ? Grid.Effects[i] : null,
                    StartBonus[i],StartAmount[i]));
            }

            // The attribute lane leaves the starter directly and stays independent
            // until the ring. Its first four ids retain their chosen attributes.
            for(int r=0;r<6;r++)
                for(int side=0;side<2;side++)
                {
                    int previous=r*4+side;
                    foreach(var point in outlines[r])
                    {
                        int road=Road(r,point.Item1,(side*2-1)*point.Item2);
                        Connect(previous,road);
                        previous=road;
                    }
                }

            // Hammer, compass rose, crescent, shield, drawn bow, chapel.
            int[] tips=new int[6],entry=new int[6];
            for(int r=0;r<6;r++)
            {
                int first=Nodes.Count;
                switch (r)
                {
                    case 0:
                        Figure(r,Focus.Area,"Siege Works",new[]{(551,-107),(551,107),(630,-107),(630,107),(551,0),(630,0),(700,0),(769,0)},
                            new[]{0,2,5,3,1,4,0},new[]{4,5,6,7});
                        break;
                    case 1:
                        Figure(r,Focus.Range,"True North",new[]{(544,-62),(544,62),(615,-173),(615,173),(615,0),(690,-62),(690,62),(780,0)},
                            new[]{0,2,5,7,6,3,1},new[]{0,4,6},new[]{1,4,5});
                        break;
                    case 2:
                        Figure(r,Focus.Periodic,"Nightshade",new[]{(555,-144),(547,131),(660,-103),(691,-25),(668,66),(601,-40),(603,44),(748,54)},
                            new[]{0,2,3,4,1,6,5,0},new[]{3,7});
                        break;
                    case 3:
                        Figure(r,Focus.Armor,"Iron Rampart",new[]{(555,-130),(555,130),(555,0),(652,-117),(652,117),(714,-78),(714,78),(775,0)},
                            new[]{0,2,1,4,6,7,5,3,0});
                        break;
                    case 4:
                        Figure(r,Focus.Damage,"Longbow",new[]{(549,-164),(549,164),(640,-95),(640,95),(549,0),(683,0),(776,0)},
                            new[]{0,2,5,3,1,4,0},new[]{4,5,6});
                        break;
                    default:
                        Figure(r,Focus.Healing,"Bell Tower",new[]{(555,-109),(555,109),(635,-109),(635,109),(635,0),(718,0),(790,0)},
                            new[]{0,2,5,3,1},new[]{2,4,3},new[]{5,6});
                        break;
                }
                entry[r]=first;
                tips[r]=Nodes.Count-1;
            }
            // No shared edge until the outer roads. Place the six specialist
            // constellations beyond them, with a separate attribute spur.
            int[] clockwise={2,1,4,0,3,5};
            Focus[] specialties={Focus.Flame,Focus.StormHit,Focus.Ignite,Focus.Damage,Focus.Arrows,Focus.Elemental};
            string[] names={"Kiln Heart","Forked Sky","Smouldering Eye","Shield Bash","Bodkin","Prismatic Star"};
            var turns=new int[6,2];
            for(int a=0;a<6;a++)
            {
                int r=clockwise[a];
                int hub=Road(r,Expansion+875,0);
                Connect(tips[r],hub);
                for(int side=0;side<2;side++)
                {
                    int end=FirstRoad+r*8+side*4+3;
                    int turn=turns[r,side]=Road(r,Expansion+850,side==0 ? -210 : 210);
                    Connect(hub,turn);
                    Connect(turn,end);
                    var type=(Aptitude)new[]{0,1,2,0,1,2}[r];
                    Connect(turn,Add(r,Expansion+984,side==0 ? -242 : 242,Focus.Command+(int)type,type+" mastery",20,"+20 "+type));
                }
                int first=Nodes.Count;
                var f=specialties[r];
                var name=names[r];
                switch(r)
                {
                    case 0: Figure(r,f,name,new[]{(953,0),(998,-94),(1108,-118),(1075,-38),(997,81),(1105,127),(1188,48),(1171,-33),(1250,-97)},
                        new[]{0,1,2,3,7,8},new[]{0,4,5,6,7}); break;
                    case 1: Figure(r,f,name,new[]{(960,0),(1050,-108),(1033,-12),(1121,-73),(1073,79),(1160,12),(1245,-104)},
                        new[]{0,1,2,3,4,5,6}); break;
                    case 2: Figure(r,f,name,new[]{(975,0),(1051,-92),(1151,-92),(1051,92),(1151,92),(1100,0),(1240,0)},
                        new[]{0,1,2,6,4,3,0},new[]{0,5,6}); break;
                    case 3: Figure(r,f,name,new[]{(956,0),(982,-117),(982,117),(1110,-117),(1110,117),(1180,-61),(1180,61),(1244,0)},
                        new[]{0,1,3,5,7,6,4,2,0},new[]{3,4}); break;
                    case 4: Figure(r,f,name,new[]{(960,0),(1033,0),(1106,0),(1106,-114),(1106,114),(1172,-57),(1172,57),(1240,0)},
                        new[]{0,1,2,7},new[]{2,3,5,7,6,4,2}); break;
                    default: Figure(r,f,name,new[]{(960,0),(1023,-104),(1023,104),(1161,-104),(1161,104),(1230,0),(1092,0)},
                        new[]{0,6,5},new[]{1,6,4},new[]{2,6,3},new[]{1,3},new[]{2,4}); break;
                }
                if (r==5)
                {
                    // Retain the old junction and its links in allocated saves.
                    int tip=first+5;
                    var star=new Passive(r,Guild.Angles[r],Expansion+1230,0,Focus.Elemental,28,true,"Sun crown",null,Focus.Flame,14);
                    star.Links.AddRange(Nodes[tip].Links);
                    Nodes[tip]=star;
                }
                Connect(hub,first);
                gateways[r]=hub;
            }
            Outlands();
            FirstLane=Nodes.Count;
            Opening(0,0,Focus.Armor,Focus.Life,entry[0]);
            Opening(0,1,Focus.Siege,Focus.Area,entry[0]+1);
            Opening(1,0,Focus.Range,Focus.Evasion,entry[1]);
            Opening(1,1,Focus.Damage,Focus.Arrows,entry[1]+1);
            Opening(2,0,Focus.Periodic,Focus.Flame,entry[2]);
            Opening(2,1,Focus.Healing,Focus.Life,entry[2]+1);
            Opening(3,0,Focus.Damage,Focus.Volley,entry[3]);
            Opening(3,1,Focus.Armor,Focus.Life,entry[3]+1);
            Opening(4,0,Focus.Arrows,Focus.Range,entry[4]);
            Opening(4,1,Focus.Evasion,Focus.Life,entry[4]+1);
            Opening(5,0,Focus.Periodic,Focus.Elemental,entry[5]);
            Opening(5,1,Focus.Healing,Focus.Life,entry[5]+1);
            foreach(var lane in outerLanes)
            {
                var n=Nodes[lane.second];
                int sign=lane.start%2==0 ? -1 : 1;
                Chain(lane.start,Add(n.Region,465,sign*110,n.Stat,null,n.Amount),lane.second,lane.third,lane.goal);
            }
            Highway(clockwise,turns);
            // Append after all v20 nodes so retained allocations keep their ids.
            FirstNearby=Nodes.Count;
            foreach(int r in clockwise) Nearby(r,turns);
        }
    }

    public sealed partial class Mastery
    {
        public Aptitude[] roads=Array.Empty<Aptitude>();
        public int Attribute(Builder role,Aptitude trait)
        {
            int value=10;
            switch (trait)
            {
                case Aptitude.Command: value+=role==Builder.Warden ? 10 : role==Builder.Mara || role==Builder.Cantor ? 5 : 0; break;
                case Aptitude.Precision: value+=role==Builder.Fletch ? 10 : role==Builder.Mara || role==Builder.Oren ? 5 : 0; break;
                case Aptitude.Attunement: value+=role==Builder.Hag ? 10 : role==Builder.Cantor || role==Builder.Oren ? 5 : 0; break;
            }
            if (roads!=null) foreach(var step in roads) if (step==trait) value+=5;
            return value+Increase(Focus.Command+(int)trait);
        }

        public string TravelEffect(int id)
        {
            int road=0;
            foreach(int i in learned)
                if (Atlas.Nodes[i].Stat==Focus.Travel)
                {
                    if (i==id) return "+5 "+roads[road];
                    road++;
                }
            return Atlas.Nodes[id].Effect;
        }

        public bool CanUse(Builder role,TowerItem t) =>
            Level>=t.Required && Attribute(role,Aptitude.Command)>=t.Base.command &&
            Attribute(role,Aptitude.Precision)>=t.Base.precision && Attribute(role,Aptitude.Attunement)>=t.Base.attunement;

        // Pre-v17 paths reference a different graph. Return spent points through
        // the existing Earned - Spent calculation without modifying XP or items.
        public void MigrateTree(Builder role)
        {
            roads=Array.Empty<Aptitude>();
            if (learned?.Length>0 || !Grid.Connected(role,passives))
            {
                learned=Array.Empty<int>();
                passives=0;
            }
        }

        public int[] learned=Array.Empty<int>();
        public bool Knows(int id) => id<12 ? Has((Gift)id) : learned!=null && Array.IndexOf(learned,id)>=0;
        public bool Available(Builder role,int id)
        {
            if ((uint)id>=Atlas.Nodes.Count || Knows(id)) return false;
            if (id<24 && id/4==Guild.Region(role) && id%4<2) return true;
            foreach(int adjacent in Atlas.Nodes[id].Links) if (Knows(adjacent)) return true;
            return false;
        }

        public int Steps(Builder role,int target)
        {
            if ((uint)target>=Atlas.Nodes.Count) return -1;
            if (Knows(target)) return 0;
            var distance=new int[Atlas.Nodes.Count];
            var pending=new Queue<int>();
            pending.Enqueue(target);
            distance[target]=1;
            while(pending.Count>0)
            {
                int i=pending.Dequeue();
                if (Available(role,i)) return distance[i];
                foreach(int adjacent in Atlas.Nodes[i].Links)
                {
                    if (distance[adjacent]!=0) continue;
                    pending.Enqueue(adjacent);
                    distance[adjacent]=distance[i]+1;
                }
            }
            return -1;
        }

        public bool ValidPath(Builder role)
        {
            if ((passives & ~4095)!=0) return false;
            if (learned==null) return false;
            var unique=new HashSet<int>();
            foreach(int i in learned) if (i<12 || i>=Atlas.Nodes.Count || !unique.Add(i)) return false;
            if (Array.FindAll(learned,i=>Atlas.Nodes[i].Stat==Focus.Travel).Length!=(roads?.Length ?? 0) ||
                roads!=null && Array.Exists(roads,t=>(uint)t>2)) return false;
            return Reachable(role).Count==Spent;
        }

        HashSet<int> Reachable(Builder role)
        {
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
            return seen;
        }

        // Old skips can strand an entire branch. Keep connected investments,
        // including the chosen attribute of each retained road, and refund the rest.
        public void MigrateOpenings(Builder role,bool preserveTravel=false)
        {
            if (learned==null) learned=Array.Empty<int>();
            var keep=Reachable(role);
            // v20 allowed a +5 pick directly after the first notable. Move
            // stranded choices to reachable roads in the same purchase order.
            // Keep those still connected from the far side exactly where they are.
            if (preserveTravel)
                for(int i=0;i<learned.Length;i++)
                {
                    if (keep.Contains(learned[i]) || Atlas.Nodes[learned[i]].Stat!=Focus.Travel) continue;
                    int next=Atlas.FirstRoad;
                    for(;next<Atlas.Nodes.Count;next++)
                        if (Atlas.Nodes[next].Stat==Focus.Travel && Atlas.Nodes[next].Links.Exists(keep.Contains)
                            && !Knows(next)) break;
                    if (next==Atlas.Nodes.Count) break;
                    learned[i]=next;
                    keep=Reachable(role);
                }
            for(int id=0;id<12;id++)
                if (!keep.Contains(id)) passives&=~(1<<id);
            var choices=new List<Aptitude>();
            int index=0;
            foreach(int id in learned)
                if (Atlas.Nodes[id].Stat==Focus.Travel)
                {
                    if (keep.Contains(id)) choices.Add(roads[index]);
                    index++;
                }
            learned=Array.FindAll(learned,keep.Contains);
            roads=choices.ToArray();
        }

        public const int RefundPrice=3;
        public string Refund(Builder who,int id,Func<bool> save) =>
            id<0 ? "Unavailable" : RefundSelection(who,new[]{id},save);

        // Nonnegative keys are builder nodes. Ascendancy key -1 is its first node.
        // Validate the remaining graph once so a whole branch can be removed in any order.
        public string RefundSelection(Builder who,IEnumerable<int> selection,Func<bool> save)
        {
            if (ticket.Active || save==null) return "Unavailable";
            var remove=new HashSet<int>(selection);
            if (remove.Count==0) return "No passives selected";
            foreach(int id in remove)
                if (id<0 ? !AscKnown(-1-id) : id>=Atlas.Nodes.Count || !Knows(id)) return "Unavailable";
            int cost=RefundPrice*remove.Count;
            if (Coins<cost) return "Not enough gold";
            int old=passives, vows=ascent;
            var prior=discipline;
            var path=learned;
            var choices=roads;
            bool saved=false;
            tradeBalance-=cost;
            try
            {
                foreach(int id in remove)
                {
                    if (id<0)
                    {
                        ascent&=~(1<<(-1-id));
                        if ((-1-id)%7==0) discipline=Discipline.None;
                    }
                    else if (id<12) passives&=~(1<<id);
                }
                var keep=new List<Aptitude>();
                int index=0;
                foreach(int node in path)
                    if (Atlas.Nodes[node].Stat==Focus.Travel)
                    {
                        if (!remove.Contains(node)) keep.Add(choices[index]);
                        index++;
                    }
                learned=Array.FindAll(path,n=>!remove.Contains(n));
                roads=keep.ToArray();
                if (!ValidPath(who) || !ValidQuests(who)) return "Other passives depend on this path";
                var blocked=pack.towers.Find(t=>t.kitSlot>0 && !CanUse(who,t));
                if (blocked!=null) return blocked.Name+" needs this attribute";
                saved=save();
                return saved ? null : "Could not save";
            }
            finally
            {
                if (!saved)
                {
                    passives=old;
                    learned=path;
                    roads=choices;
                    ascent=vows;
                    discipline=prior;
                    tradeBalance+=cost;
                }
            }
        }

        public int Increase(Focus f)
        {
            int value=f==Focus.Periodic ? Bonus(Gift.Kindle,25)+Bonus(Gift.Study,30) :
                f==Focus.Healing ? Bonus(Gift.Rhythm,25)+Bonus(Gift.Inscription,30) :
                f==Focus.Damage ? Bonus(Gift.StoneShot,12) : 0;
            if (ascent!=0)
                for(int i=0;i<14;i++)
                    if (i%7!=0 && AscKnown(i) && AscStat(discipline,i%7)==f) value+=AscAmount(f,i%7);
            for(int i=0;i<12;i++)
                if (Has((Gift)i) && Atlas.Nodes[i].Secondary==f) value+=Atlas.Nodes[i].Extra;
            if (learned!=null)
                foreach(int id in learned)
                {
                    var node=Atlas.Nodes[id];
                    if (node.Stat==f) value+=node.Amount;
                    if (node.Secondary==f) value+=node.Extra;
                }
            return value;
        }
    }
}
