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

    static void Storage()
    {
        var roster=new Roster();
        var m=roster.mara;
        var a=m.pack.Add(TowerBase.Arrow);
        Check(MineDefense.VisitTown(Builder.Mara,m)==null,"locked before rescue");
        m.clears=1;
        m.ClaimRescue();
        var town=MineDefense.VisitTown(Builder.Mara,m);
        var cannon=m.pack.Add(TowerBase.Cannon);
        Check(m.InSlot(1)==a && m.Equip(Builder.Mara,cannon,8,roster.IsValid) && m.InSlot(8)==cannon &&
            !m.Equip(Builder.Mara,a,8,()=>false) && m.InSlot(1)==a && m.InSlot(8)==cannon,"kit rollback");
        Check(m.Equip(Builder.Mara,a,8,roster.IsValid) && m.InSlot(1)==cannon && m.InSlot(8)==a,"kit swap");
        var fire=m.pack.Add(RuneBase.Fireburst);
        Check(m.pack.Preview(fire.id,a.id).Confirm(),"equip before storage");
        Check(m.Store(Builder.Mara,a,true,()=>false)!=null && m.pack.towers[0]==a && m.general.towers.Count==0 &&
            m.InSlot(8)==a && m.pack.Equipped(a.id,Socket.Type)==fire,"failed deposit preserves order");
        Check(m.Store(Builder.Mara,a,true,roster.IsValid)==null && m.general.Equipped(a.id,Socket.Type)==fire &&
            m.pack.FindTower(a.id)==null && m.Store(Builder.Mara,cannon,false,roster.IsValid)!=null,"socket bundle and last defense");
        town.Drops.Bank(m.pack,2);
        Check(m.pack.runes.Count==0,"stored guarantee counts as owned");
        Check(m.Store(Builder.Mara,fire,false,roster.IsValid)!=null && m.Store(Builder.Mara,a,false,roster.IsValid)==null &&
            m.pack.Equipped(a.id,Socket.Type)==fire,"withdraw intact");
        m.sorted.towers.Add(a);
        Check(!roster.IsValid(),"duplicate ID rejected across tabs");
        m.sorted.towers.Clear();
        Check(!m.MoveStack(SupplyKind.Ink,true,()=>false) && m.stock[0]==1 && m.vault[0]==0,"stack rollback");
        Check(m.MoveStack(SupplyKind.Ink,true,roster.IsValid) && m.stock[0]==0,"deposit stack");
        m.stock[1]=5003;
        Check(m.MoveStack(SupplyKind.Pin,true,roster.IsValid) && m.stock[1]==3 && m.vault[1]==5000 &&
              !m.MoveStack(SupplyKind.Pin,true,roster.IsValid) && m.MoveStack(SupplyKind.Pin,false,roster.IsValid) &&
              m.stock[1]==5003,"vault overflow retained");
        m.stock[1]=1;
        var field=new MineDefense(Builder.Mara,m);
        Check(field.PreviewCraft(a,SupplyKind.Ink,true)==null && field.PreviewCraft(a,SupplyKind.Ink)==null,
            "no stash access on a map");
        var order=town.PreviewCraft(a,SupplyKind.Ink,true);
        Check(!order.Confirm(()=>false) && m.vault[0]==1 && a.rolls.Length==0,"stored cost rollback");
        Check(town.PreviewCraft(a,SupplyKind.Ink,true).Confirm(roster.IsValid) && a.rolls.Length==1 &&
            m.vault[0]==0 && m.stock[0]==0,"stored currency applied once");
        m.crystals=1;
        Check(!m.Crack(()=>false) && m.crystals==1 && m.stock[0]==0,"crack rollback");
        Check(m.Crack(roster.IsValid) && !m.Crack(roster.IsValid) && m.stock[0]==1 && m.stock[1]==2,"one crack");
    }

    static void Bag()
    {
        Check(Inventory.Fits(7,28,14,5) && !Inventory.Fits(8,0,14,5) && Inventory.Fits(12,0) &&
            !Inventory.Fits(13,0) && !Inventory.Fits(12,1),"upright tower bands");
        Check(Inventory.Fits(24,0,12,6,1,3) && !Inventory.Fits(25,0,12,6,1,3) &&
            Inventory.Fits(8,0,12,6,3,3) && !Inventory.Fits(9,0,12,6,3,3),"narrow vs bulky");
        var m=new Mastery();
        var host=m.pack.Add(TowerBase.Arrow);
        var rune=m.pack.Add(RuneBase.Ignite);
        m.stock[0]=5;
        var layout=new BagLayout(m.pack);
        Check(m.pack.FreeCells==64 && !layout.Move(layout.Items[0],11,()=>true) &&
            !layout.Move(layout.Items[0],2,()=>true) && layout.Move(layout.Items[0],46,()=>true) &&
            !layout.Move(layout.Items[2],20,()=>false) && new BagLayout(m.pack).Items[0].Cell==46 &&
            new BagLayout(m.pack).Items[2].Cell==3,"drag tower and stack rollback");
        m.stock[0]=0;
        Check(m.Equip(Builder.Mara,host,1,()=>true) && m.pack.Preview(rune.id,host.id).Confirm(),"bundle");
        for(int i=0;i<3;i++) m.pack.Add(TowerBase.Cannon);
        Check(m.pack.FreeCells==54,"three packed backups");
        for(int i=0;i<9;i++) m.pack.Add(TowerBase.Cannon);
        var stored=m.sorted.Add(TowerBase.Arrow);
        m.vault[2]=1;
        Check(!m.MoveStack(SupplyKind.Seal,false,()=>true) && m.vault[2]==1,"no stack space");
        Check(m.pack.FreeCells==0 && !m.Equip(Builder.Mara,host,1,()=>true) && m.InSlot(1)==host &&
            m.Store(Builder.Mara,stored,false,()=>true)!=null && !m.pack.Preview(rune.id,"").Confirm() &&
            m.pack.Equipped(host.id,Socket.Type)==rune,"full bag prevents stow, withdraw and unlink");
        var drops=new Loot(host.id,0,Contract.Hoist,m);
        drops.Pending.Add(Find.Cannon);
        drops.Bank(m.pack,1);
        Check(drops.SentToStash==1 && drops.Ground.Count==1 && m.sorted.towers.Count==2,"protect guaranteed tower");
        var loot=drops.Ground[0];
        Check(!drops.Take(m.pack,loot,()=>true) && m.Equip(Builder.Mara,m.pack.towers[1],2,()=>true) &&
            !drops.Take(m.pack,loot,()=>false) && drops.Ground.Count==1 && m.pack.FreeCells==6 &&
            drops.Take(m.pack,loot,()=>true) && m.pack.FreeCells==0 && !drops.Take(m.pack,loot,()=>true),
            "ground pickup once after making space");
    }

    static void Trading()
    {
        var m=new Mastery{clears=1};
        m.ClaimRescue();
        var guard=m.pack.Add(TowerBase.Vanguard);
        m.PrepareKit(Builder.Mara);
        const string id="Test";
        var preview=(TowerItem)m.Offer(id,4);
        Check(preview.Required==3 && m.Offer(id,4).id==preview.id && m.Offer("Other",4).id!=preview.id,"stock identity");
        Check(m.Buy(id,4,()=>false)!=null && m.Coins==20 && !m.Sold(4) && m.pack.towers.Count==1,"purchase rollback");
        Check(m.Buy(id,4,m.ValidStorage)==null && m.Sold(4) && m.Buy(id,4,()=>true)!=null,"buy only once");
        var t=m.pack.FindTower(preview.id);
        int wallet=m.Coins;
        Check(t!=null && t.kitSlot<0 && !m.CanUse(Builder.Mara,t) && m.Sell(Builder.Mara,guard,()=>true)!=null,"future gear");
        Check(m.Sell(Builder.Mara,t,()=>false)!=null && m.Coins==wallet && m.pack.towers[1]==t &&
            m.Sell(Builder.Mara,t,m.ValidStorage)==null && m.Coins==wallet+Mastery.Resale(t),"sale and rollback");
        m.xp+=50;
        Check(!m.Sold(4) && m.Offer(id,4).id!=t.id && m.Buy(id,11,m.ValidStorage)==null,"refresh and gamble");
        m.xp+=1000;
        for(int i=0;i<12;i++) Check(m.Offer(id,i).itemLevel<=Mastery.ValleyCap,"zone ceiling");
        while(m.pack.FreeCells>0) m.pack.Add(RuneBase.Haste);
        Check(m.Buy(id,5,()=>true)!=null && !m.Sold(5),"full bag");
        m.pack.runes.Clear();
        m.tradeBalance=-20;
        Check(m.Buy(id,5,()=>true)!=null && !m.Sold(5),"no gold");
    }

    public static void Run()
    {
        Storage();
        Trading();
        Bag();
        int basic=0,impact=0,speed=0,longbows=0,repeaters=0,rare=0,high=0;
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
            if (level==5 && a.frame==FrameKind.Standard && a.Required==1 && a.Base.precision==10) basic++;
            if (a.frame==FrameKind.Longbow) longbows++;
            if (a.frame==FrameKind.Repeater) repeaters++;
            if (a.Rarity==Quality.Rare) rare++;
            if (j.rolls.Any(r=>r.tier==3)) high++;
            Check(Forge.Draw(j,new Random(15))==null,"full item");
        }
        Check(impact>speed*1.5 && speed>0 && rare>0 && high>0 && basic>0 && longbows>0 && repeaters>0,"weighted variety");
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
        Check(m.CanUse(Builder.Mara,fast) && !m.CanUse(Builder.Mara,heavy) &&
            !g.Swap(starter,heavy) && !m.Equip(Builder.Mara,heavy,1,()=>true),"independent base restrictions");
        Check(m.Learn(Builder.Mara,0) && !m.Learn(Builder.Mara,Atlas.FirstRoad,()=>false,Aptitude.Precision) &&
            m.roads.Length==0 && m.Learn(Builder.Mara,Atlas.FirstRoad,null,Aptitude.Precision) &&
            m.ValidPath(Builder.Mara) && m.CanUse(Builder.Mara,heavy),"selectable travel and rollback");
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
        Check(preview.Hit==raw.Hit+2 && preview.Splash==155 && preview.Radius==(raw.Radius+10)*102/100 &&
            preview.Fourth==4 && g.Stats(heavy).Hit==raw.Hit,"gear projection");
        Check(m.pack.Preview(fire.id,heavy.id).Confirm() && g.Stats(heavy).Hit==preview.Hit,"confirmed");
        Console.WriteLine("Gear rolls, weight, tier, socket and requirement checks passed");
    }
}
