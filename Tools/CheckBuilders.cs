using System;
using System.Linq;
using RuneTD;

static class CheckBuilders
{
    static void Expect(bool ok,string message)
    {
        if (!ok) throw new Exception("Builders: "+message);
    }

    static void Echo(bool cadence)
    {
        var g=new MineDefense(Builder.Hag,new Mastery());
        var arrow=g.Pack.towers[0];
        var bell=g.Pack.Add(TowerBase.Chime);
        if (cadence)
            foreach(var item in new[]{arrow,bell})
                Expect(g.Pack.Preview(g.Pack.Add(RuneBase.Cadence).id,item.id).Confirm(),"Cadence");
        Expect(g.Place(arrow,new Point(510,222)) && g.Place(bell,new Point(598,290)),"Deploy");
        var d=g.At(0);
        var source=g.At(1);
        var e=new Crawler { Health=100,MaxHealth=100,Progress=5,Attack=Attack.Slash };
        g.Enemies.Add(e);
        g.Resolve(d,e,g.Stats(arrow));
        d.HP-=14;
        g.ApplyAid(source,d,4,3);
        for(int n=0;n<20;n++) g.PulseEffects();
        int extra=cadence ? 4 : 2;
        Expect(e.Health==96-extra && d.Ward==3+extra && d.HP==d.MaxHP-10+extra &&
            source.WaveAid==4+extra && g.PendingEchoes==0,"Damage, ward and healing duration");
        d.Ward=0;
        int before=d.HP;
        g.Strike(e,d,false);
        Expect(d.Debt==5 && d.HP==before-5,"Half stagger");
        e.Health=0;
        for(int n=0;n<10;n++) g.PulseEffects();
        Expect(d.Debt==(cadence ? 0 : 2),"Pay debt faster");
        for(int n=0;n<30;n++) g.PulseEffects();
        Expect(d.WaveTaken==10 && d.HP==before-10 && d.Debt==0 && g.PendingEchoes==0,"No extra debt or feedback");
        Expect(d.Meter.damage[(int)Delivery.Fateweave]==extra && d.Meter.Total==4+extra &&
            d.Meter.direct==5 && d.Meter.delayed==5 && source.Meter.healed==4+extra,"Fateweave attribution");
        e.Health=100;
        g.Resolve(d,e,g.Stats(arrow));
        g.ApplyAid(source,d,4,3);
        e.Health=0;
        d.HP=0;
        g.PulseEffects();
        Expect(g.PendingEchoes==0 && d.HP==0,"Early removal");
    }

    public static void Run()
    {
        var book=new Characters();
        Expect(book.Create("Aster",Builder.Hag,()=>true),"First Hag");
        var first=book.Current;
        first.progress.pack.Add(TowerBase.Arrow);
        first.progress.xp=50;
        Expect(book.Create("Birch",Builder.Hag,()=>true) && book.IsValid(),"Two Hags");
        Expect(book.Current.progress.Level==1 && book.Current.progress.pack.towers.Count==0,"Independent gear and XP");
        Expect(!book.Create(" aster ",Builder.Cantor,()=>true) && !book.Create("C",Builder.Hag,()=>false),"Collision and failed write");
        Expect(!book.Delete(first.id,()=>true) && !book.Delete(book.selected,()=>false) && book.entries.Count==2,"Safe delete");
        Expect(book.Delete(book.selected,()=>true) && book.Current==first && book.IsValid(),"Survivor");
        var roster=new Roster();
        foreach(var who in Guild.Order)
        {
            var m=roster.For(who);
            int node=Guild.Region(who)*4;
            Expect(m.Points==0 && !m.ClaimRescue() && !m.Learn(who,node),"Locked");
            m.clears=1;
            Expect(!m.Workshop && !m.ClaimRescue(()=>false) && m.AwaitingPell && m.xp==0 &&
                m.stock.All(n=>n==0),"Failed rescue write rolls back");
            Expect(m.ClaimRescue() && !m.ClaimRescue() && m.Level==2 && m.Points==1,"One level");
            Expect(!m.Learn(who,node+3) && m.Learn(who,node+1) && !m.Learn(who,node) && roster.IsValid(),"Connected entry");
            Expect(m.Workshop && m.stock.SequenceEqual(new[]{1,1,0,0,0}),"First crystal");
            var second=new MineDefense(who,m,false,Contract.Hoist);
            Gear gear=who==Builder.Hag ? (Gear)m.pack.Add(RuneBase.Fireburst) : m.pack.Add(TowerBase.Arrow);
            Expect(second.PreviewCraft(gear,SupplyKind.Ink).Confirm(roster.IsValid) &&
                second.PreviewCraft(gear,SupplyKind.Pin).Confirm(roster.IsValid) &&
                gear.rolls.Length==2 && gear.Rarity==Quality.Magic && m.stock.All(n=>n==0),
                "Craft before Foundry");
            m.stock[(int)SupplyKind.Scrap]=2;
            Expect(second.PreviewCraft(gear,SupplyKind.Scrap)==null && gear.Rarity==Quality.Magic &&
                m.Scrap==2,"No magic downgrades on towers or runes");
            m.xp+=50;
            Expect(!m.Learn(who,node+1) && m.Learn(who,node+3) && roster.IsValid(),"Branch");
        }
        Expect(Guild.Order.Select(roster.For).Distinct().Count()==6,"Separate builders");
        roster.hag.passives=1;
        Expect(!roster.IsValid(),"Disconnected profile");
        Echo(false);
        Echo(true);
        Console.WriteLine("Six profiles, connected paths, capped stagger and periodic effects passed");
    }
}
