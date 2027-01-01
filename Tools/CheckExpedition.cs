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

    static void Main()
    {
        OpeningMatrix();
        Run(Builder.Mara);
        Run(Builder.Oren);
        Console.WriteLine("PASS");
    }
}
