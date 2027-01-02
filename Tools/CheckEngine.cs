using Defense=RuneTD.Defenses;
using System;
using System.Linq;
using System.Web.Script.Serialization;
using RuneTD;

static class CheckEngine
{
    static void Check(bool ok,string why)
    {
        if (!ok) throw new Exception("Engine: "+why);
    }

    static void Defenses()
    {
        Check(Defense.Round(Defense.Armoured(10,120))==2 && Defense.Armoured(40,120)==16 &&
            Math.Abs(Defense.Armoured(120,120)-80)<.001,"equal raw budgets");
        Check(Defense.Effective(95,penetration:30)==45 && Defense.Effective(95,false,penetration:30)==75 &&
            Defense.Effective(10,exposure:20,penetration:50,belowZero:true)==-60 &&
            Defense.Effective(110,maximum:120)==90 && Defense.Effective(95,exposure:20,curse:10)==65,"caps and reductions");
        Check(Defense.Effective(20,strip:60,amplification:.5)==-60 &&
            Defense.Taken(100,Element.Mystic,120,-60)==100 && Defense.Taken(100,Element.Mystic,120,0)==62.5 &&
            Defense.Taken(40,Element.Physical,120,0,false)==40 && Defense.Taken(40,Element.Fire,120,0)==40,
            "Mystic parity and armor bypass");
        var avoid=new Avoidance();
        var repeat=new Avoidance();
        int landed=0,blocked=0;
        for(int i=0;i<1000;i++)
        {
            if (avoid.Connect(Defense.HitChanceBP(100),i,7)) landed++;
            bool block=avoid.Block(90,7);
            if (block) blocked++;
            Check(block==repeat.Block(50,7),"block cap and replay");
        }
        Check(landed==500 && blocked>430 && blocked<570 && Defense.HitChanceBP(999)==2500,"entropy and block");
        var mine=Habitat.For(Contract.Rescue);
        var bug=new Crawler();
        bug.Arm(mine.Shooter,1);
        Check(!bug.Hateful && bug.Move.Name=="Grit","early attacks");
        bug.Arm(mine.Shooter,3);
        Check(bug.Hateful && bug.Move.Name=="Stone spray","signature unlock");
        bug.Attacks=1;
        bug.ReadyMove();
        Check(!bug.Hateful && bug.Move.Name=="Grit","basic between specials");
        bug.Attacks=2;
        bug.ReadyMove();
        Check(bug.Hateful && bug.Move.Name=="Amber splinters","advanced unlock");
        var testRun=new MineDefense(Builder.Oren,new Mastery());
        var tank=testRun.Pack.Add(TowerBase.Vanguard);
        Check(testRun.Place(tank,MineMap.Trail(3)),"test tank");
        var target=testRun.At(0);
        var wisp=new Crawler { Progress=3,Health=100,Attack=Attack.Spit,Element=Element.Mystic };
        for(int i=0;i<4;i++)
        {
            testRun.Clock=10*i;
            testRun.Strike(wisp,target,false);
            Check(target.Stripped(testRun.Clock)==20*(i+1),"strip after contact");
        }
        Check(target.WaveTaken==33 && target.Stripped(70)==0,"fractional Mystic hits and expiry");
        target.Restore();
        var delayed=new MineDefense(Builder.Hag,new Mastery());
        Check(delayed.Place(delayed.Pack.towers[0],MineMap.Trail(3)),"stagger host");
        var attacker=new Crawler { Progress=3,Health=100 };
        attacker.Arm(mine.Shooter,3);
        delayed.Strike(attacker,delayed.At(0),false);
        attacker.Attacks=1;
        attacker.ReadyMove();
        for(int i=0;i<10;i++) delayed.PulseEffects();
        Check(delayed.At(0).LastHit.Contains("Stone spray") && delayed.At(0).LastHit.Contains("delayed"),
            "delayed damage keeps its original move");
        for(int i=0;i<3;i++) testRun.Strike(new Crawler { Progress=3,Attack=Attack.Slash,
            Health=10,Element=Element.Physical, RangedBody=false },target,false);
        Check(target.WaveTaken==17,"fractional armor preserved across the wave");
        target.Restore();
        Check(target.Stripped(30)==0 && target.remainder==0,"retry resets");
        foreach (string key in new[]{"Arrow","Cannon","Knight","Monk","Oakheart","Barricade"})
        {
            var g=new MineDefense(Builder.Mara,new Mastery{xp=350});
            if (key=="Oakheart" || key=="Barricade")
                Check(g.Mastery.Learn(Builder.Mara,1) && g.Mastery.Learn(Builder.Mara,28,null,
                    key=="Oakheart" ? Aptitude.Attunement : Aptitude.Command),"Meet tank requirement");
            var t=g.Pack.AddBase(key,5);
            Check(g.Place(t,MineMap.Trail(3)),"Deploy "+key);
            var d=g.At(0);
            var enemy=new Crawler{Progress=3,Health=100,Attack=Attack.Slash};
            g.Enemies.Add(enemy);
            if (key=="Barricade")
            {
                Check(!g.Place(g.Pack.towers[0],new Point(456,290)),"Wall spacing");
                var haste=g.Pack.Add(RuneBase.Haste);
                Check(g.Pack.Preview(haste.id,t.id).Confirm() && g.Stats(t).Interval==6,"Thorn cooldown");
                g.Start();
                g.Tick();
                Check(d.Shots==0 && enemy.Threat(d)>0,"Passive wall threat");
            }
            int hits=key=="Arrow" || key=="Cannon" ? 2 : 4;
            for(int i=0;i<hits;i++) g.Strike(enemy,d,false);
            switch(key)
            {
                case "Arrow": Check(d.HP==g.Stats(t).Health-20,"Arrow baseline"); break;
                case "Cannon": Check(d.HP==g.Stats(t).Health-14 && g.Stats(t).Interval==16,"Off-tank"); break;
                case "Knight": Check(d.HP==g.Stats(t).Health-Defense.Round((4-g.Trace.Count(l=>l.Contains("Blocked by")))*Defense.Armoured(10,24)),"Block"); break;
                case "Monk": Check(d.HP==g.Stats(t).Health-21 && d.Debt==9,"Evasion and innate stagger"); break;
                case "Oakheart": Check(d.HP==g.Stats(t).Health-40,"Life tank"); break;
                case "Barricade":
                    Check(d.HP==g.Stats(t).Health-15 && enemy.Health==95 && d.Cooldown==6,"One counter per swarm");
                    for(int i=0;i<6;i++) g.Tick();
                    g.Strike(enemy,d,false);
                    Check(enemy.Health==90,"Counter ready");
                    break;
            }
        }
    }

    public static void Run(string json)
    {
        Defenses();
        var loader=new JavaScriptSerializer();
        var test=loader.Deserialize<TowerCatalog>(json);
        test.bases[0].passives=new[]{"unknown"};
        bool failed=false;
        try { TowerCatalog.Install(test); } catch(ArgumentException) { failed=true; }
        Check(failed,"invalid keyword");
        var m=new Mastery {xp=350,discipline=Discipline.Shatter};
        var g=new MineDefense(Builder.Mara,m);
        var cannon=g.Pack.Add(TowerBase.Cannon);
        cannon.tree.nodes[0]=Knack.Shell;
        cannon.rolls=new[]{new Affix{stat=Stat.Blast,tier=1,value=20}};
        var fire=g.Pack.Add(RuneBase.Fireburst);
        fire.rolls=new[]{new Affix{stat=Stat.Blast,tier=1,value=35}};
        Check(g.Pack.Preview(fire.id,cannon.id).Confirm(),"equip");
        var trace=new System.Collections.Generic.List<string>();
        Check(g.Project(cannon,1,null,false,trace).Splash==101+115+20+35+70+60 &&
            trace.Count(l=>l.Contains("Area"))==6,"base, implicit, two rolls, tree and builder");
        Check(m.Learn(Builder.Mara,1) && m.Learn(Builder.Mara,28,null,Aptitude.Attunement) &&
            m.Learn(Builder.Mara,29,null,Aptitude.Precision),"Meet Cinder and Longbow requirements");
        var guard=g.Pack.AddBase("Cinder",4);
        Check(g.Place(guard,new Point(510,222)),"new variant");
        var d=g.At(0);
        Check(g.Stats(guard).Hit==3 && g.Stats(guard).FireRes==26 && g.Mitigate(d,Element.Fire,10)==7 &&
            g.Mitigate(d,Element.Physical,10)==8,"resistance, armor and conversion");
        guard.rolls=new[]{new Affix{stat=Stat.FireWard,tier=1,value=15}};
        Check(g.Stats(guard).Hit==5 && g.Mitigate(d,Element.Fire,10)==6,"affix double duty");
        var foe=new Crawler { Number=1, Health=200, Progress=5, Attack=Attack.Slash,Element=Element.Fire };
        g.Enemies.Add(foe);
        g.RunPassives(d,Trigger.Pulse,null,0);
        Check(foe.Threat(d)>0 && foe.Threat(d)==Crawler.Pulse(foe.Position.Distance(d.Position)),"challenge");
        for(int i=0;i<10;i++) g.Strike(foe,d,false);
        Check(d.HP==g.Stats(guard).Health-53 && foe.Health==182,"mitigation, evasion, retaliation");
        var bow=m.pack.AddBase("Longbow",3);
        Check(g.Place(bow,new Point(450,473)),"longbow");
        g.Shoot(g.At(1),foe,g.Stats(bow));
        g.AdvanceFlights();
        Check(g.Flights.Count==1 && foe.Health==182,"flight delay");
        for(int i=0;i<10;i++) g.AdvanceFlights();
        Check(g.Flights.Count==0 && foe.Health==174,"impact once");
        var chain=m.pack.Add(RuneBase.Chain);
        Check(m.pack.Preview(chain.id,bow.id).Confirm() && g.Stats(bow).Speed==0,"instant override");
        var close=new Crawler{Number=2,Health=50,Progress=5.2f};
        var far=new Crawler{Number=3,Health=20,Progress=5.7f};
        var high=new Crawler{Number=4,Health=100,Progress=5.8f};
        g.Enemies.AddRange(new[]{close,far,high});
        foreach(var order in new[]{Target.Nearest,Target.LowestHealth,Target.HighestHealth})
        {
            test=loader.Deserialize<TowerCatalog>(json);
            test.keywords.Single(k=>k.key=="Chain").target=order.ToString();
            TowerCatalog.Install(test);
            g.Resolve(g.At(1),foe,g.Stats(bow));
            Check(g.Contacts.Last().Target==(order==Target.Nearest ? 2 : order==Target.LowestHealth ? 3 : 4),"selector "+order);
        }
        TowerCatalog.Install(loader.Deserialize<TowerCatalog>(json));
        foe.AddThreat(g.At(1),1000);
        foe.AddThreat(d,10);
        Check(g.ReachableFallback(foe)==d,"reachable guard beats inaccessible ridge");
        test=loader.Deserialize<TowerCatalog>(json);
        var custom=new Blueprint { key="Watchfire",family="Arrow",level=1,health=20,attack=6,range=240,
            interval=8,targeting="LowestHealth",contract="Hoist",wave=1 };
        test.bases=test.bases.Concat(new[]{custom}).ToArray();
        test.grants=new[]{
            new Grant {origin="Base", name="Watchfire",keywords=new[]{"Challenge"}},
            new Grant {origin="Rune",name="Chain",modifiers=new[]{new Modifier{kind="Add",stat="Health",amount=10}}},
            new Grant {origin="Gift",name="Powder",modifiers=new[]{new Modifier{kind="Increase",stat="Area",amount=10}}},
            new Grant {origin="Affix",name="Blast",keywords=new[]{"Retaliate"}}
        };
        TowerCatalog.Install(test);
        var drops=new Loot(cannon.id,0,Contract.Hoist);
        drops.Bank(g.Pack,1);
        var variant=g.Pack.towers.Single(item=>item.Name=="Watchfire");
        Check(variant.Base.Aim==Target.LowestHealth && g.Passives(variant).Single().Action==Payload.Threat,"custom blueprint grant");
        m.passives=1<<(int)Gift.Powder;
        Check(g.Stats(cannon).Splash==298 && g.Passives(cannon).Count()==2,"percentage and rolled grants");
        g.RefreshHealth();
        Check(g.At(1).MaxHP==43 && g.At(1).HP==43,"rune maximum health");
        TowerCatalog.Install(loader.Deserialize<TowerCatalog>(json));
        Console.WriteLine("Composable area, guard defenses, retaliation, projectiles and three acquisition policies passed");
    }
}
