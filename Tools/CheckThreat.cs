using System;
using System.Linq;
using RuneTD;

static class CheckThreat
{
    static void Expect(bool pass,string reason)
    {
        if (!pass) throw new Exception("Threat: "+reason);
    }

    static MineDefense Drill()
    {
        var real=new Mastery();
        var g=new MineDefense(Builder.Oren,real,true);
        Expect(real.pack.towers.Count==0 && g.Pack.towers.Count==4,"Isolate practice");
        return g;
    }

    static Defender Place(MineDefense g,int index,int x,int y)
    {
        var t=g.Pack.towers[index];
        Expect(g.Place(t,new Point(x,y)),"Place "+t.family+" "+x+","+y);
        return g.Record(t.id);
    }

    static Crawler Spawn(MineDefense g,Attack attack)
    {
        g.Start();
        g.Tick();
        var e=g.Enemies.Single();
        e.Age=60;
        e.Progress=5;
        e.Attack=attack;
        e.MaxHealth=e.Health=200;
        return e;
    }

    static void Hateful(Attack attack,bool ridge,bool death,bool missing)
    {
        var g=Drill();
        var first=Place(g,0,510,222);
        var second=ridge ? Place(g,3,459,458) : Place(g,3,598,290);
        var third=Place(g,2,244,218);
        var e=Spawn(g,attack);
        // Keep the third actor in range in the unreachable rank-two case.
        if (ridge) third.Position=new Point(598,290);
        first.Cooldown=second.Cooldown=third.Cooldown=100;
        e.AddThreat(first,17);
        if (!missing)
        {
            e.AddThreat(second,12);
            e.AddThreat(third,8);
        }
        g.Tick();
        bool eligible=!missing && (!ridge || attack==Attack.Spit);
        Expect(e.Windup==8 && e.Target==first && e.Second==(eligible ? second : null),"Commit "+attack+" ridge "+ridge);
        if (death) second.HP=0;
        for(int i=0;i<8;i++) g.Tick();
        Expect(first.HP==first.MaxHP-12 && second.WaveTaken==(eligible && !death ? 4 : 0) && third.WaveTaken==0,
               "No retarget during wind-up");
        if (death) Expect(g.Trace.Any(s=>s.Contains("Missed")),"Lost secondary target logged");
    }

    static TowerBase Pull(int x,int y)
    {
        var g=Drill();
        Place(g,1,x,y);
        Place(g,0,510,222);
        var e=Spawn(g,Attack.Slash);
        g.Clock=8;
        g.Tick();
        return e.Target.Item.family;
    }

    public static void Run()
    {
        Expect(Pull(598,290)==TowerBase.Vanguard && Pull(976,510)==TowerBase.Arrow,"Reposition redirects focus");
        Hateful(Attack.Slash,false,false,false);
        Hateful(Attack.Slash,true,false,false);
        Hateful(Attack.Spit,true,false,false);
        Hateful(Attack.Spit,false,true,false);
        Hateful(Attack.Slash,false,false,true);
        var g=Drill();
        var archer=Place(g,0,510,222);
        var guard=Place(g,1,598,290);
        var enemy=Spawn(g,Attack.Slash);
        int near=Crawler.Pulse(enemy.Position.Distance(guard.Position));
        Expect(near>Crawler.Pulse(185) && Crawler.Pulse(230)==0,"Aura falloff");
        enemy.AddThreat(guard,near);
        enemy.Rank(g,out var first,out var second);
        Expect(first==guard && second==null,"Nearest guard");
        enemy.AddThreat(archer,20);
        enemy.Rank(g,out first,out second);
        Expect(first==archer && second==guard,"Damage overcomes pulse");
        Expect(g.Taunt(guard) && !g.Taunt(guard) && g.XP(guard.Item.id)==0,"Taunt has no XP");
        enemy.Rank(g,out first,out second);
        Expect(first==guard && second==archer,"Forced focus");
        enemy.ForceTime=0;
        enemy.Rank(g,out first,out second);
        Expect(first==archer,"Organic ranking restored");
        archer.HP=0;
        for(int i=0;i<180;i++) g.Tick();
        Expect(archer.Shots==0 && enemy.Attacks<=2 && enemy.Progress>=12,"Dead tower and pursuit cap");

        var late=Drill();
        var veteran=Place(late,1,598,290);
        late.Line.Credit(veteran.Item.id,5*MineDefense.LevelXP);
        for(int attempt=0;attempt<2;attempt++)
        {
            late.Start();
            for(int i=0;i<400;i++) late.Tick();
            Expect(late.Cargo==0 && veteran.HP==0 && veteran.WaveTaken==veteran.MaxHP,"Fatal damage capped by HP");
            late.Prepare();
            Expect(late.XP(veteran.Item.id)==5*MineDefense.LevelXP && veteran.HP==veteran.MaxHP,"Preserve banked XP");
        }

        var trial=Drill();
        var tank=Place(trial,1,598,290);
        var healer=Place(trial,2,510,222);
        trial.Start();
        trial.Tick();
        Expect(tank.Ward==3 && healer.WaveAid==0,"Unused shield");
        for(int i=0;i<400;i++) trial.Tick();
        Expect(trial.Cargo==0 && tank.WaveTaken>0 && healer.WaveAid>0,"Loss with aid");
        Expect(trial.Line.XP(tank.Item.id)==0 && trial.Line.XP(healer.Item.id)==0,"No failed credit");
        for(int retry=0;retry<2;retry++)
        {
            trial.Prepare();
            Expect(tank.HP==tank.MaxHP && tank.Ward==0 && trial.XP(tank.Item.id)==0 && trial.XP(healer.Item.id)==0,"Restore");
            trial.Start();
            for(int i=0;i<400;i++) trial.Tick();
            Expect(trial.Cargo==0 && trial.Line.XP(tank.Item.id)==0,"Retry isolation");
        }
        trial.Prepare();
        Place(trial,0,450,473);
        Place(trial,3,976,510);
        trial.Start();
        for(int i=0;i<400;i++) trial.Tick();
        Console.WriteLine($"Drill cargo {trial.Cargo}, guard {tank.Taken+tank.WaveTaken}, support {healer.Aid+healer.WaveAid}, kills {trial.Kills}");
        Expect(trial.Trace.Any(s=>s.Contains("Spit   Hateful")) && trial.Trace.Any(s=>s.Contains("Slash   Hateful")) &&
               trial.Trace.Any(s=>s.Contains("destroyed")),"Hateful replay");
        Expect(trial.Finished,"Trial clear");
        foreach(var d in trial.Records)
        {
            int value=d.Damage+d.Taken+d.Aid+2*(d.Tank ? d.Taken : d.Support ? d.Aid : d.Damage);
            Expect(trial.Line.XP(d.Item.id)==value,"Role credit "+d.Item.family);
        }
        Console.WriteLine("Threat, hateful strikes, support and retry checks passed");
    }
}
