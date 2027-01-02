using System;
using System.Linq;
using RuneTD;

static class CheckContracts
{
    static void Check(bool pass,string reason)
    {
        if (!pass) throw new Exception("Contracts: "+reason);
    }

    static void Formation(MineDefense g)
    {
        Check(g.Place(g.Pack.towers[0],new Point(450,473)) &&
            g.Place(g.Pack.towers[1],new Point(976,510)) &&
            g.Place(g.Pack.towers[2],new Point(560,245)), "Hoist positions");
    }

    public static void Run(Builder who)
    {
        var roster=new Roster();
        var m=roster.For(who);
        Check(!m.CanEnter(Contract.Hoist),"Early access");
        m.clears=1;
        Check(m.ClaimRescue() && m.Learn(who,Guild.Region(who)*4),"Entry");
        Check(!m.CanEnter(Contract.Sluice),"Sluice gate");
        Check(!m.CanEnter(Contract.Foundry) && m.TakeJob(true,()=>true) && m.TakeJob(false,()=>true),"parallel jobs");
        var arrow=m.pack.Add(TowerBase.Arrow);
        // Loot uses the first tower ID. Keep bag occupancy stable for the Foundry crafting fixture.
        arrow.id="0012abc"+arrow.id.Substring(7);
        m.pack.Add(TowerBase.Cannon);
        var bounce=m.pack.Add(TowerBase.Bounce);
        var chain=m.pack.Add(RuneBase.Chain);
        var fire=m.pack.Add(RuneBase.Fireburst);
        Check(m.pack.Preview(fire.id,arrow.id).Confirm(),"Gear");
        var g=new MineDefense(who,m,false,Contract.Hoist);
        Check(g.Count==0 && g.Level(arrow)==1 && g.Cart.X==MineMap.Road[0].X,"New approach");
        Formation(g);
        g.Start();
        g.Tick();
        Check(g.Enemies.Single().Reverse && g.Enemies.Single().Position.X>1100,"Right entry");
        for(int i=0;i<450;i++) g.Tick();
        Check(g.Cargo>0 && m.xp==55 && m.Progress(Contract.Hoist).paid==1 && m.paidThrough==0,"First reward");
        int gold=m.Coins;
        Check(g.WaveGold>0 && gold==20+g.WaveGold,"Kill gold");
        int rats=m.rats;
        Check(rats>0 && rats<Mastery.RatGoal,"partial bounty");
        int count=m.pack.towers.Count;
        var replay=new MineDefense(who,m,false,Contract.Hoist);
        Formation(replay);
        replay.Start();
        for(int i=0;i<450;i++) replay.Tick();
        Check(m.Coins==gold && replay.WaveGold==0,"No duplicate kill gold");
        Check(rats==m.rats && m.xp==55 && replay.BuilderXP==0 && m.pack.towers.Count==count,"Restart cannot pay twice");
        replay.Prepare();
        var tank=m.pack.towers.First(t=>t.family==TowerBase.Vanguard);
        Check(replay.Place(tank,new Point(710,584)),"Fourth base");
        for(int wave=2;wave<=10;wave++)
        {
            if (wave==2 || wave==3)
            {
                replay.Spawned=2;
                var rat=replay.Spawn();
                replay.Spawned=0;
                Check(rat.RangedBody && !rat.Hateful && rat.Element==(wave==2 ? Element.Physical : Element.Fire),
                    "Swarm before fire");
                if (wave==3)
                {
                    var shock=m.pack.runes.Single(r=>r.family==RuneBase.Shock);
                    Check(shock.Rarity==Quality.Magic && Forge.Valid(shock) && shock.Bonus(Stat.FireWard)==16,
                        "Magic rune with fire defense");
                }
            }
            int xp=m.xp;
            replay.Start();
            bool boss=false;
            for (int i=0;i<500;i++)
            {
                replay.Tick();
                boss|=replay.Enemies.Any(e=>e.Boss);
            }
            if (replay.Cargo==0) Console.WriteLine("Loss with "+replay.Kills+" kills and HP "+string.Join("/",replay.Records.Select(d=>d.HP)));
            Check(replay.Cargo>0 && replay.Phase==Phase.Report,"Hoist "+who+" wave "+wave);
            Check(boss==(wave%5==0) && m.xp==xp+(boss ? 10 : 5),"Boss and XP");
            if (wave==3)
            {
                var haste=m.pack.runes.First(r=>r.family==RuneBase.Haste);
                int old=replay.Stats(arrow).Interval;
                Check(m.pack.Preview(haste.id,arrow.id).Confirm() && replay.Stats(arrow).Interval<old &&
                    m.pack.Equipped(arrow.id,Socket.Type)==fire,"Separate Augment");
            }
            replay.Prepare();
        }
        Check(replay.Finished && m.xp==110 && m.clears==1 && m.Progress(Contract.Hoist).runs==1 &&
            m.Progress(Contract.Hoist).paid==0 && roster.IsValid(),"Persistent outcome");
        Check(m.CanEnter(Contract.Sluice) && m.CanEnter(Contract.Foundry) && !m.CanEnter(Contract.Spillway),"fork");
        FoundryFirst(who);
        var alternate=new Mastery {rescued=true,clears=1};
        alternate.contracts.Add(new ContractRecord {contract=Contract.Hoist,runs=1});
        alternate.contracts.Add(new ContractRecord {contract=Contract.Foundry,runs=1});
        Check(alternate.ValidContracts() && !alternate.CanEnter(Contract.Spillway),"foundry first");
        int stock=m.crystals;
        Check(!m.TakeJob(true,()=>false) && m.crystals==stock && m.hunt==Mastery.Job.Ready &&
            m.TakeJob(true,()=>true) && m.crystals==stock+1 && !m.TakeJob(true,()=>true),"claim once");
        Console.WriteLine(who+" East Hoist clear, "+m.xp+" XP");
        Check(m.Learn(who,Guild.Region(who)*4+1),"Spend Hoist level");
        Check(m.pack.Preview(chain.id,bounce.id).Confirm(),"Chain on Bounce");
        Sluice(who,roster,arrow,tank);
    }

    static void FoundryFirst(Builder who)
    {
        var m=new Mastery {clears=1};
        m.ClaimRescue();
        m.contracts.Add(new ContractRecord {contract=Contract.Hoist,runs=1});
        m.xp+=60;
        m.Learn(who,Guild.Region(who)*4);
        m.Learn(who,Guild.Region(who)*4+1);
        var arrow=m.pack.Add(TowerBase.Arrow);
        // Loot uses the first tower ID. Keep bag occupancy stable for the Foundry crafting fixture.
        arrow.id="0012abc"+arrow.id.Substring(7);
        m.pack.Add(TowerBase.Cannon);
        var bounce=m.pack.Add(TowerBase.Bounce);
        var tank=m.pack.Add(TowerBase.Vanguard);
        m.pack.Preview(m.pack.Add(RuneBase.Fireburst).id,arrow.id).Confirm();
        m.pack.Preview(m.pack.Add(RuneBase.Haste).id,arrow.id).Confirm();
        m.pack.Preview(m.pack.Add(RuneBase.Chain).id,bounce.id).Confirm();
        m.TakeJob(false,()=>true);
        var g=new MineDefense(who,m,false,Contract.Foundry);
        Formation(g);
        Check(g.Place(tank,new Point(710,584)),"Foundry first setup");
        for(int wave=1;wave<=10;wave++)
        {
            if (wave==4)
            {
                var rare=m.pack.towers.First(t=>t.family==TowerBase.Arrow && t.Rarity==Quality.Rare);
                // Prove the route at the gear floor independently of random affix rolls.
                rare.rolls=Array.Empty<Affix>();
                Check(g.Place(rare,new Point(356,469)),"Fifth tower from the Foundry");
            }
            g.Start();
            for(int i=0;i<500;i++) g.Tick();
            Check(g.Cargo>0 && g.Phase==Phase.Report,"Foundry first "+who+" wave "+wave);
            g.Prepare();
        }
        Check(!m.CanEnter(Contract.Spillway) && m.salvage==Mastery.Job.Ready &&
            m.TakeJob(false,()=>true) && !m.TakeJob(false,()=>true) && m.xp==220,"slag sample");
    }

    static void Sluice(Builder who,Roster roster,TowerItem arrow,TowerItem tank)
    {
        var m=roster.For(who);
        var g=new MineDefense(who,m,false,Contract.Sluice);
        Formation(g);
        Check(g.Place(tank,new Point(710,584)) && !g.Reversed,"Sluice entry");
        for (int wave=1;wave<=10;wave++)
        {
            if (wave==2)
            {
                var chime=m.pack.towers.First(t=>t.family==TowerBase.Chime);
                Check(g.Place(chime,new Point(356,469)) && g.Count==5,"Full roster");
            }
            if (wave==4)
            {
                var spare=m.pack.towers.First(t=>t.family==TowerBase.Arrow && t!=arrow);
                int xp=g.XP(arrow.id);
                Check(xp>0 && !g.Place(spare,new Point(93,193)) && !g.Swap(arrow,tank),"No sixth slot");
                Check(g.Swap(arrow,spare) && g.At(0).Item==spare && g.At(0).Surface==Surface.Ridge &&
                    g.At(0).Position.X==450 && g.Level(spare)==1 && g.Count==5,"Reserve takes position");
                Check(!g.Swap(arrow,spare) && g.Swap(spare,arrow) && g.XP(arrow.id)==xp,"Restore slot");
            }
            if (wave==6)
            {
                var mod=m.pack.runes.First(r=>r.family==RuneBase.Payload);
                var preview=g.Project(arrow,0,mod);
                var old=g.Stats(arrow);
                Check(old.Hit*2==preview.Hit && preview.Interval>old.Interval && m.pack.Preview(mod.id,arrow.id).Confirm() &&
                    g.Stats(arrow).Hit==preview.Hit && g.Stats(arrow).Interval==preview.Interval &&
                    m.pack.Equipped(arrow.id,Socket.Type)!=null && m.pack.Equipped(arrow.id,Socket.Augment)!=null &&
                    m.pack.Equipped(arrow.id,Socket.Modification)==mod,"Mod tradeoff");
            }
            g.Start();
            if (wave==4) Check(!g.Swap(arrow,m.pack.towers.First(t=>t.family==TowerBase.Arrow && t!=arrow)),"Fight swap");
            for (int i=0;i<500;i++) g.Tick();
            if (g.Cargo==0)
                Console.WriteLine("LOSS "+who+" Chime "+string.Join("/",g.At(4).Item.rolls.Select(r=>r.Description))+" kills "+g.Kills);
            Check(g.Cargo>0 && g.Phase==Phase.Report && m.xp==110+wave*5+wave/5*5,"Sluice "+who+" wave "+wave);
            g.Prepare();
        }
        Check(g.Finished && m.Progress(Contract.Sluice).runs==1 && roster.IsValid(),"Sluice reward");
        var drops=new Loot(arrow.id,1,Contract.Sluice);
        int size=m.pack.towers.Count+m.pack.runes.Count;
        drops.Bank(m.pack,5);
        Check(drops.Guarantees.Count==0 && size==m.pack.towers.Count+m.pack.runes.Count,"Covered rewards");
        Console.WriteLine(who+" Sluice clear, "+m.xp+" XP");
        Foundry(who,roster,arrow,tank);
        CheckZones.Run(who,roster);
    }

    static void Foundry(Builder who,Roster roster,TowerItem arrow,TowerItem tank)
    {
        var m=roster.For(who);
        var g=new MineDefense(who,m,false,Contract.Foundry);
        Formation(g);
        Check(g.Place(tank,new Point(710,584)) &&
            g.Place(m.pack.towers.First(t=>t.family==TowerBase.Chime),new Point(356,469)),"Foundry deployment");
        Check(m.Workshop && g.PreviewCraft(arrow,SupplyKind.Ink)!=null,"Pell opened the workshop");
        var tree=arrow.tree;
        var id=arrow.id;
        var fire=m.pack.Equipped(id,Socket.Type);
        for(int wave=1;wave<=10;wave++)
        {
            if(wave==2)
            {
                Check(m.Workshop && m.stock.SequenceEqual(new[]{2,2,1,1,2}),"Unlock supplies");
                Check(g.PreviewCraft(arrow,SupplyKind.Scrap)==null && g.PreviewCraft(arrow,SupplyKind.Seal)==null &&
                    g.PreviewCraft(new Inventory().Add(TowerBase.Arrow),SupplyKind.Ink)==null,"Wrong step or item");
                var cancel=g.PreviewCraft(arrow,SupplyKind.Ink);
                cancel.Cancel();
                Check(!cancel.Confirm(()=>true) && m.stock[0]==2 && arrow.rolls.Length==0,"Cancel");
                Check(!g.PreviewCraft(arrow,SupplyKind.Ink).Confirm(()=>false) && m.stock[0]==2 &&
                    arrow.rolls.Length==0 && arrow.refits==0,"Write failure rollback");
                var stale=g.PreviewCraft(arrow,SupplyKind.Ink);
                Check(stale.Result.rolls[0].Description==cancel.Result.rolls[0].Description,"Cannot fish for rerolls");
                for(int k=0;k<4;k++)
                {
                    Check(g.PreviewCraft(arrow,SupplyKind.Scrap)==null && m.Scrap==2,
                        "No rare downgrade or scouring");
                    var order=g.PreviewCraft(arrow,(SupplyKind)k);
                    var after=order.Result;
                    Check(order.Confirm(roster.IsValid) && !order.Confirm(()=>true) && !stale.Confirm(()=>true) &&
                        arrow.rolls.Length==k+1 && m.stock[k]==(k<2 ? 1 : 0) && arrow.refits==k+1 &&
                        arrow.rolls[k].Description==after.rolls[k].Description,"One preview, one charge");
                }
                Check(arrow.Rarity==Quality.Rare && g.Stats(arrow).Hit>g.Stats(arrow,true).Hit &&
                    g.PreviewCraft(arrow,SupplyKind.Ink)==null,"Full, boosted weapon");
                Check(!g.PreviewCraft(arrow,SupplyKind.Scrap).Confirm(()=>false) && m.stock[4]==2 &&
                    m.stock[3]==0 && arrow.rolls.Length==4,"Repair failure rollback");
                Check(g.PreviewCraft(arrow,SupplyKind.Scrap).Confirm(roster.IsValid) && m.stock[4]==0 &&
                    m.stock[3]==1 && g.PreviewCraft(arrow,SupplyKind.Scrap)==null,"Exact repair price");
                Check(g.PreviewCraft(arrow,SupplyKind.Crest).Confirm(roster.IsValid) && arrow.id==id &&
                    arrow.tree==tree && fire.towerId==id,"Preserve item");
                var visit=new MineDefense(who,m,false,Contract.Foundry);
                Formation(visit);
                visit.Start();
                for(int i=0;i<500;i++) visit.Tick();
                Check(visit.Cargo>0 && visit.Phase==Phase.Report && m.stock.SequenceEqual(new[]{1,1,0,0,0}) && m.xp==175,"No repeat kit");
            }
            if(wave==3)
            {
                var order=g.PreviewCraft(fire,SupplyKind.Ink);
                Check(order!=null && order.Confirm(roster.IsValid) && fire.rolls.Length==1 && fire.towerId==id,"Rune craft");
            }
            if(wave==4) Check(m.pack.towers.Concat(m.sorted.towers).Any(t=>t.family==TowerBase.Arrow && t.itemLevel>=4 &&
                t.Rarity==Quality.Rare),"Dropped rare");
            g.Start();
            Check(g.PreviewCraft(fire,SupplyKind.Pin)==null,"Combat lock");
            for(int i=0;i<500;i++) g.Tick();
            Check(g.Cargo>0 && g.Phase==Phase.Report,"Foundry "+who+" wave "+wave);
            g.Prepare();
        }
        Check(g.Finished && m.xp==230 && m.Progress(Contract.Foundry).runs==1 && roster.IsValid(),"Foundry finish");
        Console.WriteLine(who+" Foundry clear, "+m.xp+" XP");
    }
}
