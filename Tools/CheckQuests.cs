using System;
using RuneTD;

static class CheckQuests
{
    static void Check(bool ok,string text)
    {
        if (!ok) throw new Exception("Quest: "+text);
    }

    public static void Run()
    {
        foreach(var builder in Guild.Order)
            for(int i=0;i<2;i++)
            {
                var roster=new Roster();
                var m=roster.For(builder);
                m.clears=1;
                m.ClaimRescue();
                Check(!m.Specialize(builder,i) && !m.ReturnCargo(),"premature claim");
                foreach(var id in new[]{Contract.Hoist,Contract.Sluice,Contract.Foundry,Contract.Spillway})
                    m.contracts.Add(new ContractRecord {contract=id,runs=1});
                Check(m.NeedsTraining && !m.Specialize(builder,2) && m.Specialize(builder,i) &&
                    !m.Specialize(builder,1-i) && !m.ReturnCargo() && roster.IsValid(),"specialize once");
                var g=new MineDefense(builder,m);
                var t=g.Pack.towers[0];
                var bell=g.Pack.Add(TowerBase.Chime);
                Check(g.Place(t,new Point(510,222)) && g.Place(bell,new Point(598,290)),"positions");
                var d=g.At(0);
                var e=new Crawler { Health=100,MaxHealth=100,Progress=5,Attack=Attack.Slash };
                g.Enemies.Add(e);
                var w=g.Stats(t);
                bool result=false;
                switch(m.discipline)
                {
                    case Discipline.Stonework: result=d.MaxHP==48; break;
                    case Discipline.Shatter: result=g.Stats(g.Pack.Add(TowerBase.Cannon)).Splash==161; break;
                    case Discipline.Watch: result=w.Radius==230; break;
                    case Discipline.Crossfire:
                        d.Shots=3;
                        g.Resolve(d,e,w);
                        result=e.Health==88;
                        break;
                    case Discipline.Bulwark:
                        g.Strike(e,d,false);
                        result=d.HP==d.MaxHP-7;
                        break;
                    case Discipline.Rally:
                        result=g.PulseTicks==4 && g.ExtraHealth(g.Pack.Add(TowerBase.Vanguard),0)==40;
                        break;
                    case Discipline.FirstFlight:
                        g.Resolve(d,e,w);
                        result=e.Health==77;
                        break;
                    case Discipline.Fork: result=w.Bounces==1; break;
                    case Discipline.Blight:
                        g.Resolve(d,e,w);
                        for(int tick=0;tick<20;tick++) g.PulseEffects();
                        result=e.Health==90;
                        break;
                    case Discipline.Mending:
                        d.HP-=16;
                        g.ApplyAid(g.At(1),d,4,3);
                        for(int tick=0;tick<20;tick++) g.PulseEffects();
                        result=d.HP==d.MaxHP-6 && d.Ward==9;
                        break;
                    case Discipline.Hymn:
                        g.Clock=30;
                        d.HP-=10;
                        g.PulseEffects();
                        result=d.HP==d.MaxHP-5;
                        break;
                    case Discipline.Chorus:
                        g.Start();
                        g.Tick();
                        result=d.Ward==8;
                        break;
                }
                Check(result,m.discipline+" effect");
                m.contracts.Add(new ContractRecord {contract=Contract.Vault,runs=1});
                Check(!m.ExpeditionsUnlocked && m.ReturnCargo() && !m.ReturnCargo() && m.ExpeditionsUnlocked &&
                    m.Points==2 && m.Learn(builder,Guild.Region(builder)*4) &&
                    m.Learn(builder,Guild.Region(builder)*4+1) && roster.IsValid(),"bank and spend bonus");
                m.discipline=Quests.Path((Builder)(((int)builder+1)%6),i);
                Check(!roster.IsValid(),"foreign specialization");
            }
        Console.WriteLine("12 specialization effects, order and one-time campaign rewards passed");
    }
}
