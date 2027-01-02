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

    // Walk from point five to the first reward on each forward branch. Stop
    // there, so a deeper constellation cannot count as an immediate choice.
    static int[][] NextRewards(int goal)
    {
        var paths=Atlas.Nodes[goal].Links.Where(i=>i>=Atlas.FirstNearby).Select(first=>{
            int next=Atlas.Nodes[first].Links.Single(i=>i!=goal);
            if (Atlas.Nodes[next].Notable) return new[]{first,next};
            return new[]{first,next,Atlas.Nodes[next].Links.Single(i=>i!=first)};
        }).ToArray();
        Expect(paths.Length==3 && paths.Select(p=>p.Last()).Distinct().Count()==3,"Three productive choices");
        Expect(paths.Select(p=>Atlas.Nodes[p[0]].Effect).Distinct().Count()==3,"Distinct bonuses on point six");
        foreach(var path in paths)
        {
            var reward=Atlas.Nodes[path.Last()];
            Expect(reward.Notable && path.All(i=>Atlas.Nodes[i].Region==reward.Region &&
                Atlas.Nodes[i].Stat!=Focus.Travel) && path.Take(path.Length-1).All(i=>
                !Atlas.Nodes[i].Notable && (Atlas.Nodes[i].Stat==reward.Stat || Atlas.Nodes[i].Stat==reward.Secondary)),
                "Local themed lead-in to "+reward.Name);
        }
        return paths;
    }

    static void CheckChoices(Builder role,int[] opening)
    {
        int goal=opening.Last(),other=goal^1;
        var paths=NextRewards(goal);
        var opposite=NextRewards(other);
        int shared=paths.Select(p=>p.Last()).Intersect(opposite.Select(p=>p.Last())).Single();
        Expect(paths.Concat(opposite).Count(p=>p.Length==2)==5,"Five quick choices and one longer investment");
        foreach(var path in paths)
        {
            var m=new Mastery {xp=550};
            foreach(int id in opening.Concat(path)) Expect(m.Learn(role,id),"Buy through "+id);
            Expect(m.ValidPath(role) && m.roads.Length==0 && m.Spent==5+path.Length,"No attribute toll");
            int reward=path.Last();
            // Every reward can continue to the ring or the vocation figure
            // without retracing a step, taking another reward or using the bypass.
            var exits=Atlas.Nodes[reward].Links.Where(i=>Atlas.Nodes[i].Stat==Focus.Travel)
                .SelectMany(i=>Atlas.Nodes[i].Links.Where(j=>j!=reward))
                .SelectMany(j=>Atlas.Nodes[j].Stat==Focus.Travel ? Atlas.Nodes[j].Links.ToArray() : new[]{j});
            Expect(exits.Any(i=>Atlas.OnHighway(i) || i>=Atlas.FirstRoad+48 && i<Atlas.FirstLane &&
                Atlas.Nodes[i].Stat!=Focus.Travel),"Exit from "+Atlas.Nodes[reward].Name);
            if (reward!=shared) continue;
            var back=opposite.Single(p=>p.Last()==shared);
            Expect(path.Length==2 && back.Length==2 && m.Learn(role,back[0]) && m.Learn(role,other) &&
                m.Spent==9 && m.ValidPath(role) && m.roads.Length==0,"Cross directly in four picks");
            Expect(m.Refund(role,shared,()=>true)!=null && m.Knows(shared),"Protect the crossing");
            Expect(m.RefundSelection(role,new[]{other,back[0],shared},()=>true)==null && m.ValidPath(role),
                "Refund the crossing as a group");
        }
    }

    public static void Run()
    {
        int size=Atlas.Nodes.Count;
        Expect(Atlas.Nodes.All(x=>x.Notable || x.Links.Count>=2),"Only notables may end a path");
        var fresh=new Mastery();
        int bow=Atlas.Nodes.FindIndex(x=>x.Name=="Longbow");
        Expect(fresh.Steps(Builder.Fletch,bow)==8 && fresh.Steps(Builder.Oren,bow)==12,"Longbow follows its limbs");
        for(int i=0;i<size;i++)
            for(int j=0;j<i;j++)
            {
                double dx=Atlas.Nodes[i].X-Atlas.Nodes[j].X, dy=Atlas.Nodes[i].Y-Atlas.Nodes[j].Y;
                Expect(dx*dx+dy*dy>45*45,"Overlapping nodes "+i+" and "+j);
            }
        foreach(var role in Guild.Order)
        {
            Expect(Enumerable.Range(0,size).Count(i=>fresh.Available(role,i))==2,"Two exits");
            Expect(Guild.Order.Where(other=>other!=role).All(other=>fresh.Steps(role,Guild.Region(other)*4)>8),"No start shortcuts");
            for(int side=0;side<2;side++)
            {
                int root=Guild.Region(role)*4+side,goal=root+2;
                int entry=Atlas.FirstRoad+Guild.Region(role)*8+side*4;
                var forks=Atlas.Nodes[root].Links;
                Expect(forks.Count==3 && forks.Contains(entry) && fresh.Steps(role,goal)==5,"Two combat paths plus a separate road");
                foreach(int one in forks.Where(i=>i!=entry))
                {
                    int two=Atlas.Nodes[one].Links.Single(i=>i!=root);
                    int three=Atlas.Nodes[two].Links.Single(i=>i!=one);
                    Expect(Atlas.Nodes[three].Links.Single(i=>i!=two)==goal,"No cross-links between the three smalls");
                    var stat=Atlas.Nodes[one].Stat;
                    var focused=new Mastery {xp=250};
                    int[] opening={root,one,two,three,goal};
                    CheckChoices(role,opening);
                    foreach(int i in opening)
                        Expect(focused.Learn(role,i),"Specialization to "+goal);
                    Expect(focused.roads.Length==0 && stat==Atlas.Nodes[two].Stat && stat==Atlas.Nodes[three].Stat,
                        "Both branches stay on theme");
                }
                var fast=new Mastery {xp=300};
                Expect(fast.Learn(role,root),"Take the first passive");
                int end=entry+3;
                int gate=Atlas.Nodes[end].Links.Single(i=>i!=end-1);
                foreach(int i in new[]{entry,entry+1,entry+2,end,gate})
                {
                    Expect(Atlas.OnHighway(i)==(i==gate) && (i==gate || Atlas.Nodes[i].Links.Count==2) &&
                        fast.Learn(role,i),"Uninterrupted highway approach");
                }
                Expect(fast.roads.Length==5 && !fast.Available(role,goal),"Five attribute picks without a notable shortcut");
                int prior=-1,at=gate;
                // Walk toward the next sector, comparing like entrances every six steps.
                for(int step=0;step<36;step++)
                {
                    int next=Atlas.Nodes[at].Links.Where(i=>Atlas.OnHighway(i) && i!=prior).First();
                    Expect(Atlas.Nodes[at].Links.Count(Atlas.OnHighway)==2 && Atlas.Nodes[at].Stat==Focus.Travel,
                        "Continuous attribute circuit");
                    if (step==6) Expect(fast.Steps(role,at)==6,"No diagonal shortcut to the next matching entrance");
                    if (step>0 && step%6==0)
                        Expect(Atlas.Nodes[at].Links.Any(i=>i>=Atlas.FirstRoad && i<Atlas.FirstRoad+48 &&
                            (i-Atlas.FirstRoad)%8==side*4+3),"Six steps between corresponding entrances");
                    prior=at;
                    at=next;
                    Expect((at==gate)==(step==35),"Full circuit length");
                }
            }
            Expect(fresh.Attribute(role,Aptitude.Command)+fresh.Attribute(role,Aptitude.Precision)+fresh.Attribute(role,Aptitude.Attunement)==40,"Equal budgets");
            var path=new Mastery {xp=size*50};
            var queue=new System.Collections.Generic.Queue<int>(Enumerable.Range(0,24).Where(i=>fresh.Available(role,i)));
            while(queue.Count>0)
            {
                int id=queue.Dequeue();
                if (path.Knows(id)) continue;
                Expect(path.Learn(role,id),"Reach every region");
                foreach(int j in Atlas.Nodes[id].Links) queue.Enqueue(j);
            }
            Expect(path.ValidPath(role) && path.Spent==size && size>=950,"All linked and correctly priced");
            path.learned[1]=path.learned[0];
            Expect(!path.ValidPath(role),"Duplicate node rejected");
        }
        foreach(var n in Atlas.Nodes.Where(n=>n.Stat==Focus.Travel))
            foreach(int j in n.Links.Where(j=>Atlas.Nodes[j].Stat==Focus.Travel))
                Expect(!n.Links.Intersect(Atlas.Nodes[j].Links).Any(k=>Atlas.Nodes[k].Stat==Focus.Travel),"Triangle on highway");
        var old=new Mastery {xp=200,passives=5,learned=new[]{Atlas.FirstRoad},roads=new[]{Aptitude.Precision}};
        Expect(!old.ValidPath(Builder.Mara),"No legacy shortcuts");
        old.MigrateOpenings(Builder.Mara);
        Expect(old.Points==3 && old.ValidPath(Builder.Mara) && old.Has(Gift.Hearth) && !old.Has(Gift.Plate) &&
            old.Attribute(Builder.Mara,Aptitude.Precision)==20,"Refund stranded nodes and preserve valid choices");
        // A v19 build could reach the opposite district directly from the fourth
        // travel node. Refund only the cut-off spur, preserving stat order.
        int east=Atlas.FirstRoad+16+4;
        int adjacent=Atlas.FirstRoad+8+3;
        var previous=new Mastery {xp=350,passives=1<<9,
            learned=new[]{east,east+1,east+2,east+3,adjacent,adjacent-1},
            roads=new[]{Aptitude.Command,Aptitude.Precision,Aptitude.Attunement,Aptitude.Command,
                Aptitude.Attunement,Aptitude.Precision}};
        int before=previous.Points;
        previous.MigrateOpenings(Builder.Hag);
        Expect(previous.ValidPath(Builder.Hag) && previous.Points==before+2 &&
            previous.roads.SequenceEqual(new[]{Aptitude.Command,Aptitude.Precision,Aptitude.Attunement,Aptitude.Command}),
            "Removed cross-class shortcut refunds only disconnected travel");
        int branch=Atlas.Nodes[8].Links.Single(i=>Atlas.Nodes[i].Stat==Focus.Periodic);
        int leaf=Atlas.Nodes[branch].Links.Single(i=>i!=8);
        int oldRoad=Atlas.FirstLane+4*6+5;
        int oldEntrance=Atlas.Nodes[oldRoad].Links.Single(i=>i<Atlas.FirstLane);
        var legacy=new Mastery {xp=350,passives=(1<<8)|(1<<10),
            learned=new[]{branch,leaf,Atlas.Nodes[leaf].Links.Single(i=>i!=branch),oldRoad,oldEntrance},
            roads=new[]{Aptitude.Command}};
        var tank=legacy.pack.AddBase("Cinder",4);
        tank.kitSlot=1;
        Expect(legacy.CanUse(Builder.Hag,tank),"v20 equipped tower");
        int available=legacy.Points;
        legacy.MigrateOpenings(Builder.Hag,true);
        Expect(legacy.Points==available+1 && legacy.ValidPath(Builder.Hag) && legacy.CanUse(Builder.Hag,tank) &&
            legacy.Knows(10) && !legacy.Knows(oldEntrance) && legacy.roads.Single()==Aptitude.Command,
            "Reroute v20 attribute and refund disconnected figure without stranding the equipped tower");
        var starter=new Mastery {xp=150};
        Expect(starter.Learn(Builder.Hag,8) && starter.Learn(Builder.Hag,branch) &&
            !starter.Learn(Builder.Hag,leaf,()=>false) && starter.Points==1 &&
            starter.Learn(Builder.Hag,leaf) && starter.Increase(Focus.Periodic)==55,"Additive periodic bonus");
        Expect(starter.Refund(Builder.Hag,branch,()=>true)!=null && starter.Refund(Builder.Hag,leaf,()=>false)!=null &&
            starter.Coins==20 && starter.Knows(leaf) && starter.Refund(Builder.Hag,leaf,()=>true)==null &&
            starter.Coins==17 && starter.Points==1,"Connected refunds and failed save rollback");
        var road=new Mastery {xp=150};
        int start=Atlas.FirstRoad+16;
        Expect(road.Learn(Builder.Hag,8) && road.Learn(Builder.Hag,start,null,Aptitude.Precision) &&
            road.Learn(Builder.Hag,start+1,null,Aptitude.Command),"Travel");
        var cinder=road.pack.AddBase("Cinder",4);
        cinder.kitSlot=1;
        Expect(road.CanUse(Builder.Hag,cinder) && road.Refund(Builder.Hag,start+1,()=>true)!=null && road.Coins==20,"Keep equipped bases legal");
        cinder.kitSlot=0;
        Expect(road.Refund(Builder.Hag,start+1,()=>true)==null && road.roads.Single()==Aptitude.Precision,"Road refund retains choices");
        Expect(new Mastery{xp=4950,returnedCargo=true}.Earned==120 && new Mastery{xp=3650,returnedCargo=true}.Earned==88,"Progression budget");
        var pair=new[]{8,start};
        Expect(road.RefundSelection(Builder.Hag,pair,()=>false)!=null && road.Spent==2 && road.Coins==17 &&
            road.roads.Single()==Aptitude.Precision,"Failed multi-refund restores path");
        Expect(road.RefundSelection(Builder.Hag,pair,()=>true)==null && road.Spent==0 && road.Coins==11 &&
            road.roads.Length==0,"Apply a whole path once");
        var local=new StatPool();
        local.Add(Axis.Hit,10,"Base");
        local.Local(Axis.Hit,50);
        local.Add(Axis.Hit,5,"Level");
        local.Increase(Axis.Hit,20,"Rune");
        local.Increase(Axis.Hit,30,"Builder");
        Expect(local[Axis.Hit]==30,"Local then additive");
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
            Expect(!m.Learn(who,node+1) && !m.Learn(who,node+3) && m.Learn(who,Atlas.FirstRoad+Guild.Region(who)*8+4) && roster.IsValid(),"Branch");
        }
        Expect(Guild.Order.Select(roster.For).Distinct().Count()==6,"Separate builders");
        roster.hag.passives=1;
        Expect(!roster.IsValid(),"Disconnected profile");
        var hag=new Mastery {xp=100,passives=(1<<8)|(1<<9)};
        var test=new MineDefense(Builder.Hag,hag);
        var item=hag.pack.towers[0];
        Expect(test.Place(item,new Point(510,222)) && test.Stats(item).Period==10,"No passive tick haste");
        var unit=test.At(0);
        var enemy=new Crawler {Health=500,MaxHealth=500,Progress=5};
        test.Enemies.Add(enemy);
        for(int i=0;i<2;i++) test.Resolve(unit,enemy,test.Stats(item));
        for(int i=0;i<20;i++) test.PulseEffects();
        Expect(unit.Meter.damage[(int)Delivery.Fateweave]==5,"Four ticks at +25 percent");
        unit.HP-=10;
        for(int i=0;i<4;i++) test.ApplyAid(unit,unit,1,0,true);
        Expect(unit.HP==unit.MaxHP-5,"Fractional heals");
        Echo(false);
        Echo(true);
        Console.WriteLine("Six profiles, connected paths, capped stagger and periodic effects passed");
    }
}
