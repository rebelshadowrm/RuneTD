using System;
using System.Linq;
using RuneTD;

static class CheckLoot
{
    static void Check(bool ok,string why)
    {
        if (!ok) throw new Exception("Drops: "+why);
    }

    static MineDefense Group(TowerBase family,RuneBase? type)
    {
        var g=new MineDefense(Builder.Mara,new Mastery());
        var item=g.Pack.Add(family);
        if (type.HasValue) g.Pack.Preview(g.Pack.Add(type.Value).id,item.id).Confirm();
        Check(g.Place(item,new Point(450,473)),"Attack fixture");
        for (int i=0;i<3;i++)
            g.Enemies.Add(new Crawler{Number=i+1,Health=100,MaxHealth=100,Progress=4+i*.4f});
        var d=g.At(0);
        g.Resolve(d,g.Enemies[0],g.Stats(d.Item));
        return g;
    }

    public static void Run()
    {
        var pack=new Inventory();
        var baseItem=pack.Add(TowerBase.Arrow);
        var loot=new Loot(baseItem.id);
        loot.Bank(pack,10);
        Check(loot.Guarantees.Count==6 && pack.towers.Count==3 && pack.runes.Count==4,"Empty rolls");
        pack.Preview(pack.runes[0].id,baseItem.id).Confirm();
        var reload=new Loot(baseItem.id);
        reload.Bank(pack,10);
        Check(reload.Guarantees.Count==0 && pack.runes.Count==4,"Equipped and stored coverage");
        var early=new Inventory();
        early.Add(TowerBase.Arrow);
        early.Add(TowerBase.Arrow);
        early.Add(RuneBase.Ignite);
        reload.Pending.Add(Find.Fireburst);
        reload.Bank(early,4);
        Check(reload.Guarantees.SequenceEqual(new[]{Find.Cannon}) && early.runes.Count==2,"Duplicate base and natural rune");

        var roll=new Loot("0000001");
        for(int i=1;i<=200;i++) roll.Roll(10,i,i==200);
        var copy=roll.Pending.ToArray();
        roll.Reset();
        for(int i=1;i<=200;i++) roll.Roll(10,i,i==200);
        Check(copy.Length>0 && copy.SequenceEqual(roll.Pending) && roll.Rolls==200,"Retry seed");

        var g=new MineDefense(Builder.Mara,new Mastery());
        var arrow=g.Pack.towers[0];
        Check(g.Place(arrow,new Point(450,473)),"Place");
        g.Start();
        for(int i=0;i<350;i++) g.Tick();
        g.Prepare();
        g.Start();
        while(g.Spawned<g.Size) g.Tick();
        g.Enemies.Last().Health=10000;
        for(int i=0;i<350;i++) g.Tick();
        Check(g.Wave==2 && g.Cargo>0 && g.Kills<g.Size && g.Drops.Rolls==g.Kills &&
            g.Pack.runes.Exists(r=>r.family==RuneBase.Fireburst),"Escaped last spawn still gets lesson");
        var replay=new MineDefense(Builder.Mara,g.Mastery);
        replay.Place(arrow,new Point(450,473));
        int items=g.Pack.runes.Count;
        replay.Start();
        replay.Drops.Pending.Add(Find.Cadence);
        for(int i=0;i<350;i++) replay.Tick();
        Check(replay.Cargo>0 && replay.Pack.runes.Count==items && replay.Mastery.paidThrough==2,"No duplicate loot after resuming");

        g.Prepare();
        g.Place(arrow,new Point(93,193));
        g.Start();
        g.Drops.Pending.Add(Find.Cadence);
        for(int i=0;i<350;i++) g.Tick();
        Check(g.Cargo==0 && g.Pack.runes.Count==items,"No loot on failure");
        g.Prepare();
        Check(g.Drops.Pending.Count==0,"Retry clears pending");

        var plain=Group(TowerBase.Arrow,null);
        var fire=Group(TowerBase.Arrow,RuneBase.Fireburst);
        Check(plain.At(0).WaveDamage==4 && fire.At(0).WaveDamage==8,"Splash only when socketed");
        var bounce=Group(TowerBase.Bounce,RuneBase.Chain);
        Check(bounce.Contacts.Count==6 && bounce.Contacts.Count(c=>c.Chain)==3,"Finite contact count");
        foreach(var branch in bounce.Contacts.GroupBy(c=>c.Root))
            Check(branch.Count()==2 && branch.Select(c=>c.Target).Distinct().Count()==2,"Independent chains");
        Check(bounce.Contacts.Count(c=>c.Target==1)>=2,"Chain can revisit a primary");
        var ignite=Group(TowerBase.Cannon,RuneBase.Ignite);
        Check(ignite.Enemies[0].Fire.Remaining==4 && ignite.Enemies[1].Fire==null,"Splash never re-triggers");
        Console.WriteLine("Conditional loot, escaped spawn, retry seed and six-contact chain passed");
    }
}
