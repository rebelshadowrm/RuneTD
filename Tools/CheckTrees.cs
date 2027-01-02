using System;
using System.Linq;
using RuneTD;

static class CheckTrees
{
    static void Check(bool ok,string message)
    {
        if (!ok) throw new Exception("Tree: "+message);
    }

    public static void Run()
    {
        foreach (TowerBase family in Enum.GetValues(typeof(TowerBase)))
        {
            bool duplicate=false;
            int early=0,late=0;
            Knack[] previous=null;
            bool different=false;
            var item=new TowerItem {family=family,itemLevel=1};
            for (int i=0;i<1000;i++)
            {
                item.id=i.ToString("x7")+new string('0',25);
                var a=TowerTree.Generate(item);
                var b=TowerTree.Generate(item);
                Check(a.Valid(item.Tags) && a.wild==b.wild && a.nodes.SequenceEqual(b.nodes) &&
                    a.links.SequenceEqual(b.links),"stable migration and eligibility");
                var matched=Enumerable.Range(0,12).Where(k=>!a.Wild(k)).Select(k=>a.nodes[k]);
                Check(matched.Distinct().Count()==8,"eight unique matches");
                different|=previous!=null && !previous.SequenceEqual(a.nodes);
                previous=a.nodes;
                duplicate|=a.nodes.Distinct().Count()<a.nodes.Length;
                Check(a.nodes.Length==12 && a.Budget==4 && Enumerable.Range(9,3).All(k=>a.Info(k).Depth==3),"capstone pool");
                early+=Enumerable.Range(0,3).Count(k=>a.Info(k).Depth>0);
                late+=Enumerable.Range(6,3).Count(k=>a.Info(k).Depth>0);
                a.links[3]=32;
                Check(!a.Valid(item.Tags),"future link accepted");
            }
            Check(early>0 && late>early*2,"Weighted depth");
            Check(different,"different copies");
            Check(duplicate,"wild draws must be able to repeat");
        }

        var m=new Mastery();
        var g=new MineDefense(Builder.Oren,m);
        var t=g.Pack.towers[0];
        var preview=g.Project(t,0);
        t.tree.nodes[9]=Knack.Precision;
        Check(g.Project(t,1<<9).Hit==Defenses.Round(preview.Hit*1.3),"Late multiplier");
        t.tree=new TowerTree {
            nodes=new[]{Knack.Bracing,Knack.Spring,Knack.Bracing,Knack.Punch,Knack.Bracing,Knack.Volley},
            links=new[]{0,0,1,3,4,12},wild=20
        };
        Check(g.Pack.IsValid(),"stacked roll");
        t.tree.nodes[1]=Knack.Bastion;
        Check(!g.Pack.IsValid(),"reject invalid depth and family");
        t.tree.nodes[1]=Knack.Spring;
        Check(g.Place(t,new Point(93,193)) && !g.Allocate(t,0),"early talent");
        g.Line.Credit(t.id,2000);
        int hp=g.At(0).MaxHP;
        Check(!g.Allocate(t,2) && g.Allocate(t,0) && !g.Allocate(t,0),"prerequisite");
        g.Start();
        Check(!g.Allocate(t,2),"combat lock");
        for(int i=0;i<450;i++) g.Tick();
        Check(g.Cargo==0,"loss fixture");
        g.Prepare();
        Check(g.Chosen(t)==1 && g.At(0).HP==hp+8 && g.Unspent(t)==2,"retry");
        Check(g.Recall(t.id) && !g.Allocate(t,2) && g.Place(t,new Point(450,473)),"reserve");
        Check(g.Allocate(t,2) && g.Allocate(t,4) && !g.Allocate(t,1) && g.At(0).HP==hp+25,"stacking");
        Check(g.Stats(t).Hit+7==g.Project(t,40).Hit && g.Stats(t).Interval-1==g.Project(t,2).Interval,"preview");
        var next=new MineDefense(Builder.Oren,m);
        Check(next.Chosen(t)==0 && next.Level(t)==1 && next.Unspent(t)==0 &&
            next.Pack.FindTower(t.id).tree.wild==20,"fresh map");
    }
}
