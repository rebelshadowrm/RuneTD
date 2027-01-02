using System;
using System.Linq;
using RuneTD;

static class CheckExpedition
{
    static void Assert(bool condition, string label)
    {
        if (!condition) throw new Exception(label);
    }

    static void Fight(Expedition game, int transfer)
    {
        game.Start();
        while (game.Phase == Phase.Fight && game.Second < 90)
        {
            if (game.Second == transfer) game.Focus(game.At(2));
            game.Tick();
        }
        Assert(game.Phase == Phase.Report,"Wave did not end");
        int xp = game.Mastery.xp;
        game.Tick();
        game.Start();
        Assert(game.Mastery.xp == xp && game.Phase == Phase.Report,"Duplicate reward");
    }

    static void OpeningMatrix()
    {
        int[,,] expected = {{{1,2,3},{1,2,3}},{{0,1,2},{2,2,3}}};
        int[] transfers = {-1,0,20};
        for (int b = 0; b < 2; b++)
        for (int p = 0; p < 2; p++)
        for (int s = 0; s < 3; s++)
        {
            var g = new Expedition((Builder)b,new Mastery());
            g.Start();
            Assert(g.Phase == Phase.Plan && !g.Place(3,Role.Watch),"Opening restrictions");
            g.Place(1-p,Role.Watch);
            g.Place(p,Role.Watch);
            g.Socket(g.Lit,Rune.Ember);
            Assert(g.Lit.Site==p && g.Lit.Rune==Rune.None && g.Towers.Count==2,"Placement");
            Fight(g,transfers[s]);
            string label = $"{g.Builder} {Expedition.Sites[p]} transfer={transfers[s]} cargo={g.Cargo}";
            Assert(g.Cargo == expected[b,p,s],label);
            Console.WriteLine(label);
        }
    }

    static void Run(Builder builder)
    {
        var roster = new Roster();
        var m = roster.For(builder);
        var game = new Expedition(builder,m);
        game.Place(0,Role.Watch);
        Fight(game,20);
        var spare = game.Lit;
        int prior = spare.XP;
        game.Advance();
        Assert(prior>0 && spare.XP==prior && game.Cargo==3,"Intermission");
        game.Place(1,Role.Watch);
        game.Place(3,Role.Chime);
        game.Place(4,Role.Vanguard);
        Assert(game.Towers.Count==5 && !game.Place(4,Role.Watch) && !game.Place(5,Role.Watch),"Five sites");
        game.Socket(game.At(4),Rune.Ember);
        game.Socket(game.At(2),Rune.Ember);
        game.Socket(game.At(3),Rune.Lens);
        Assert(game.At(4).Rune==Rune.None,"Duplicate rune");
        for (int wave = 1; wave <= 2; wave++)
        {
            game.Focus(game.At(0));
            game.Start();
            game.Socket(game.At(3),Rune.Ember);
            Assert(game.At(3).Rune==Rune.Lens,"Socket during combat");
            Fight(game,game.Wave.Side[0]-1);
            Assert(game.Cargo>0 && game.Final==(wave==2),"Full defense");
            if (!game.Final) game.Advance();
        }
        Assert(game.At(4).Guarded>0 && game.At(3).Aid>0 && game.At(0).Level>1,"Role play");
        foreach(var t in game.Towers)
        {
            int bonus = t.Role==Role.Watch ? t.Damage : t.Role==Role.Chime ? t.Aid : t.Guarded;
            Assert(t.XP==t.Guarded+t.Aid+t.Damage+2*bonus,"XP attribution");
        }
        Assert(game.Towers.Sum(t=>t.Kills)>=game.Kills,"Kill totals");
        int points = m.Points;
        Assert(points>=2,"Builder did not level");
        m.Train(true);
        for (int i=0;i<points;i++) m.Train(false);
        Assert(m.force==1 && m.insight==points-1 && m.Points==0,"Talent spending");
        var retry = new Expedition(builder,m);
        Assert(retry.Lit.XP==0 && retry.Index==0 && retry.Mastery.Level>1,"Progress lifetimes");
        Console.WriteLine($"{builder} victory, {m.xp} builder XP, {game.Cargo} cargo");
    }

    static void InventoryRules()
    {
        var roster = new Roster();
        var pack = roster.mara.pack;
        var items = Enumerable.Range(0, 6).Select(i => pack.Add(TowerBase.Arrow)).ToArray();
        var field = new Deployment(pack);
        Assert(field.Deploy(items[0].id, 0) && !field.Deploy(items[0].id, 1), "Duplicate deployment");
        Assert(!field.Deploy(roster.oren.pack.Add(TowerBase.Arrow).id, 1), "Borrowed tower");
        for (int i=1; i<5; i++) Assert(field.Deploy(items[i].id,i), "Deploy");
        Assert(!field.Deploy(items[5].id,5) && !field.Deploy(items[5].id,1), "Five active");
        field.Credit(items[0].id,60);
        Assert(field.Recall(items[0].id) && field.Deploy(items[5].id,0), "Substitute");
        field.Credit(items[0].id,60);
        Assert(field.XP(items[5].id)==0 && field.XP(items[0].id)==60, "Map XP followed slot");
        Assert(field.Recall(items[5].id) && field.Deploy(items[0].id,0) && field.XP(items[0].id)==60,
            "Reposition erased XP");
        Assert(new Deployment(pack).XP(items[0].id)==0, "XP crossed maps");
        var fire = pack.Add(RuneBase.Fireburst);
        var chain = pack.Add(RuneBase.Chain);
        var cadence = pack.Add(RuneBase.Cadence);
        string a = items[0].id, b = items[1].id;
        Assert(pack.Preview(fire.id,a).Confirm() && pack.Preview(cadence.id,b).Confirm(), "Equip slots");
        var stale = pack.Preview(fire.id,b);
        Assert(pack.Preview(chain.id,b).Confirm() && !stale.Confirm(), "Stale transfer");
        var preview = pack.Preview(fire.id,b);
        Assert(preview.Displaced==chain && fire.towerId==a && chain.towerId==b, "Preview mutated sockets");
        Assert(preview.Confirm() && !preview.Confirm() && chain.towerId=="" && fire.towerId==b &&
            cadence.towerId==b && roster.IsValid(), "Move and replace");
        Assert(pack.Preview(fire.id,"").Confirm() && fire.towerId=="", "Unequip");
        chain.towerId=b;
        fire.towerId=b;
        Assert(!roster.IsValid(), "Conflicting rune owners");
        fire.towerId="missing";
        Assert(!roster.IsValid(), "Missing tower");
        fire.towerId="";
        items[1].id=a;
        Assert(!roster.IsValid(), "Duplicate item ID");
        Console.WriteLine("Inventory, sockets, ownership and map XP passed");
    }

    static void MineRules(Builder builder)
    {
        var m = new Mastery();
        var g = new MineDefense(builder,m);
        var arrow = m.pack.towers.Single();
        g.Start();
        Assert(arrow.family==TowerBase.Arrow && g.Count==0 && g.Phase==Phase.Plan, "No auto tower");
        Assert(!g.Place(arrow,new Point(10,540)) && !g.Place(arrow,new Point(1130,421)), "Exclusions");
        // Near the lower mine ridge this strip used to fail both the road
        // clearance test and the cliff margin. The anchor now decides height.
        foreach (var b in TowerCatalog.All)
        {
            var test=new MineDefense(builder,new Mastery { xp=350 });
            var item=test.Pack.AddBase(b.key,b.level);
            int home=Guild.Region(builder);
            int travel=Atlas.FirstRoad+home*8;
            if (!test.Mastery.CanUse(builder,item))
            {
                Assert(test.Mastery.Learn(builder,home*4),"origin");
                foreach(Aptitude stat in Enum.GetValues(typeof(Aptitude)))
                    while (test.Mastery.Attribute(builder,stat)<new[]{b.command,b.precision,b.attunement}[(int)stat])
                        Assert(test.Mastery.Learn(builder,travel++,null,stat),"travel");
            }
            foreach (var p in b.span>0 ? new[]{MineMap.Trail(3),new Point(360,360),new Point(360,404)}
                : new[]{MineMap.Trail(3),new Point(360,360),new Point(360,391),new Point(360,394)})
            {
                var surface=p.Y<392 ? Surface.Floor : Surface.Ridge;
                Assert(test.Place(item,p) && test.Count==1 && test.At(0).Surface==surface,b.key+" elevation "+p.Y);
                var enemy=new Crawler{Progress=3,Attack=Attack.Slash};
                Assert(enemy.Reaches(test.At(0))==(surface==Surface.Floor),"Melee elevation "+b.key);
                enemy.Attack=Attack.Spit;
                Assert(enemy.Reaches(test.At(0)),"Ranged elevation "+b.key);
            }
            Assert(!test.Place(test.Pack.towers.First(),new Point(364,390)), "Tower spacing across ledge");
        }
        foreach (var p in new[]{new Point(328,468),new Point(408,482),new Point(790,271),new Point(859,241)})
            Assert(g.Place(arrow,p) && g.At(0).Surface==Surface.Ridge && g.Count==1,"Ridge "+p.X);
        foreach (var p in new[]{new Point(210,224),new Point(710,584),new Point(93,193)})
            Assert(g.Place(arrow,p) && g.At(0).Surface==Surface.Floor, "Floor "+p.X);
        g.Start();
        Assert(!g.Recall(arrow.id) && !g.Place(arrow,new Point(400,472)), "Locked during wave");
        for(int i=0;i<400;i++) g.Tick();
        Assert(g.Cargo==0 && m.xp==0 && g.Line.XP(arrow.id)==0, "Failed attempt");
        g.Prepare();
        Assert(g.Measure(arrow.id,-1).ticks==0 && g.History.Count==0,"Failed attempt discarded");
        Assert(g.Place(arrow,new Point(450,473)) && g.XP(arrow.id)==0, "Retry");
        for (int wave=1;wave<=MineDefense.LastWave;wave++)
        {
            if (wave==3) Assert(g.Pack.Preview(g.Pack.runes.First(r=>r.family==RuneBase.Fireburst).id,arrow.id).Confirm(), "Socket");
            if (wave==4)
            {
                var cannon=g.Pack.towers[1];
                Assert(!g.Place(cannon,new Point(447,471)) && g.Place(cannon,new Point(976,510)), "Overlap");
            }
            if(wave==7)
            {
                var bounce=g.Pack.towers.First(t=>t.family==TowerBase.Bounce);
                Assert(g.Place(bounce,new Point(560,245)),"Deploy Bounce");
            }
            g.Start();
            for(int i=0;i<500;i++) g.Tick();
            Assert(g.Drops.Rolls==g.Kills,"Ordinary rolls");
            Console.WriteLine(builder+" mine "+wave+" cargo "+g.Cargo+" slain "+g.Kills);
            Assert(g.Phase==Phase.Report && g.Cargo>0 && m.xp==0, "Mine clear "+wave);
            Assert(g.Records.All(d=>g.Measure(d.Item.id,-1).Total==d.Damage &&
                g.Measure(d.Item.id,-1).Taken==d.Taken) && g.Measure(arrow.id,wave).ticks==g.Clock,
                "Segments match useful combat totals "+wave);
            int xp=g.XP(arrow.id);
            g.Prepare();
            if (wave==1)
                Assert(xp>0 && g.Recall(arrow.id) && g.Place(arrow,new Point(450,473)) &&
                       g.XP(arrow.id)==xp,"Recall and replace");
        }
        var plain=new MineDefense(builder,new Mastery());
        Assert(plain.Place(plain.Pack.towers[0],new Point(560,245)), "Floor start");
        for (int wave=1;wave<=MineDefense.LastWave;wave++)
        {
            if (wave==4) Assert(plain.Place(plain.Pack.towers[1],new Point(976,510)), "No-socket Cannon");
            if (wave==7) Assert(plain.Place(plain.Pack.towers.First(t=>t.family==TowerBase.Bounce),new Point(450,473)), "No-socket Bounce");
            plain.Start();
            for (int i=0;i<400;i++) plain.Tick();
            Assert(plain.Phase==Phase.Report && plain.Cargo>0, "No-socket wave "+wave+" "+builder);
            plain.Prepare();
        }
        var five=new MineDefense(builder,new Mastery());
        var extra=five.Pack.towers[0];
        foreach(var p in new[]{new Point(210,224),new Point(328,468),new Point(790,271),new Point(560,245),new Point(450,473)})
            Assert(five.Place(five.Pack.Add(TowerBase.Arrow),p),"Five deployed");
        Assert(!five.Place(extra,new Point(710,584)) && five.Count==5 &&
               five.Recall(five.At(1).Item.id) && five.Place(extra,new Point(328,468)) &&
               five.At(1).Item==extra && five.Count==5,"Release and replace one of five");
        var restart=new MineDefense(builder,m);
        Assert(g.Finished && restart.Count==0 && restart.XP(arrow.id)==0 &&
            m.pack.towers.Count>=3 && m.pack.runes.Count>=4 && m.clears==1, "Collection persists across maps");
    }

    static void Main(string[] args)
    {
        string content=System.IO.Path.GetDirectoryName(args.Length>0 ? args[0] : "Assets/RuneTD/Resources/Runes.json");
        var towers=System.IO.File.ReadAllText(System.IO.Path.Combine(content,"Towers.json"));
        TowerCatalog.Install(new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<TowerCatalog>(towers));
        CheckRunes.Run(System.IO.File.ReadAllText(args.Length>0 ? args[0] : "Assets/RuneTD/Resources/Runes.json"));
        CheckEngine.Run(towers);
        CheckQuests.Run();
        CheckSurveys.Run();
        CheckGear.Run();
        CheckTrees.Run();
        CheckThreat.Run();
        CheckLoot.Run();
        CheckBuilders.Run();
        foreach(var builder in Guild.Order) CheckContracts.Run(builder);
        foreach (var who in Guild.Order) MineRules(who);
        InventoryRules();
        OpeningMatrix();
        Run(Builder.Mara);
        Run(Builder.Oren);
        Console.WriteLine("PASS");
    }
}
