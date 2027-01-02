using System;
using System.Linq;
using RuneTD;

static class CheckZones
{
    static void Check(bool pass,string text)
    {
        if (!pass) throw new Exception("Zones: "+text);
    }

    public static void Run(Builder who,Roster roster)
    {
        var m=roster.For(who);
        int root=Guild.Region(who)*4+(who==Builder.Mara || who==Builder.Oren ? 1 : 0);
        int one=Atlas.Nodes[root].Links.Single(i=>Atlas.Nodes[i].Stat!=Focus.Travel);
        int two=Atlas.Nodes[one].Links.Single(i=>i!=root);
        int three=Atlas.Nodes[two].Links.Single(i=>i!=one);
        Check(m.Learn(who,one) && m.Learn(who,two) && m.Learn(who,three),"local damage route");
        var test=new MineDefense(who,m,false,Contract.Spillway);
        Check(test.Place(m.pack.towers[0],new Point(843,435)),"isolated tower");
        test.Start();
        for(int i=0;i<test.CalmTicks;i++) test.Tick();
        var enemy=test.Enemies.Last();
        float before=enemy.Progress;
        test.Tick();
        Check(enemy.BoostTicks==1 && Math.Abs(enemy.Progress-before-1.5f/12f)<0.0001f,"surge speed");
        Check(m.CanEnter(Contract.Spillway) && !m.CanEnter(Contract.Vault),"ordering");
        foreach (var mission in new[]{Contract.Spillway,Contract.Vault})
        {
            bool flood=mission==Contract.Spillway;
            var g=new MineDefense(who,m,false,mission);
            var team=new[]{TowerBase.Arrow,TowerBase.Cannon,TowerBase.Bounce,TowerBase.Vanguard,TowerBase.Chime};
            var places=flood ? new[]{new Point(373,351),new Point(843,435),new Point(610,290),
                new Point(162,529),new Point(284,319)} :
                new[]{new Point(873,354),new Point(323,568),new Point(645,408),
                new Point(1060,516),new Point(944,303)};
            Check(g.Map.Danger==(flood ? Hazard.Surge : Hazard.Eclipse) &&
                g.Map.Check(g.Cart,out _,g.Reversed)!=null &&
                g.Map.Road.Skip(2).Take(9).All(p=>g.Map.Check(p,out var elevation,g.Reversed)==null &&
                    elevation==Surface.Floor),"buildable trail with protected objective");
            for(int i=0;i<team.Length;i++)
            {
                var t=g.Pack.towers.First(item=>item.family==team[i]);
                var p=places[i];
                string reason=g.CheckPlacement(t,p,out var surface);
                Check(reason==null && g.Place(t,p),mission+" placement "+i+" "+reason);
                Check(surface==(i==2 || i==3 || !flood && i==1 ? Surface.Floor : Surface.Ridge),"surface "+mission+" "+i);
            }
            for(int wave=1;wave<=10;wave++)
            {
                Check(!g.HazardActive && g.Clock==0,"fresh hazard");
                int reach=g.Stats(g.At(0).Item).Radius;
                int floor=g.Stats(g.At(2).Item).Radius;
                g.Start();
                for(int tick=0;tick<500;tick++)
                {
                    g.Tick();
                    if (tick==0)
                        Check(g.Enemies.Single().Map==g.Map && g.Enemies[0].Reverse==!flood,"spawn");
                    if (g.Clock==g.CalmTicks && g.Phase==Phase.Fight)
                        Check(g.HazardActive && Math.Abs(reach-g.Stats(g.At(0).Item).Radius-(flood ? 0 : 50+(m.Attribute(who,Aptitude.Precision)/10+m.Increase(Focus.Range))/2.0))<=0.5 &&
                            g.Stats(g.At(2).Item).Radius==floor,"hazard range");
                    if (g.Clock==g.CycleTicks && g.Phase==Phase.Fight)
                        Check(!g.HazardActive && g.Stats(g.At(0).Item).Radius==reach,"hazard ends");
                }
                Check(g.Phase==Phase.Report && g.Cargo>0,who+" "+mission+" wave "+wave+" killed "+g.Kills);
                g.Prepare();
            }
            Check(g.Finished && roster.IsValid() && m.Progress(mission).runs==1 && m.xp==(flood ? 290 : 350),"payout");
            if (flood) Check(!m.Specialize(who,0) && !m.ReturnCargo(),"ledger grants no points");
            else Check(m.ReturnCargo() && !m.ReturnCargo() && m.ExpeditionsUnlocked && roster.IsValid(),"ending");
            Console.WriteLine(who+" "+mission+" clear");
        }
    }
}
