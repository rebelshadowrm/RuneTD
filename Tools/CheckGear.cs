using System;
using System.Linq;
using RuneTD;

static class CheckGear
{
    static void Check(bool pass,string text)
    {
        if (!pass) throw new Exception("Gear: "+text);
    }

    static Affix Roll(Stat stat,int tier,int value) => new Affix {stat=stat,tier=tier,value=value};

    public static void Run()
    {
        int impact=0,speed=0,longbows=0,repeaters=0,rare=0,high=0;
        for (int i=0;i<1800;i++)
        {
            var pack=new Inventory();
            int level=1+i%5;
            var a=pack.Add(TowerBase.Arrow,level);
            var j=pack.Add((RuneBase)(1+i%6),level);
            a.id=i.ToString("x8")+i.ToString("x7")+new string('0',17);
            j.id=(i+3000).ToString("x8")+i.ToString("x7")+new string('0',17);
            Forge.RollDrop(a);
            Forge.RollDrop(j,4);
            Check(pack.IsValid() && j.rolls.Select(r=>r.stat).Distinct().Count()==4,"four distinct rolls");
            Check(a.rolls.Concat(j.rolls).All(r=>r.tier<=(level+1)/2),"tier ceiling");
            if (a.rolls.Length>0 && a.rolls[0].stat==Stat.Impact) impact++;
            if (a.rolls.Length>0 && a.rolls[0].stat==Stat.Speed) speed++;
            if (a.frame==FrameKind.Longbow) longbows++;
            if (a.frame==FrameKind.Repeater) repeaters++;
            if (a.Rarity==Quality.Rare) rare++;
            if (j.rolls.Any(r=>r.tier==3)) high++;
            Check(Forge.Draw(j,new Random(15))==null,"full item");
        }
        Check(impact>speed*1.5 && speed>0 && rare>0 && high>0 && longbows>0 && repeaters>0,"weighted variety");
        var m=new Mastery();
        var g=new MineDefense(Builder.Mara,m);
        var starter=m.pack.towers[0];
        var fast=m.pack.Add(TowerBase.Arrow,3);
        fast.frame=FrameKind.Repeater;
        var heavy=m.pack.Add(TowerBase.Arrow,3);
        heavy.frame=FrameKind.Longbow;
        var spot=new Point(450,473);
        Check(g.Place(starter,spot) && !g.Swap(starter,fast) && !g.Place(heavy,new Point(356,469)),"level requirement");
        m.xp=100;
        Check(g.Stats(fast).Interval<g.Stats(starter).Interval && g.Stats(heavy).Hit>g.Stats(starter).Hit &&
            g.Stats(heavy).Radius>g.Stats(fast).Radius && g.Swap(starter,heavy),"base choice");
        var fire=m.pack.Add(RuneBase.Fireburst,3);
        fire.rolls=new[]{Roll(Stat.Armor,1,8)};
        Check(!m.pack.IsValid(),"tag mismatch");
        fire.rolls=new[]{Roll(Stat.Impact,3,3)};
        Check(!m.pack.IsValid(),"tier mismatch");
        fire.rolls=new[]{Roll(Stat.Impact,1,1),Roll(Stat.Impact,2,2)};
        Check(!m.pack.IsValid(),"duplicate");
        fire.rolls=new[]{Roll(Stat.Blast,2,500)};
        Check(!m.pack.IsValid(),"out of range");
        fire.rolls=new[]{Roll(Stat.Blast,2,40),Roll(Stat.Reach,1,10),Roll(Stat.Impact,1,2)};
        heavy.rolls=new[]{Roll(Stat.Impact,2,3),Roll(Stat.Volley,1,4)};
        Check(m.pack.IsValid() && heavy.Rarity==Quality.Magic && fire.Rarity==Quality.Rare,"legal rolls");
        var raw=g.Stats(heavy,true);
        var preview=g.Project(heavy,0,fire);
        Check(preview.Hit==raw.Hit+2 && preview.Splash==155 && preview.Radius==raw.Radius+10 &&
            preview.Fourth==4 && g.Stats(heavy).Hit==raw.Hit,"gear projection");
        Check(m.pack.Preview(fire.id,heavy.id).Confirm() && g.Stats(heavy).Hit==preview.Hit,"confirmed");
        Console.WriteLine("Gear rolls, weight, tier, socket and requirement checks passed");
    }
}
