using System;
using F=RuneTD.Focus;

namespace RuneTD
{
    public static partial class Atlas
    {
        static readonly int[] gateways=new int[6],forks=new int[6];
        // Secondary lines keep the original save bits and their combat effects.
        static readonly F[] StartBonus={
            F.Armor,F.Siege,F.Life,F.Area, F.Evasion,F.Speed,F.Range,F.Arrows, F.Flame,F.Life,F.Flame,F.Life,
            F.Siege,F.Armor,F.Volley,F.Life, F.Range,F.Evasion,F.Arrows,F.Evasion, F.Periodic,F.Healing,F.Elemental,F.Life};
        static readonly int[] StartAmount={12,18,10,12, 18,24,6,18, 10,12,18,12, 10,12,3,12, 4,15,18,20, 15,18,12,12};

        static int BaseValue(F f)
        {
            if (f==F.Evasion || f==F.Speed) return 12;
            if (f==F.FirePierce || f==F.StormPierce) return 2;
            if (f==F.Volley) return 1;
            if (f==F.Haste || f==F.Cadence) return 6;
            if (f==F.Shock || f==F.BurnTime) return 10;
            return (int)f<small.Length ? small[(int)f] : 14;
        }

        // Each sector reads from the inner road to the rim. The first subject
        // builds toward a paired benefit. Split figures can invest in either side.
        readonly struct Theme
        {
            public readonly string Name;
            public readonly F Main,Bonus;
            public Theme(string name,F main,F bonus) { Name=name; Main=main; Bonus=bonus; }
        }
        // Each row pairs a shared specialty with two independent choices per side.
        // The first choice on each side continues to the vocation constellation.
        static readonly Theme[][] nearby={
            new[]{new Theme("Battering ram",F.Armor,F.Siege),
                new Theme("Tempered steel",F.Armor,F.Guard),new Theme("Load bearing",F.Life,F.Armor),
                new Theme("Bombardment",F.Siege,F.Area),new Theme("Blast furnace",F.Area,F.FireHit)},
            new[]{new Theme("Dead reckoning",F.Range,F.Arrows),
                new Theme("Far horizon",F.Range,F.Speed),new Theme("Moving target",F.Evasion,F.Range),
                new Theme("Rangefinder",F.Damage,F.Range),new Theme("Flight path",F.Arrows,F.Speed)},
            new[]{new Theme("Blood pact",F.Periodic,F.Healing),
                new Theme("Witchfire",F.Flame,F.Ignite),new Theme("Smolder",F.Periodic,F.BurnTime),
                new Theme("Soul stitch",F.Healing,F.Range),new Theme("Borrowed years",F.Life,F.Evasion)},
            new[]{new Theme("Armored assault",F.Damage,F.Armor),
                new Theme("Shield charge",F.Damage,F.Area),new Theme("Drillmaster",F.Volley,F.Damage),
                new Theme("Wall of iron",F.Armor,F.Guard),new Theme("Last sentry",F.Life,F.Healing)},
            new[]{new Theme("Skirmisher",F.Arrows,F.Evasion),
                new Theme("Wind shear",F.Arrows,F.Speed),new Theme("High ground",F.Range,F.Damage),
                new Theme("Sidestep",F.Evasion,F.Range),new Theme("Trail rations",F.Life,F.Healing)},
            new[]{new Theme("Antiphon",F.Elemental,F.Healing),
                new Theme("Radiance",F.Elemental,F.Area),new Theme("Eternal ember",F.Periodic,F.Flame),
                new Theme("Choirmaster",F.Healing,F.Chime),new Theme("Hallowed ground",F.Life,F.Armor)}
        };

        static int NearbyNotable(int r,int radius,int offset,Theme theme) =>
            Place(r,Guild.Angles[r],radius-Expansion,offset,theme.Main,2*BaseValue(theme.Main),
                theme.Name,theme.Bonus,BaseValue(theme.Bonus));

        // Radius and half-width of the outer tips, then the central reward.
        static readonly (int radius,int width,int center)[] profiles={
            (1010,310,877), (936,305,946), (1005,307,888),
            (961,334,925), (909,315,965), (996,313,920)
        };

        static void Nearby(int r,int[,] turns)
        {
            var choices=nearby[r];
            var shape=profiles[r];
            int bridge=NearbyNotable(r,shape.center,0,choices[0]);
            // Beyond the crossover, either entrance to the deeper figure is open.
            int exit=Road(r,1060,0);
            Connect(bridge,exit);
            for(int side=0;side<2;side++)
            {
                int goal=4*r+2+side,sign=2*side-1;
                Connect(exit,onward[r,side]);
                var shared=side==0 ? choices[0].Main : choices[0].Bonus;
                var complementary=side==0 ? choices[0].Bonus : choices[0].Main;
                int step=Nodes.Count;
                Nodes.Add(new Passive(r,Guild.Angles[r],(760+shape.center)/2,sign*49,
                    shared,(BaseValue(shared)+1)/2,false,null,null,complementary,BaseValue(complementary)/2));
                Chain(goal,step,bridge);

                var core=choices[1+2*side];
                Chain(goal,Add(r,872,sign*145,core.Main,null,BaseValue(core.Main)),
                    NearbyNotable(r,1000,sign*130,core),onward[r,side]);

                var flank=choices[2+2*side];
                int tip=NearbyNotable(r,shape.radius,sign*shape.width,flank);
                if (side==r%2)
                    Chain(goal,Add(r,797,sign*207,flank.Main,null,BaseValue(flank.Main)),
                        Add(r,(shape.radius+770)/2,sign*278,flank.Bonus,null,BaseValue(flank.Bonus)),tip);
                else
                    Chain(goal,Add(r,845,sign*236,flank.Main,null,BaseValue(flank.Main)),tip);
                // Join the circuit only at its entrance. The bypass stays independent.
                Chain(tip,Road(r,1140,sign*284),Road(r,1330,sign*269),turns[r,side]);
            }
        }

        static readonly Theme[][] districts={
            new Theme[]{ // Mason
                new Theme("Kiln doors",F.Armor,F.Fire),new Theme("Mortar crew",F.Siege,F.Area),new Theme("Coal dust",F.Fireburst,F.Flame),new Theme("Ramrod",F.Speed,F.Volley),
                new Theme("Cross brace",F.Life,F.Armor),new Theme("Broadside",F.Siege,F.Range),new Theme("Powder trail",F.Area,F.Ignite),new Theme("Double charge",F.Payload,F.Area),new Theme("Rivet line",F.Guard,F.Armor),
                new Theme("Refractory",F.Fire,F.Life),new Theme("Glassworks",F.FireHit,F.FirePierce),new Theme("Iron rain",F.Speed,F.Siege),new Theme("Spillover",F.Bounce,F.Range),new Theme("Bellows",F.Ignite,F.BurnTime),new Theme("Gun deck",F.Siege,F.Volley),
                new Theme("Breach guard",F.Armor,F.Guard),new Theme("Ash cloud",F.Fireburst,F.Area),new Theme("Quarry shot",F.Payload,F.Siege),new Theme("Quench",F.Cold,F.Armor),new Theme("Dead weight",F.Volley,F.Damage),new Theme("Redoubt",F.Life,F.Fire),new Theme("Shale fan",F.Bounce,F.Area)
            },
            new Theme[]{ // Surveyor
                new Theme("Storm vane",F.StormHit,F.Shock),new Theme("Survey line",F.Range,F.Speed),new Theme("Lightning rod",F.StormHit,F.Lightning),new Theme("Quick trace",F.Evasion,F.Haste),
                new Theme("Divining fork",F.Chain,F.StormPierce),new Theme("Night glass",F.Mystic,F.Range),new Theme("Copper web",F.Shock,F.StormHit),new Theme("Wayfinder",F.Speed,F.Arrows),new Theme("Skylight",F.Cadence,F.Range),
                new Theme("Switchback",F.Bounce,F.Evasion),new Theme("Far beacon",F.Chime,F.Healing),new Theme("Cloud break",F.StormHit,F.StormPierce),new Theme("Headwind",F.Evasion,F.Cold),new Theme("Long fuse",F.BurnTime,F.Area),new Theme("Overlook",F.Range,F.Volley),
                new Theme("Live wire",F.Shock,F.Chain),new Theme("Glass prism",F.FireHit,F.StormHit),new Theme("Ranging shot",F.Arrows,F.Range),new Theme("Polar star",F.Cold,F.Lightning),new Theme("Thunderhead",F.StormHit,F.Chain),new Theme("Vantage",F.Haste,F.Speed),new Theme("Tailwind",F.Evasion,F.Range)
            },
            new Theme[]{ // Hag
                new Theme("Wildfire",F.FireHit,F.Ignite),new Theme("Coven",F.Periodic,F.BurnTime),new Theme("Mirror fire",F.Elemental,F.FireHit),new Theme("Aftershock",F.Shock,F.StormHit),
                new Theme("Kindling",F.Ignite,F.BurnTime),new Theme("Starfall",F.Fireburst,F.Area),new Theme("Moon ward",F.Cold,F.Mystic),new Theme("Storm dance",F.Chain,F.Shock),new Theme("Pyre",F.Flame,F.FirePierce),
                new Theme("Seething",F.Periodic,F.Ignite),new Theme("Crucible",F.Flame,F.Fire),new Theme("Hex mark",F.Payload,F.Periodic),new Theme("Second breath",F.Healing,F.Life),new Theme("Spark gap",F.StormHit,F.StormPierce),new Theme("Candlewick",F.BurnTime,F.Flame),
                new Theme("Dusk veil",F.Mystic,F.Evasion),new Theme("Flashpoint",F.FireHit,F.FirePierce),new Theme("Burning crown",F.Ignite,F.Periodic),new Theme("Wintering",F.Life,F.Cold),new Theme("Storm eye",F.Shock,F.Lightning),new Theme("Red moon",F.Fireburst,F.FireHit),new Theme("Long night",F.Periodic,F.BurnTime)
            },
            new Theme[]{ // Warden
                new Theme("Shield wall",F.Guard,F.Armor),new Theme("Stalwart",F.Life,F.Fire),new Theme("Heavy hand",F.Volley,F.Siege),new Theme("Ramparts",F.Damage,F.Siege),
                new Theme("Catapult",F.Siege,F.Area),new Theme("Tempered",F.FireHit,F.Fire),new Theme("Relief",F.Healing,F.Guard),new Theme("Split ranks",F.Area,F.Bounce),new Theme("Reserves",F.Life,F.Healing),
                new Theme("Iron hail",F.Payload,F.Damage),new Theme("Sally port",F.Siege,F.Volley),new Theme("Steady march",F.Cadence,F.Life),new Theme("Counterguard",F.Guard,F.Evasion),new Theme("Rear guard",F.Chime,F.Armor),new Theme("Cold iron",F.Cold,F.Life),
                new Theme("Wardstone",F.Mystic,F.Armor),new Theme("Battlements",F.Range,F.Siege),new Theme("Heavy ordnance",F.Siege,F.Fireburst),new Theme("Shrapnel",F.Area,F.Damage),new Theme("Rally point",F.Healing,F.Chime),new Theme("Garrison",F.Life,F.Guard),new Theme("Gatehouse",F.Siege,F.Area)
            },
            new Theme[]{ // Fletcher
                new Theme("Pinion",F.Arrows,F.Speed),new Theme("Slipstream",F.Evasion,F.Range),new Theme("Quick nock",F.Volley,F.Arrows),new Theme("Scatter",F.Bounce,F.Speed),
                new Theme("Swan flight",F.Speed,F.Range),new Theme("Recurve",F.Arrows,F.Volley),new Theme("Sidestep",F.Evasion,F.Life),new Theme("Split tip",F.Bounce,F.Arrows),new Theme("Static bow",F.StormHit,F.Arrows),
                new Theme("Farsight",F.Range,F.Cadence),new Theme("Messenger",F.Haste,F.Evasion),new Theme("Windbreak",F.Cold,F.Life),new Theme("Flight path",F.Speed,F.Arrows),new Theme("Bank shot",F.Bounce,F.Volley),new Theme("Barbed shaft",F.Payload,F.Arrows),
                new Theme("Scouting party",F.Evasion,F.Guard),new Theme("Four winds",F.Volley,F.Speed),new Theme("Piercing rain",F.Arrows,F.Range),new Theme("Fire arrows",F.FireHit,F.Arrows),new Theme("Skipping stones",F.Bounce,F.Evasion),new Theme("Silent flight",F.Haste,F.Range),new Theme("High ground",F.Range,F.Speed)
            },
            new Theme[]{ // Cantor
                new Theme("Benediction",F.Healing,F.Life),new Theme("Vesper",F.Elemental,F.Flame),new Theme("Vigil",F.Life,F.Mystic),new Theme("Sacred flame",F.Flame,F.Periodic),
                new Theme("Sanctum",F.Guard,F.Healing),new Theme("Matins",F.FireHit,F.FirePierce),new Theme("Consecration",F.Elemental,F.Fire),new Theme("Litany",F.Cadence,F.Healing),new Theme("Offering",F.Life,F.Armor),
                new Theme("Daybreak",F.StormHit,F.Shock),new Theme("Censer",F.Area,F.Fireburst),new Theme("Evening bell",F.Chime,F.Life),new Theme("Candle smoke",F.BurnTime,F.Ignite),new Theme("Penance",F.Periodic,F.Flame),new Theme("Winter hymn",F.Elemental,F.Cold),
                new Theme("Mercy",F.Healing,F.Chime),new Theme("Pilgrimage",F.Chain,F.StormPierce),new Theme("Procession",F.Haste,F.Chime),new Theme("Choir",F.Chime,F.Armor),new Theme("Brimstone",F.Ignite,F.Flame),new Theme("Judgement",F.Damage,F.Area),new Theme("Last rites",F.Periodic,F.BurnTime)
            }
        };

        static int Place(int region,double angle,double radius,double offset,F f,int amount,string title=null,F bonus=F.Life,int extra=0)
        {
            bool road=f==F.Travel;
            Nodes.Add(new Passive(region,angle,Expansion+radius,offset,f,amount,!road && title!=null,
                road ? "Crossroads" : title ?? Label(f),road ? "Choose +5 Command, Precision or Attunement" : null,bonus,extra));
            return Nodes.Count-1;
        }

        static void Outlands()
        {
            int[] order={2,1,4,0,3,5};
            int[] previous=null;
            int index=0;
            for(int ring=0;ring<4;ring++)
            {
                int width=ring+4;
                double pitch=60.0/width;
                int radius=1440+ring*435;
                var road=new int[width*6];
                int bridge=-1;
                for(int i=0;i<road.Length;i++)
                {
                    int r=order[i/width],k=i%width;
                    double angle=Guild.Angles[r]+k*pitch;
                    int at=road[i]=Place(r,angle,radius,Fold(i,ring),F.Travel,5);
                    if (i>0) Connect(road[i-1],at);
                    if (bridge>=0) Connect(bridge,at);
                    if (ring==0 && k==0)
                    {
                        int prev=gateways[r];
                        foreach(int d in new[]{970,1110,1270})
                        {
                            int via=Place(r,angle,d,-181,F.Travel,5);
                            Connect(prev,via);
                            prev=via;
                        }
                        Connect(prev,at);
                    }
                    if (ring==0 && k==2)
                    {
                        var a=new[]{F.Area,F.Chain,F.Flame,F.Armor,F.Speed,F.Healing}[r];
                        var b=new[]{F.Siege,F.Shock,F.Ignite,F.Life,F.Arrows,F.Guard}[r];
                        string title=new[]{"Black powder","Arc flash","Wild embers","Firm ground","Flying start","Matins bell"}[r];
                        int fork=forks[r]=Place(r,angle,994,0,F.Travel,5);
                        Chain(fork,Place(r,angle,1204,0,F.Travel,5),at);
                        Chain(fork,Place(r,angle,1035,-133,a,BaseValue(a)),Place(r,angle,1144,-203,a,BaseValue(a)),
                            Place(r,angle,1274,-187,a,BaseValue(a)*2,title,b,BaseValue(b)),at);
                        Chain(fork,Place(r,angle,1035,133,b,BaseValue(b)),Place(r,angle,1144,203,b,BaseValue(b)),
                            Place(r,angle,1274,187,b,BaseValue(b)*2,title+"  ·  "+Label(b),a,BaseValue(a)),at);
                    }
                    if (ring>0 && (k==0 || k==width/2))
                    {
                        int prior=i/width*(width-1)+(k==0 ? 0 : (width-1)/2);
                        int last=previous[prior];
                        double oldAngle=Guild.Angles[r]+prior%(width-1)*60.0/(width-1);
                        for(int step=1;step<3;step++)
                        {
                            int via=Place(r,oldAngle,radius-435+145*step,-8,F.Travel,5);
                            Connect(last,via);
                            last=via;
                        }
                        Connect(last,at);
                    }
                    // Clockwise pocket between highways, with links to the next road
                    // through selected notables. No route ever crosses the portrait.
                    var theme=districts[r][index+k];
                    int shape=(i*5+ring*3+r)%8;
                    int exit=Pocket(r,angle+pitch*.49,radius,theme,shape,at);
                    bridge=shape==2 || shape==5 ? exit : -1;
                }
                Connect(road[road.Length-1],road[0]);
                if (bridge>=0) Connect(bridge,road[0]);
                previous=road;
                index+=width;
            }
        }

        static int Fold(int i,int ring) => (i+ring)%3==0 ? -18 : 0;

        static void Chain(params int[] path)
        {
            for(int i=1;i<path.Length;i++) Connect(path[i-1],path[i]);
        }

        static int Pocket(int r,double angle,int radius,Theme t,int shape,int entrance)
        {
            Func<int,int,F,int> Minor=(x,y,f) => Place(r,angle,radius+y,x,f,BaseValue(f));
            Func<int,int,F,F,string,int> Star=(x,y,f,bonus,title) =>
                Place(r,angle,radius+y,x,f,BaseValue(f)*2,title,bonus,BaseValue(bonus));

            var a=t.Main;
            var b=t.Bonus;
            int root=Minor(-85,84,a);
            Connect(entrance,root);
            int end;
            switch(shape)
            {
                case 0: // crescent
                    end=Star(91,260,a,b,t.Name);
                    Chain(root,Minor(-111,168,a),Minor(-80,250,a),Minor(1,289,a),end);
                    break;
                case 1: // paired branches
                    int joint=Minor(0,152,a);
                    end=Star(96,297,b,a,t.Name+"  ·  "+Label(b));
                    Chain(root,joint,Minor(-90,213,a),Star(-95,297,a,b,t.Name));
                    Chain(joint,Minor(90,213,b),end);
                    break;
                case 2: // hook
                    end=Star(100,146,a,b,t.Name);
                    Chain(root,Minor(-94,190,a),Minor(-38,261,a),Minor(53,239,a),end);
                    break;
                case 3: // two approaches to the same notable
                    end=Star(5,325,a,b,t.Name);
                    Chain(root,Minor(-109,178,a),Minor(-79,268,a),end);
                    Chain(root,Minor(28,108,b),Minor(95,179,b),Minor(85,262,b),end);
                    break;
                case 4:
                    end=Star(30,281,a,b,t.Name);
                    Chain(root,Minor(0,125,a),Minor(-33,205,a),end);
                    break;
                case 5:
                    end=Star(107,98,a,b,t.Name);
                    Chain(root,Minor(-80,183,a),Minor(3,228,a),Minor(85,185,a),end);
                    break;
                case 6: // trident
                    int stem=Minor(0,158,a);
                    end=Star(0,322,a,b,t.Name);
                    Chain(root,stem,Minor(0,238,a),end);
                    Chain(stem,Minor(110,195,b),Star(110,287,b,a,t.Name+"  ·  "+Label(b)));
                    break;
                default:
                    end=Star(84,305,a,b,t.Name);
                    Chain(root,Minor(-19,159,a),Minor(-67,239,a),Minor(-5,305,a),end);
                    break;
            }
            return end;
        }
    }
}
