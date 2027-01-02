using System;
using System.Linq;
using System.Web.Script.Serialization;
using RuneTD;

static class CheckRunes
{
    static void Check(bool ok,string note)
    {
        if (!ok) throw new Exception("Rune rules: "+note);
    }

    public static void Run(string json)
    {
        var data=new JavaScriptSerializer().Deserialize<RuneCatalog>(json);
        RuneRule.Install(data);
        data.runes[0].guard="Missing";
        bool failed=false;
        try { RuneRule.Install(data); } catch(ArgumentException) { failed=true; }
        Check(failed && RuneRule.For(RuneBase.Fireburst).Guard==Operation.Splash,"atomic validation");
        var m=new Mastery();
        var g=new MineDefense(Builder.Mara,m);
        var t=g.Pack.towers.First();
        var chime=g.Pack.Add(TowerBase.Chime);
        var guard=g.Pack.Add(TowerBase.Vanguard);
        Check(g.Place(t,new Point(356,469)) && g.Place(chime,new Point(450,473)) &&
            g.Place(guard,new Point(560,245)),"placement");
        var a=g.At(0);
        var c=g.At(1);
        var v=g.At(2);
        var fire=g.Pack.Add(RuneBase.Ignite);
        var chain=g.Pack.Add(RuneBase.Chain);
        var shock=g.Pack.Add(RuneBase.Shock);
        var blast=g.Pack.Add(RuneBase.Fireburst);
        Check(g.Pack.Preview(fire.id,t.id).Confirm(),"socket");
        var first=new Crawler{Health=200,Number=1,Progress=4};
        var second=new Crawler{Health=200,Number=2,Progress=4.3f};
        g.Enemies.Add(first);
        g.Enemies.Add(second);
        g.Resolve(a,first,g.Stats(t));
        for(int i=0;i<5;i++) g.PulseRunes();
        Check(first.Health==194 && first.Fire.Remaining==3 && second.Fire.Remaining==3 &&
            second.Fire.RuneId==fire.id && second.Health==200 && second.Fire.Source==a,"remaining-only copy");
        for(int i=0;i<15;i++) g.PulseRunes();
        Check(first.Health==188 && second.Health==194 && first.Fire==null && second.Fire==null &&
            g.RuneEvents.Count(e=>e.Kind=="Spread")==1,"no recursive refresh");
        Check(g.Pack.Preview(g.Pack.Add(RuneBase.Cadence).id,t.id).Confirm(),"interval");
        g.Resolve(a,first,g.Stats(t));
        Check(first.Fire.Remaining==8,"cadence");
        for(int i=0;i<20;i++) g.PulseRunes();
        Check(first.Health==168 && first.Fire==null,"eight ticks");
        Check(g.Pack.Preview(chain.id,chime.id).Confirm() && g.Stats(chime).Chains==0 &&
            g.Stats(t).Interval<8,"tempo conversion");
        c.HP=0;
        Check(g.Stats(t).Interval==8,"dead aura");
        c.Restore();
        Check(g.Pack.Preview(shock.id,guard.id).Confirm() && g.Pack.Preview(blast.id,chime.id).Confirm(),"two sources");
        g.Resolve(v,first,g.Stats(guard));
        int hp=first.Health, damage=a.WaveDamage;
        g.Resolve(a,first,g.Stats(t));
        Check(hp-first.Health==6 && a.WaveDamage==damage+6 && c.WaveAid==1 && v.WaveAid==1,"assist accounting");
        first.Health=4;
        g.Resolve(a,first,g.Stats(t));
        Check(c.WaveAid==1 && v.WaveAid==1,"no overkill assist");
        Check(g.Pack.Preview(fire.id,chime.id).Confirm(),"flame aura");
        g.Clock=4;
        second=new Crawler { Number=3, Health=100, Progress=4.7f };
        g.Enemies.Clear();
        g.Enemies.Add(second);
        hp=second.Health;
        g.PulseRunes();
        Check(second.Health==hp-2 && second.Fire==null && c.WaveDamage==2,"flame direct "+second.Health+" "+c.WaveDamage+" "+second.Position.Distance(c.Position));
        Func<Focus,int> Pick=f=> Atlas.Nodes.FindIndex(n=>n.Stat==f && !n.Notable);
        m.learned=new[]{Pick(Focus.Flame),Pick(Focus.Ignite),Pick(Focus.Shock),Pick(Focus.BurnTime)};
        g.PulseRunes();
        Check(second.Health==hp-5,"Fire and burn increases apply to the aura");
        g.Resolve(v,second,g.Stats(guard));
        Check(second.Shock>shock.Rule.Amount,"Storm branch affects Shock");
        Check(g.Pack.Preview(fire.id,t.id).Confirm(),"Return Ignite to Cadence host");
        Check(g.Stats(t).BurnCount==9 && g.Stats(t).BurnPeriod==25,"Duration adds ticks without modifying Cadence");
        Console.WriteLine("Rune catalog, spread, timing, conversion, useful damage and assist checks passed");
    }
}
