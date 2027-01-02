using System;
using System.Linq;
using RuneTD;

static class CheckSurveys
{
    static void Check(bool ok,string message)
    {
        if (!ok) throw new Exception("Expedition: "+message);
    }

    static Roster Ready()
    {
        var r=new Roster();
        var m=r.oren;
        m.clears=1;
        m.ClaimRescue();
        foreach(var id in new[]{Contract.Hoist,Contract.Sluice,Contract.Foundry,Contract.Spillway,Contract.Vault})
            m.contracts.Add(new ContractRecord{contract=id,runs=1});
        m.ReturnCargo();
        m.Specialize(Builder.Oren,0);
        m.Supply(1);
        m.pack.Add(TowerBase.Arrow);
        Check(r.IsValid(),"ready roster");
        return r;
    }

    static void Fight(MineDefense g)
    {
        g.Start();
        for(int tick=0;tick<500;tick++) g.Tick();
        Check(g.Phase==Phase.Report,"wave ended");
    }

    static void CheckRecovery()
    {
        var r=Ready();
        var m=r.oren;
        m.xp=350;
        foreach(int id in new[]{4,5,Atlas.FirstRoad+12,Atlas.FirstRoad+13,Atlas.FirstRoad+14})
            Check(m.Learn(Builder.Oren,id),"prepare Surveyor passives");
        var offer=new Survey(Contract.Rescue,1,Risk.Reach|Risk.Fury|Risk.Migration);
        bool writable=true;
        Func<bool> save=()=>writable && r.IsValid();
        var g=MineDefense.Book(Builder.Oren,m,offer,save);
        var t=m.pack.towers[0];
        Check(g.Place(t,new Point(320,611)) && g.SavePlan() && m.Scrap==1,"save setup");
        Check(MineDefense.Book(Builder.Oren,m,offer,save)==null && m.Scrap==1,"cannot double book");
        var row=m.ticket.marks[0];
        row.mask=1;
        Check(!r.IsValid(),"unauthorized talent");
        row.mask=0;
        row.x=0;
        Check(!r.IsValid(),"off map");
        row.x=320;
        m.ticket.marks.Add(row);
        Check(!r.IsValid(),"duplicate mark");
        m.ticket.marks.RemoveAt(1);
        writable=false;
        g.Start();
        Check(g.Phase==Phase.Plan && m.ticket.state==Outcome.Ready,"failed write blocks fight");
        writable=true;
        var old=MineDefense.Resume(Builder.Oren,m,save);
        g.Start();
        old.Start();
        Check(old.Phase==Phase.Plan && m.ticket.state==Outcome.Retry,"stale session");
        var planned=g.Plan;
        g=MineDefense.Resume(Builder.Oren,m,save);
        for(int wave=1;wave<=10;wave++)
        {
            Check(g.Plan.Count(wave)==planned.Count(wave),"resume size");
            for(int i=0;i<planned.Count(wave);i++)
                Check(g.Plan.At(wave,i)==planned.At(wave,i),"resume lineup");
        }
        g.Spawned=2;
        Check(g.Route.Has(Risk.Migration) && g.Spawn().Habitat.Site==Contract.Spillway,"resume visitors");
        g.Spawned=0;
        Check(g.RetrySpent && g.XP(t.id)==0 && g.Wave==1 && m.Scrap==1,"interrupted wave");
        g.Start();
        Check(m.ticket.state==Outcome.Defeat && MineDefense.Resume(Builder.Oren,m,save)==null,"no third try");
        for(int i=0;i<500;i++) g.Tick();
        Check(g.Exhausted && m.xp==350 && m.pack.towers.Count==1 && r.IsValid(),"exhaustion");
        g.Prepare();
        Check(g.Phase==Phase.Report,"terminal defeat");

        // Clear the top tier with a late loss, then prove the victory cannot be redeemed twice.
        m.stock[4]=3;
        m.highestTier=2;
        foreach(var rune in new[]{RuneBase.Fireburst,RuneBase.Haste,RuneBase.Payload})
            Check(m.pack.Preview(m.pack.Add(rune).id,t.id).Confirm(),"socket");
        var team=new[]{t,m.pack.Add(TowerBase.Cannon),m.pack.Add(TowerBase.Bounce),
            m.pack.Add(TowerBase.Vanguard),m.pack.Add(TowerBase.Chime)};
        Check(m.pack.Preview(m.pack.Add(RuneBase.Chain).id,team[2].id).Confirm(),"chain");
        var points=new[]{new Point(450,473),new Point(976,510),new Point(560,245),new Point(710,584),new Point(356,469)};
        g=MineDefense.Book(Builder.Oren,m,new Survey(Contract.Rescue,3,Risk.Reach|Risk.Fury),save);
        for(int i=0;i<5;i++) Check(g.Place(team[i],points[i]),"team");
        for(int wave=1;wave<=10;wave++)
        {
            if (wave==9)
            {
                int bank=g.XP(t.id);
                Check(bank>0 && g.Allocate(t,0),"learned");
                for(int i=0;i<4;i++) Check(g.Recall(team[i].id),"recall");
                Fight(g);
                Check(g.Cargo==0 && m.ticket.state==Outcome.Retry && m.xp==350,"late loss");
                g.Prepare();
                Check(g.RetrySpent && g.Wave==9 && g.XP(t.id)==bank && g.Chosen(t)==1 &&
                    g.At(4).HP==g.At(4).MaxHP && g.At(4).WaveDamage==0,"retry restored");
                for(int i=0;i<4;i++) Check(g.Place(team[i],points[i]),"recover");
                Check(g.SavePlan(),"save retry");
                g=MineDefense.Resume(Builder.Oren,m,save);
                Check(g.RetrySpent && g.Count==5 && g.Chosen(t)==1 && g.XP(t.id)==bank,"retry saved");
            }
            Fight(g);
            Check(g.Cargo>0 && r.IsValid() && m.Scrap==(wave==10 ? 6 : 0),"T3 victory wave "+wave);
            g.Prepare();
        }
        Check(g.Finished && g.RetrySpent && m.highestTier==3 && m.xp==445 && m.clears==1 &&
            m.pack.towers.Count==6 && m.pack.towers[5].Rarity==Quality.Rare && m.pack.towers[5].itemLevel==11,
            "top tier result");
        g.Start();
        g.Tick();
        Check(m.ticket.state==Outcome.Victory && MineDefense.Resume(Builder.Oren,m,save)==null &&
            m.Scrap==6 && m.pack.towers.Count==6 && m.xp==445 && m.Refusal(offer)==null,"exactly once");
        Console.WriteLine("Tier 3 late recovery, interruptions, exhaustion, stale checkpoints and payouts passed");
    }

    static void Plans()
    {
        var a=new WavePlan(Contract.Foundry,1,4);
        var b=new WavePlan(Contract.Foundry,2,4);
        Check(Enumerable.Range(3,8).Any(w=>a.Count(w)!=b.Count(w) ||
            Enumerable.Range(0,a.Count(w)).Any(i=>a.At(w,i)!=b.At(w,i))),"repeat visit variety");
        foreach (Contract site in Enum.GetValues(typeof(Contract)))
        foreach (int level in new[]{1,20,40,60})
        for(int seed=1;seed<=32;seed++)
        {
            bool migration=seed%2==0;
            var plan=new WavePlan(site,seed,level,migration);
            var again=new WavePlan(site,seed,level,migration);
            int total=0;
            for(int wave=1;wave<=10;wave++)
            {
                int spent=0,elite=0,boss=0;
                for(int j=0;j<plan.Count(wave);j++)
                {
                    var role=plan.At(wave,j);
                    Check(role==again.At(wave,j),"repeatable seed");
                    spent+=WavePlan.Cost(role);
                    if (role==SpawnRole.Elite) elite++;
                    if (role==SpawnRole.Leader)
                    {
                        boss++;
                        Check(j==plan.Count(wave)-1,"leader last");
                    }
                    if (role==SpawnRole.Visitor) Check(migration,"guest rule");
                }
                Check(spent==plan.Budget(wave) && elite<=1,"wave budget and cap");
                Check(boss==(wave==10 || site!=Contract.Rescue && wave==5 ? 1 : 0),"boss gate");
                total+=elite;
            }
            Check(total==level/20,"zone elite limit");
        }
    }

    public static void Run()
    {
        Plans();
        var offer=new Survey(Contract.Rescue,1,Risk.None);
        var m=Ready().oren;
        Check(new Mastery().Refusal(offer)!=null && m.Refusal(offer)==null,"campaign gate");
        foreach(var bad in new[]{new Survey((Contract)17,1,0),new Survey(Contract.Rescue,0,0),
            new Survey(Contract.Hoist,2,0),new Survey(Contract.Vault,4,0),new Survey(Contract.Sluice,1,(Risk)8)})
            Check(MineDefense.Book(Builder.Oren,m,bad,()=>true)==null && m.Scrap==2,"reject invalid order");
        Check(MineDefense.Book(Builder.Oren,m,offer,()=>false)==null && m.Scrap==2,"failed payment");
        m.stock[4]=0;
        Check(m.Refusal(offer)!=null && m.CanEnter(Contract.Foundry),"free recovery");
        foreach(Contract id in Enum.GetValues(typeof(Contract)))
        {
            for(int bits=0;bits<8;bits++)
            {
                var r=Ready();
                m=r.oren;
                m.highestTier=2;
                m.stock[4]=3;
                int tier=1+bits%3;
                var route=new Survey(id,tier,(Risk)bits);
                int writes=0;
                var game=MineDefense.Book(Builder.Oren,m,route,()=>{ writes++; return true; });
                Check(game.Paid && writes==1 && m.Scrap==3-tier && game.Mission==id,"entry");
                Check(game.Place(m.pack.towers[0],id==Contract.Spillway ? new Point(373,351) :
                    id==Contract.Vault ? new Point(873,354) : new Point(510,222)),"place");
                game.Spawned=2;
                var visitor=game.Spawn();
                var native=Habitat.For(id);
                Check(visitor.Habitat.Site==((bits&4)!=0 ? native.Guest : id),"pool selection");
                if ((bits&4)!=0) Check(visitor.Attack==Attack.Spit && visitor.Element==visitor.Habitat.Shooter.Signature.Type &&
                    visitor.Resistance(visitor.Habitat.Affinity)==visitor.Habitat.Resistance,"visitor damage");
                game.Spawned=0;
                game.Start();
                game.Tick();
                var e=game.Enemies[0];
                var d=game.At(0);
                e.Attack=Attack.Spit;
                d.Position=new Point(e.Position.X+285,e.Position.Y);
                bool reach=(bits&1)!=0;
                Check(e.Reaches(d)==reach && e.MaxHealth==(new[]{8,15,19,23,25,28}[(int)id]*(100+tier*15)+99)/100,"reach or health");
                e.Attack=Attack.Slash;
                d.Position=new Point(e.Position.X+180,e.Position.Y);
                d.Surface=Surface.Ridge;
                Check(!e.Reaches(d),"melee ridge");
                d.Surface=Surface.Floor;
                Check(e.Reaches(d)==reach,"melee range");
                // Isolate risk scaling from the native move's element.
                e.Element=Element.Physical;
                int power=e.Move.Power;
                int hp=d.HP;
                game.Strike(e,d,false);
                Check(hp-d.HP==(reach ? power+(bits&2)*2 : 0),"combined risks");
                d.Position=e.Position;
                hp=d.HP;
                game.Strike(e,d,true);
                Check(hp-d.HP==(power+1)/2+(bits&2)*2 && r.IsValid(),"secondary damage");
                Check(route.Prize==tier+1+route.Bonus && route.Experience==tier*25+10*route.Bonus,"price");
            }
        }
        var model=Ready();
        var test=new MineDefense(Builder.Oren,model.oren,false,Contract.Foundry);
        var arrow=test.Pack.towers[0];
        var fire=test.Pack.Add(RuneBase.Fireburst);
        Check(test.Pack.Preview(fire.id,arrow.id).Confirm() && test.Place(arrow,new Point(510,222)),"fire shot");
        var kiln=test.Spawn();
        var w=test.Stats(arrow);
        test.ImpactShot(test.At(0),kiln,w,10);
        Check(kiln.MaxHealth-kiln.Health==Defenses.AfterResistance(w.Hit+10,12) &&
            kiln.Resistance(Element.Lightning)==0,"native resistance");
        Check(Defenses.AfterResistance(100,95,10,20)==45 &&
            Defenses.AfterResistance(100,95,10,20,false)==25 &&
            Defenses.AfterResistance(100,10,20,50)==110,"resistance order");
        CheckRecovery();
        Console.WriteLine("48 site and risk combinations, prices, rejected orders and recovery passed");
    }
}
