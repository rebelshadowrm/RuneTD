using System;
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
        m.Specialize(Builder.Oren,0);
        m.ReturnCargo();
        m.Supply(1);
        m.pack.Add(TowerBase.Arrow);
        Check(r.IsValid(),"ready roster");
        return r;
    }

    public static void Run()
    {
        var offer=new Survey(Contract.Rescue,1,Risk.None);
        var m=Ready().oren;
        Check(new Mastery().Refusal(offer)!=null && m.Refusal(offer)==null,"campaign gate");
        foreach(var bad in new[]{new Survey((Contract)17,1,0),new Survey(Contract.Rescue,0,0),
            new Survey(Contract.Hoist,2,0),new Survey(Contract.Vault,4,0),new Survey(Contract.Sluice,1,(Risk)4)})
            Check(MineDefense.Book(Builder.Oren,m,bad,()=>true)==null && m.Scrap==2,"reject invalid order");
        Check(MineDefense.Book(Builder.Oren,m,offer,()=>false)==null && m.Scrap==2,"failed payment");
        m.stock[4]=0;
        Check(m.Refusal(offer)!=null && m.CanEnter(Contract.Foundry),"free recovery");
        foreach(Contract id in Enum.GetValues(typeof(Contract)))
        {
            for(int bits=0;bits<4;bits++)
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
                int hp=d.HP;
                game.Strike(e,d,false);
                Check(hp-d.HP==(reach ? 10+(bits&2)*2 : 0),"combined risks");
                d.Position=e.Position;
                hp=d.HP;
                game.Strike(e,d,true);
                Check(hp-d.HP==6+(bits&2)*2 && r.IsValid(),"secondary damage");
                Check(route.Prize==tier+1+route.Bonus && route.Experience==tier*25+10*route.Bonus,"price");
            }
        }
        Console.WriteLine("24 site and risk combinations, prices, rejected orders and recovery passed");
    }
}
