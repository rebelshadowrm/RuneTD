using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace RuneTD
{
    // Isolated Windows build smoke test. Clicks are dispatched through the rendered control list.
    public sealed partial class LanternRun
    {
        bool replaying;
        string evidence;

        void ConfigureReplay()
        {
            if (Application.isEditor || Array.IndexOf(Environment.GetCommandLineArgs(), "-runeCheck") < 0) return;
            Application.runInBackground = true;
            replaying = true;
            evidence = Path.GetFullPath(Path.Combine(Application.dataPath,"..","..","Checks",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")));
            Directory.CreateDirectory(evidence);
            profile = Path.Combine(evidence,"builders.json");
            legacyProfile = Path.Combine(evidence,"legacy.json");
            Debug.Log("Rune check: " + evidence);
            StartCoroutine(Replay());
        }

        void Capture(string name)
        {
            var screen = new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            screen.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
            screen.Apply();
            File.WriteAllBytes(Path.Combine(evidence,name+".png"),screen.EncodeToPNG());
            Destroy(screen);
        }

        static void Check(bool ok,string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }

        IEnumerator Replay()
        {
            float deadline = Time.realtimeSinceStartup + 12;
            while (actions.Count == 0 && Time.realtimeSinceStartup < deadline)
                yield return new WaitForEndOfFrame();
            Debug.Log($"Ready: {actions.Count} controls, {Screen.width}x{Screen.height}");
            var test = Sequence();
            while (true)
            {
                yield return new WaitForEndOfFrame();
                try
                {
                    if (test.MoveNext()) continue;
                    File.WriteAllText(Path.Combine(evidence,"result.txt"),"PASS  " + Application.buildGUID);
                    Application.Quit(0);
                    yield break;
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                    File.WriteAllText(Path.Combine(evidence,"result.txt"),ex.ToString());
                    Application.Quit(1);
                    yield break;
                }
            }
        }

        void Tap(int x,int y)
        {
            Check(ClickAt(new Vector2(x,y)), $"Missed {page} control at {x},{y}");
        }

        bool Cleared(int wave) => wave==MineDefense.LastWave ? run.Finished :
            run.Phase==Phase.Plan && run.Wave==wave+1 && clearedWave==wave && clearTicks>0 && bannerTime>0;

        void Until(int tick=500)
        {
            for (int i=0; i<500 && run.Phase==Phase.Fight && run.Clock<tick; i++) Step(.1f);
        }

        IEnumerator ExpeditionRoute(TowerBase[] team,string id,int initial)
        {
            int[] x={450,976,560,710,356},y={473,510,245,584,469};
            int towers=Progress.pack.towers.Count+Progress.sorted.towers.Count;
            int stock=initial-1, xp=350;
            for(int trip=0;trip<3;trip++)
            {
                int level=Math.Max(1,trip);
                if (trip!=0)
                {
                    Check(page==Page.Surveys && tier==level && Fixture(roster,Builder.Oren).OpenTier==level,"Next tier");
                    Tap(trip==2 ? 250 : 260,trip==2 ? 385 : 306); yield return null;
                    Tap(780,458); yield return null;
                    Tap(1230,458); yield return null;
                    Tap(1270,790); yield return null;
                    stock-=level;
                }
                Check(run.Paid && run.Mission==(trip==2 ? Contract.Hoist : Contract.Rescue) &&
                    run.Count==0 && run.XP(id)==0 && Fixture(LoadRoster(),Builder.Oren).Scrap==stock,"New paid trip "+trip);
                for(int i=0;i<team.Length;i++)
                {
                    if (!packOpen) { Tap(1400,740); yield return null; }
                    int index=run.Pack.towers.FindIndex(t=>t.family==team[i]);
                    ScrollPack(index/PageSize-packPage); yield return null;
                    Tap(150,209+47*(index%PageSize)); yield return null;
                    Tap(220,632); yield return null;
                    Tap(x[i],y[i]); yield return null;
                    Check(run.Count==i+1,"Trip deployment");
                }
                int last=trip==0 ? 9 : 10;
                for(int wave=1;wave<=last;wave++)
                {
                    if (trip==0 && wave==9)
                    {
                        Tap(80+157*(run.At(0).Item.kitSlot-1),807); yield return null;
                        Tap(1430,390); yield return null;
                        Tap(330,302); yield return null;
                        Tap(1210,645); yield return null;
                        Tap(1240,765); yield return null;
                        Check(run.Chosen(run.At(0).Item)==1,"Allocated tower point");
                        // Strip coverage with the ordinary recall controls. Leave only Chime.
                        for(int slot=0;slot<4;slot++)
                        {
                            Tap(80+157*(run.At(slot).Item.kitSlot-1),807); yield return null;
                            Tap(1500,390); yield return null;
                            Tap(1400,740); yield return null;
                        }
                        Check(run.Count==1 && run.At(4).Support,"Thin line");
                    }
                    if (trip==2 && wave==6)
                    {
                        int earned=run.XP(id);
                        Tap(1500,34); yield return null;
                        Tap(755,543); yield return null;
                        Check(page==Page.Title,"Leave expedition via main menu");
                        Tap(710,844); yield return null;
                        roster=LoadRoster();
                        Tap(1450,818); yield return null;
                        Tap(1390,571); yield return null;
                        Tap(1270,790); yield return null;
                        Check(run.Count==5 && run.Wave==6 && run.History.Any(r=>r.wave==5) && run.XP(id)==earned && earned>0 &&
                            run.Mastery.Scrap==stock && !run.RetrySpent,"Resume checkpoint");
                        Tap(1400,740); yield return null;
                    }
                    int before=run.XP(id);
                    Tap(1410,801); yield return null;
                    if (wave==1)
                    {
                        Until(3); yield return null;
                        Check(run.Enemies.Single().Risks==(Risk.Reach|Risk.Fury) &&
                            run.Enemies[0].MaxHealth==(trip==2 ? 20 : 10),"Scaled enemy");
                        var disk=Fixture(LoadRoster(),Builder.Oren);
                        Check(disk.ticket.state==Outcome.Retry && disk.ticket.wave==1 && disk.Scrap==stock,
                            "Interrupted wave counts once");
                    }
                    Until(); yield return null;
                    Check((wave<last ? Cleared(wave) : run.Phase==Phase.Report) && saved,"Expedition settled");
                    if (wave<last)
                    {
                        Check(run.Cargo>0 && Fixture(roster,Builder.Oren).xp==xp && Fixture(roster,Builder.Oren).Scrap==stock,"Hold trip "+trip+" wave "+wave);
                        continue;
                    }
                    if (trip==0)
                    {
                        Check(run.Cargo==0 && !run.Exhausted,"Late loss");
                        Capture("lastChance");
                        Tap(531,660); yield return null;
                        Check(page==Page.Title,"Return to main menu after defeat");
                        Tap(710,844); yield return null;
                        roster=LoadRoster();
                        Tap(1450,818); yield return null;
                        Tap(1390,571); yield return null;
                        Check(Fixture(roster,Builder.Oren).ticket.state==Outcome.Retry && Fixture(roster,Builder.Oren).Scrap==stock,"Retry pending");
                        Capture("returnTrip");
                        Tap(1270,790); yield return null;
                        Check(run.Count==1 && run.At(4).Support && run.Wave==9 && run.RetrySpent &&
                            run.XP(id)==before && before>0 && run.Chosen(run.Pack.FindTower(id))==1,
                            "Reserve XP and talent restored");
                        Tap(1400,740); yield return null;
                        Tap(1410,801); yield return null;
                        Until(); yield return null;
                        Check(run.Exhausted && run.Closed && run.Cargo==0,"Retry exhausted");
                        Capture("exhausted");
                    }
                    else
                    {
                        Check(run.Finished && run.Cargo>0,"Endgame win "+trip);
                        xp+=25*trip+20;
                        towers++;
                        stock+=trip+3;
                        Capture(trip==1 ? "tierOne" : "tierTwo");
                    }
                    roster=LoadRoster();
                    var m=Fixture(roster,Builder.Oren);
                    Check(m.ticket.state==(trip==0 ? Outcome.Defeat : Outcome.Victory) &&
                        m.highestTier==trip && m.xp==xp && m.Scrap==stock && m.pack.towers.Count+m.sorted.towers.Count==towers &&
                        m.clears==1 && m.Progress(Contract.Hoist).runs==1 && speaker.mute,"Durable result "+trip);
                    if (trip>0) Check(m.pack.towers.Concat(m.sorted.towers).Any(t=>t.Rarity==Quality.Rare && t.itemLevel==5+2*trip),"Rare payout");
                    Tap(1000,666); yield return null;
                    Check(page==Page.Surveys && !m.ticket.Active && Fixture(LoadRoster(),Builder.Oren).Scrap==stock,"Return once");
                }
            }
            Check(tier==3 && Fixture(roster,Builder.Oren).OpenTier==3,"Top tier unlocked");
            Capture("topTier");
            Tap(220,790); yield return null;
            Back(); yield return null;
            Tap(801,425); yield return null;
        }

        static Mastery Fixture(Characters book,Builder role) => book.entries.Single(c=>c.role==role).progress;

        IEnumerator LiveLoadout()
        {
            roster=new Characters();
            builder=Builder.Oren;
            Check(roster.Create("Workshop",builder,()=>true),"Loadout fixture");
            var m=Progress;
            m.clears=1;
            m.ClaimRescue();
            for(int i=1;i<=Mastery.Slots;i++)
                Check(m.Equip(builder,m.pack.Add(TowerBase.Arrow),i,()=>true),"Fill loadout");
            EnterMine(false);
            yield return null;
            Check(!Loose(run.Pack).Any(),"No loose gear with eight equipped");
            int[] px={450,976,560,710,356},py={473,510,245,584,469};
            for(int i=0;i<Expedition.Capacity;i++)
            {
                Tap(80+157*i,807); yield return null;
                Tap(px[i],py[i]); yield return null;
                Check(run.Count==i+1 && run.At(i).Item==m.InSlot(i+1),"Build bar deploy "+i);
            }
            Tap(80+157*7,807); yield return null;
            Check(swapping && candidate==m.InSlot(8),"Deployment full offers an exchange");
            Back(); yield return null;
            Tap(80,807); yield return null;
            var original=run.At(0).Item;
            var spare=m.pack.Add(TowerBase.Arrow);
            var gem=m.pack.Add(RuneBase.Ignite);
            Tap(1410,801); yield return null;
            Until(3);
            Tap(1400,740); yield return null;
            Tap(592,244); yield return null;
            Check(bagVisible && m.pack.FreeCells==63,"A frame, a rune and two stacks occupy nine cells");
            Tap(500,324); yield return null;
            Check(candidate==spare,"Select the loose tower from its grid footprint");
            Check(run.Phase==Phase.Fight && !run.Editable(original) && !run.Editable(m.InSlot(8)) &&
                run.PreviewCraft(m.InSlot(8),SupplyKind.Ink)==null && !run.Swap(original,spare),"All equipped slots locked");
            ApplyFilter(Filter.All);
            ScrollPack(1); yield return null;
            RightAt(new Vector2(566,124)); yield return null;
            Tap(150,350); yield return null;
            Check(candidate==spare && spare.rolls.Length==1,"Craft a loose tower during combat");
            Tap(186,582); yield return null;
            Tap(174,630); yield return null;
            Check(transfer?.To==spare.id,"Socket into loose candidate");
            Tap(945,563); yield return null;
            Check(gem.towerId==spare.id && !run.SocketChange(run.Pack.Preview(gem.id,original.id),()=>true),
                "No indirect edits to deployed tower");
            ApplyFilter(Filter.All);
            ScrollPack(1); yield return null;
            Tap(150,350); yield return null;
            Tap(369,628); yield return null;
            int tick=run.Clock;
            Step(.5f); yield return null;
            Check(inspecting && candidate==spare && pinned==original && run.Clock>tick &&
                run.Stats(original).Hit==4 && m.stock[0]==0,"Compare without pausing or changing defense");
            Back(); yield return null;
            Until(); yield return null;
            Check(Cleared(1) && run.Swap(original,spare) && m.InSlot(1)==spare && original.kitSlot<0 &&
                run.At(0).Item==spare && gem.towerId==spare.id,"Exchange after the wave");
            Show(Page.Campaign); yield return null;
            Tap(415,710); yield return null;
            Tap(245,600); yield return null;
            Check(chosenLot==4 && merchant==Merchant.Smith,"Smith preview");
            string id=lots[4].id;
            Capture("market");
            Check(BeginGrab(new Vector2(220,77)),"Grab vendor panel");
            MoveGrab(new Vector2(324,110),true); yield return null;
            Tap(605,738); yield return null;
            leftShift=Vector2.zero; yield return null;
            Check(LoadRoster().Current.progress.pack.FindTower(id)!=null && m.Sold(4),"Purchase survives reload");
            var cell=EntryRect(layout.Items.Single(e=>e.Item?.id==id)).center;
            Tap((int)cell.x,(int)cell.y); yield return null;
            Tap(250,694); yield return null;
            Check(LoadRoster().Current.progress.pack.FindTower(id)==null,"Sale survives reload");
            Back(); yield return null;
            Tap(1450,705); yield return null;
            Tap(222,405); yield return null;
            Tap(250,694); yield return null;
            Check(m.Sold(11) && m.pack.runes.Exists(r=>r.id==lots[11].id),"Reveal sealed rune");
            Tap(222,350); yield return null;
            Tap(250,694); yield return null;
            Check(m.Sold(10) && m.pack.FindTower(lots[10].id)!=null,"Reveal sealed tower");
            Back(); yield return null;
            Tap(1257,745); yield return null;
            Tap(255,350); yield return null;
            Check(merchant==Merchant.Scribe && chosenLot==5 && lots[5] is RuneItem,"Rune counter");
            Tap(1290,854); yield return null;
            Check(hub==Hub.Map && page==Page.Campaign,"Go straight from vendor to map");
            Show(Page.List);
        }

        IEnumerator Sequence()
        {
            yield return null;
            Check(speaker.mute,"Game audio must start muted");
            Capture("title");
            Tap(710,844); yield return null;
            Check(page==Page.List && roster.entries.Count==0,"Empty Standard roster");
            Capture("emptyRoster");
            Tap(1100,819); yield return null;
            Check(page==Page.League,"Standard");
            Tap(875,655); yield return null;
            Check(page==Page.Arrival,"New game entrance");
            Step(1.9f); yield return null;
            Capture("door");
            Step(2); yield return null;
            Check(page==Page.Creation,"Reach tavern");
            Back(); yield return null;
            // Tap painted heads independently of the production hit rectangles.
            Vector2[] guests={new Vector2(205,337),new Vector2(380,546),new Vector2(450,359),
                new Vector2(1242,371),new Vector2(1250,586),new Vector2(1326,184)};
            for(int choice=0;choice<6;choice++)
            {
                Tap(1100,819); yield return null;
                Tap(875,655); yield return null;
                Tap(800,270); yield return null;
                Check(page==Page.Arrival && sceneTime==DoorTime,"First click stops at the door");
                var seat=guests[choice];
                Tap((int)seat.x,(int)seat.y); yield return null;
                Check(page==Page.Creation && !chosenClass,"Opening the door does not select a guest");
                Tap((int)seat.x,(int)seat.y); yield return null;
                Check(builder==Guild.Order[choice],"Tavern character "+choice);
                Tap((int)Seal((choice+1)%6).x,752); yield return null;
                Check(builder==Guild.Order[(choice+1)%6],"Alternate portrait");
                Tap((int)Seal(choice).x,752); yield return null;
                Check(builder==Guild.Order[choice],"Select builder "+choice);
                foreach(char c in "Rune"+choice) TypeName(c);
                yield return null;
                if (builder==Builder.Hag) Capture("builders");
                Tap(1450,818); yield return null;
                Step(1); yield return null;
                Check(page==Page.Story && sceneTime<WalkEnd,"Stand and walk");
                if (choice==4) Capture("approach");
                Step(1); yield return null;
                Check(builder==Guild.Order[choice] && sceneTime>=WalkEnd,"Answer as selected");
                if (choice==4) Capture("reply");
                Tap(800,300); yield return null;
                Check(page==Page.Story && line==1,"Scene click advances only to Pell");
                if (choice==4) Capture("request");
                Tap(170,688); yield return null;
                Check(line==2 && page==Page.Story,"Reach mine");
                if (choice==4) Capture("handoff");
                Back(); yield return null;
                Check(Progress.pack.towers.Count==0,"No gift before accepting");
            }
            Capture("roster");
            Tap(1200,486); yield return null;
            Tap(1200,486); yield return null;
            Check(page==Page.Story && builder==Builder.Oren,"Double click Oren");
            Tap(1300,779); yield return null;
            Check(page==Page.Story && sceneTime==WalkEnd && line==0,"Finish the walk without skipping the reply");
            for (int beat=1;beat<=2;beat++)
            {
                Tap(1300,779); yield return null;
                Check(page==Page.Story && line==beat && Progress.pack.towers.Count==0,"One line per click");
            }
            Tap(220,632); yield return null;
            Check(page==Page.Field && placing==null && run.Count==0 && run.Pack.towers.Count==1 && candidate.family==TowerBase.Arrow,"Pell's Arrow");
            Capture("inventory");
            Tap(220,632); yield return null;
            Tap(1191,363); yield return null;
            Check(placing!=null && run.Count==0,"Cart protected");
            Back(); yield return null;
            Check(placing==null && run.Count==0,"Cancel placement");
            Tap(1400,740); yield return null;
            Tap(220,632); yield return null;
            Tap(357,290); yield return null;
            Check(placing==null && run.Count==1 && run.At(0).Surface==Surface.Floor,"Place on trail");
            Tap(1350,390); yield return null;
            Tap(360,360); yield return null;
            Check(run.At(0).Position.Y==360 && run.At(0).Surface==Surface.Floor,"Ground by cliff");
            Tap(1350,390); yield return null;
            Tap(93,193); yield return null;
            Tap(1410,801); yield return null;
            Tap(1500,34); yield return null;
            Step(3);
            Check(paused && run.Clock==0,"Pause");
            Tap(789,382); yield return null;
            Until(); yield return null;
            Check(run.Cargo==0 && run.Phase==Phase.Report,"Oren loss");
            Tap(1000,666); yield return null;
            Check(run.Count==1 && run.XP(pinned.id)==0 && run.Mastery.xp==0,"Retry isolation");
            Tap(1350,390); yield return null;
            pointer=new Vector2(450,473); yield return null;
            Capture("placement");
            Tap(450,473); yield return null;
            Check(run.At(0).Surface==Surface.Ridge,"On ledge");
            Tap(1410,801); yield return null;
            Until(55); yield return null;
            Capture("battle1");
            Until(); yield return null;
            Check(Cleared(1) && !reviewing && !paused && !packOpen,"Nonblocking wave clear");
            Capture("rescue");
            var arrow=pinned;
            int xp=run.XP(arrow.id);
            Tap(1430,390); yield return null;
            Check(treeItem==arrow && bannerTime>0 && run.Unspent(arrow)==1,"Open first tower point during banner");
            Capture("tree");
            Tap(330,302); yield return null;
            Tap(1210,645); yield return null;
            Check(run.Chosen(arrow)==1 && run.Unspent(arrow)==0,"Tower talent spent");
            Tap(1240,765); yield return null;
            Tap(1500,390); yield return null;
            Check(run.Count==0 && pinned==null && candidate==arrow,"Recall");
            Tap(274,630); yield return null;
            Check(treeItem==arrow && run.Chosen(arrow)==1 && run.Blocked(arrow,1)!=null,"Reserve tree");
            Capture("reserveTree");
            Back(); yield return null;
            Tap(220,632); yield return null;
            Tap(560,245); yield return null;
            Check(run.At(0).Surface==Surface.Floor && run.XP(arrow.id)==xp && xp>0,"Floor");
            Tap(1410,801); yield return null;
            Until(); yield return null;
            Check(run.Cargo>0 && run.Pack.runes.Exists(r=>r.family==RuneBase.Fireburst),"Fireburst");
            Check(Cleared(2) && Fixture(LoadRoster(),Builder.Oren).pack.runes.Exists(r=>r.family==RuneBase.Fireburst),"Ready after Fireburst");
            Step(3.1f);
            Check(bannerTime==0 && run.Wave==3 && run.Clock==0,"Banner fades without launching");
            yield return null;
            Tap(1400,740); yield return null;
            int fireIndex=run.Pack.towers.Count;
            while (packPage<fireIndex/PageSize) { Tap(343,118); yield return null; }
            Tap(150,209+47*(fireIndex%PageSize)); yield return null;
            Tap(220,632); yield return null;
            Tap(951,563); yield return null;
            var burst=rune;
            Check(burst.towerId==arrow.id,"Socket");
            Tap(1410,801); yield return null;
            Until(); yield return null;
            Check(run.Cargo>0 && run.Pack.towers.Count>=2,"Cannon");
            Check(Cleared(3),"Ready after Cannon");
            Tap(1400,740); yield return null;
            ScrollPack(-packPage); yield return null;
            Tap(150,256); yield return null;
            Tap(1330,103); yield return null;
            Capture("comparison");
            Check(!liveStats && candidate!=arrow && pinned==arrow,"Independent selection");
            Tap(220,632); yield return null;
            Tap(976,510); yield return null;
            var cannon=pinned;
            Tap(1400,740); yield return null;
            Tap(150,209); yield return null;
            Tap(150,256); yield return null;
            Tap(1540,508); yield return null;
            fireIndex=run.Pack.towers.Count;
            while (packPage<fireIndex/PageSize) { Tap(343,118); yield return null; }
            Tap(150,209+47*(fireIndex%PageSize)); yield return null;
            Tap(220,632); yield return null;
            Capture("transfer");
            Tap(642,563); yield return null;
            Check(burst.towerId==arrow.id && pinned==cannon && metric==2,"Pin after sort and cancel");
            Tap(220,632); yield return null;
            Tap(951,563); yield return null;
            Check(Fixture(LoadRoster(),Builder.Oren).pack.Equipped(cannon.id,Socket.Type)?.id==burst.id,"Transfer saved");
            Tap(80+157*(run.At(0).Item.kitSlot-1),807); yield return null;
            Tap(220,632); yield return null;
            Tap(951,563); yield return null;
            Tap(1400,740); yield return null;
            Tap(976,470); yield return null;
            Tap(1500,104); yield return null;
            Check(pinned==cannon && liveStats && burst.towerId==arrow.id,"Field select");
            for(int wave=4;wave<=MineDefense.LastWave;wave++)
            {
                if (wave==7)
                {
                    Tap(1400,740); yield return null;
                    int index=run.Pack.towers.FindIndex(t=>t.family==TowerBase.Bounce);
                    Check(index>=0,"Bounce available");
                    ScrollPack(index/PageSize-packPage); yield return null;
                    Tap(150,209+47*(index%PageSize)); yield return null;
                    Tap(220,632); yield return null;
                    Tap(450,473); yield return null;
                    Check(pinned.family==TowerBase.Bounce,"Bounce deployed");
                }
                if (wave==8)
                {
                    int chain=run.Pack.runes.FindIndex(r=>r.family==RuneBase.Chain);
                    Check(chain>=0,"Chain available");
                    Tap(1400,740); yield return null;
                    int index=run.Pack.towers.Count+chain;
                    while (packPage<index/PageSize) { Tap(343,118); yield return null; }
                    Tap(150,209+47*(index%PageSize)); yield return null;
                    Tap(220,632); yield return null;
                    Capture("chain");
                    Tap(951,563); yield return null;
                    Check(run.Stats(pinned).Chains==1 && run.Stats(pinned).Bounces==2,"Combined");
                }
                Tap(1410,801); yield return null;
                Until(71); yield return null;
                if (wave==4) Capture("battle2");
                if (wave==10)
                {
                    Until(169); yield return null;
                    Check(run.Enemies.Exists(e=>e.Boss),"Quarry King spawn");
                    Capture("boss");
                }
                Until(); yield return null;
                Check(Cleared(wave),"Wave "+wave);
            }
            Check(run.Finished && run.Mastery.xp==0 && Fixture(LoadRoster(),Builder.Oren).pack.runes.Exists(r=>r.family==RuneBase.Cadence),"Boss reward");
            Check(speaker.mute,"Game audio must remain muted through combat");
            Capture("victory");
            Tap(1000,666); yield return null;
            Check(page==Page.Homecoming && Fixture(LoadRoster(),Builder.Oren).AwaitingPell,"Rescue pending");
            Capture("rescueStory");
            Back(); yield return null;
            roster=LoadRoster();
            Tap(1450,818); yield return null;
            Check(page==Page.Homecoming,"Resume dialogue");
            Tap(1295,694); yield return null;
            Tap(1295,694); yield return null;
            Check(line==2 && Fixture(roster,Builder.Oren).stock.All(n=>n==0),"Unopened crystal");
            Capture("crystal");
            Tap(800,360); yield return null;
            Capture("glowstone");
            Check(line==3 && Fixture(LoadRoster(),Builder.Oren).AwaitingPell,"No payment on preview");
            Tap(1295,694); yield return null;
            Check(Fixture(LoadRoster(),Builder.Oren).stock.SequenceEqual(new[]{1,1,0,0,0}),"Crystal supplies once");
            Check(page==Page.Campaign && !talents && hub==Hub.Square,"Free return to town");
            Tap(790,841); yield return null;
            Check(page==Page.Campaign && talents && Fixture(roster,Builder.Oren).Level==2 && Fixture(roster,Builder.Oren).Points==1,"First point");
            Check(vocation && illustrated==Builder.Oren && vocation.width>=480,"Surveyor artwork");
            Check(inspected==NoNode && mapWindow.yMax==820,"Open with no card");
            Capture("classPath");
            ZoomAtlas(0,mapWindow.center); yield return null;
            Check(zoom<.12f,"Whole atlas");
            Capture("atlas");
            CenterAtlas(); yield return null;
            int tipId=Atlas.Nodes.FindIndex(n=>n.Name=="True North");
            var bowTip=NodePosition(tipId);
            Tap((int)bowTip.x,(int)bowTip.y); yield return null;
            Check(inspected==NoNode && !Progress.Available(builder,tipId),"Scout the compass notable");
            pointer=new Vector2(124,32); yield return null;
            Capture("paths");
            var volley=NodePosition((int)Gift.Volley);
            Tap((int)volley.x,(int)volley.y); yield return null;
            Check(inspected==(int)Gift.Volley,"Choose available passive");
            // The card follows the node. Use the unobscured half of the illustration.
            var backdrop=atlasCenter+Vector2.up*(passiveCard.center.y<atlasCenter.y ? 140 : -140);
            Check(mapWindow.Contains(backdrop) && !passiveCard.Contains(backdrop),"Empty map background");
            Tap((int)backdrop.x,(int)backdrop.y); panning=false; yield return null;
            Check(inspected==NoNode && Progress.Points==1,"Dismiss card on background");
            Tap((int)volley.x,(int)volley.y); yield return null;
            Capture("training");
            Tap((int)passiveCard.x+470,(int)passiveCard.yMax-42); yield return null;
            var trained=Fixture(LoadRoster(),Builder.Oren);
            Check(trained.Has(Gift.Volley) && trained.Points==0 && trained.xp==50 &&
                  !trained.ClaimRescue() && trained.pack.FindTower(arrow.id)!=null,"Persistent passive");
            int wallet=trained.Coins;
            Check(inspected==NoNode,"Allocation closes card");
            Tap((int)volley.x,(int)volley.y); yield return null;
            Check(refunds.Count==1 && Progress.Coins==wallet,"Unpaid preview");
            Tap(1160,40); yield return null;
            Check(refunds.Count==0 && Progress.Has(Gift.Volley) && Progress.Coins==wallet,"Cancel refund");
            Tap((int)volley.x,(int)volley.y); yield return null;
            Tap(1410,40); yield return null;
            Tap((int)volley.x,(int)volley.y); yield return null;
            var undone=Fixture(LoadRoster(),Builder.Oren);
            Check(!undone.Has(Gift.Volley) && undone.Points==1 && undone.Coins==wallet-Mastery.RefundPrice,"Refund saved");
            Tap((int)passiveCard.x+470,(int)passiveCard.yMax-42); yield return null;
            Tap(790,841); yield return null;
            string before=File.ReadAllText(profile);
            hub=Hub.Console;
            foreach(char c in "threat") TypeName(c);
            ExecuteCommand(); yield return null;
            Check(run.Drill && run.Count==0,"Start drill");
            int[] rows={256,303,209,350}, xs={598,510,450,976}, ys={290,222,473,510};
            for(int i=0;i<4;i++)
            {
                if (i!=0) { Tap(1400,740); yield return null; }
                Tap(144,rows[i]); yield return null;
                Tap(202,632); yield return null;
                Tap(xs[i],ys[i]); yield return null;
                Check(run.Count==i+1,"Deploy drill "+i);
            }
            Tap(80+157*(run.At(0).Item.kitSlot-1),807); yield return null;
            Tap(1410,801); yield return null;
            Until(97); yield return null;
            Check(run.Enemies.Exists(e=>e.Windup>0 && e.Second!=null && e.Attack==Attack.Spit),"Second shot");
            Capture("spit");
            Tap(1404,505); yield return null;
            Until(114); yield return null;
            Check(run.Enemies.Exists(e=>e.Windup>0 && e.Second!=null && e.Attack==Attack.Slash),"Second slash");
            Capture("slash");
            Tap(1480,505); yield return null;
            Until(146); yield return null;
            Check(run.At(1).HP==0 && run.At(1).WaveAid>0 && metric==3,"Support fell");
            Capture("fallen");
            Until(); yield return null;
            Check(run.Finished && File.ReadAllText(profile)==before,"Practice isolated");
            Tap(758,455); yield return null;
            Tap(1070,728); yield return null;
            Capture("trace");
            Tap(776,725); yield return null;
            Tap(1000,666); yield return null;
            roster=LoadRoster();
            Check(page==Page.Campaign && Fixture(roster,Builder.Oren).Has(Gift.Volley),"Return from rescued profile");
            Capture("contracts");
            Tap(350,850); yield return null;
            Check(page==Page.Town && view==View.Bag,"Open inventory");
            Capture("loadout");
            Tap(1002,263); yield return null;
            Tap(1500,383); yield return null;
            Check(Fixture(LoadRoster(),Builder.Oren).InSlot(8)?.id==arrow.id,"Equip eighth slot");
            Tap(1500,383); yield return null;
            Tap(1002,263); yield return null;
            Tap(573,850); yield return null;
            Check(view==View.Sheet,"Character with inventory");
            Capture("builderSheet");
            Back(); yield return null;
            Tap(562,403); yield return null;
            Tap(242,278); yield return null;
            Tap(736,455); yield return null;
            Tap(415,710); yield return null;
            Tap(245,282); yield return null;
            Capture("smith");
            Tap(1020,858); yield return null;
            Tap(1130,604); yield return null;
            Check(Fixture(LoadRoster(),Builder.Oren).trackedQuest==2,"Track the sample across sessions");
            Check(Progress.hunt==Mastery.Job.Accepted && Progress.salvage==Mastery.Job.Accepted,"Parallel jobs");
            Capture("notices");
            Tap(1130,669); yield return null;
            Check(hub==Hub.Map && mapQuest==Contract.Foundry && destination==Contract.Foundry &&
                !Progress.CanEnter(destination),"Journal highlights locked quest without unlocking it");
            Back(); yield return null;
            Tap(201,482); yield return null;
            Check(page==Page.Town && run.InTown,"Enter town");
            Check(BeginGrab(new Vector2(1230,118)),"Grab nameplate");
            MoveGrab(new Vector2(1150,96),true); yield return null;
            Check(rightShift==new Vector2(-80,-22) && RightAt(new Vector2(922,241)),"Moved right-click target");
            yield return null;
            Check(view==View.Bag && centerpiece==Progress.InSlot(1),"Open equipped item menu");
            rightShift=Vector2.zero;
            Tap(138,855); yield return null;
            var material=EntryRect(layout.Items.Single(e=>e.Supply==0)).center;
            Check(BeginGrab(material),"Grab stack");
            MoveGrab(new Vector2(1521,726),true); yield return null;
            Check(Fixture(LoadRoster(),Builder.Oren).pack.supplyCells[0]==72,"Save moved material");
            Tap(1521,726); yield return null;
            Check(Fixture(LoadRoster(),Builder.Oren).vault[0]==1 && run.Mastery.stock[0]==0,"Store currency");
            Tap(1002,263); yield return null;
            Check(centerpiece.id==arrow.id,"Place in crafting slot");
            RightAt(new Vector2(233,310)); yield return null;
            Check(held==SupplyKind.Ink && fromVault && craftTargets.Count>0,"Target from stash");
            pointer=new Vector2(377,514); yield return null;
            Check(SupplyCount==2,"Early currency gate");
            Capture("town");
            Back(); yield return null;
            Tap(233,312); yield return null;
            Check(run.Mastery.stock[0]==1 && Fixture(LoadRoster(),Builder.Oren).vault[0]==0,"Withdraw currency");
            Tap(205,149); yield return null;
            var loose=Loose(run.Pack).ToList();
            int free=loose.FindIndex(i=>i is RuneItem);
            Check(free>=0 && free<18,"Loose rune");
            var freeCell=EntryRect(layout.Items[free]).center;
            Tap((int)freeCell.x,(int)freeCell.y); yield return null;
            Check(Fixture(LoadRoster(),Builder.Oren).sorted.runes.Single().id==loose[free].id,"Rune stored");
            Tap(200,711); yield return null;
            Capture("runeStash");
            Tap(72,253); yield return null;
            Check(Fixture(LoadRoster(),Builder.Oren).sorted.runes.Count==0,"Withdraw rune");
            Tap(741,415); yield return null;
            Tap(1050,520); yield return null;
            Tap(596,318); yield return null;
            Check(hub==Hub.Map && !Progress.CanEnter(destination),"Locked landmark");
            Capture("route");
            Tap(381,509); yield return null;
            Tap(1310,730); yield return null;
            var persisted=run.Pack.FindTower(arrow.id);
            Check(run.Chosen(persisted)==0 && persisted.tree.wild==arrow.tree.wild &&
                persisted.tree.nodes.SequenceEqual(arrow.tree.nodes) && persisted.tree.links.SequenceEqual(arrow.tree.links),"Map reset");
            Check(run.Mission==Contract.Hoist && run.Count==0 && run.Level(run.Pack.FindTower(arrow.id))==1 &&
                run.Pack.Equipped(arrow.id,Socket.Type)?.id==burst.id,"Fresh map and saved gear");
            var bases=new[]{TowerBase.Arrow,TowerBase.Cannon,TowerBase.Bounce,TowerBase.Vanguard};
            int[] px={450,976,560,710}, py={473,510,245,584};
            for(int wave=1;wave<=10;wave++)
            {
                if (wave<=2)
                {
                    for(int i=wave==1 ? 0 : 3;i<(wave==1 ? 3 : 4);i++)
                    {
                        if (!packOpen) { Tap(1400,740); yield return null; }
                        int index=run.Pack.towers.FindIndex(t=>t.family==bases[i]);
                        Check(index>=0,"Owned "+bases[i]);
                        ScrollPack(index/PageSize-packPage); yield return null;
                        Tap(150,209+47*(index%PageSize)); yield return null;
                        Tap(220,632); yield return null;
                        Tap(px[i],py[i]); yield return null;
                        Check(run.Count==i+1,"Hoist placement "+i);
                    }
                }
                if (wave==3)
                {
                    Tap(80+157*(run.At(1).Item.kitSlot-1),807); yield return null;
                    Tap(1400,740); yield return null;
                    int index=run.Pack.towers.Count+run.Pack.runes.FindIndex(r=>r.family==RuneBase.Shock);
                    ScrollPack(index/PageSize-packPage); yield return null;
                    Tap(150,209+47*(index%PageSize)); yield return null;
                    Tap(220,632); yield return null;
                    Capture("shock");
                    Tap(951,563); yield return null;
                    Check(Fixture(LoadRoster(),Builder.Oren).pack.Equipped(pinned.id,Socket.Type)?.family==RuneBase.Shock && run.Stats(pinned).FireRes==17,"Shock saved with fire resistance");
                }
                if (wave==4)
                {
                    Tap(80+157*(run.At(0).Item.kitSlot-1),807); yield return null;
                    Tap(1400,740); yield return null;
                    int index=run.Pack.towers.Count+run.Pack.runes.FindIndex(r=>r.family==RuneBase.Haste);
                    ScrollPack(index/PageSize-packPage); yield return null;
                    Tap(150,209+47*(index%PageSize)); yield return null;
                    Tap(220,632); yield return null;
                    Tap(951,563); yield return null;
                    Check(run.Pack.Equipped(arrow.id,Socket.Augment)?.family==RuneBase.Haste,"Haste");
                }
                Tap(1410,801); yield return null;
                if (wave==5)
                {
                    Until(118); yield return null;
                    Check(run.Enemies.Exists(e=>e.Boss && e.Reverse),"Mid-boss");
                    Capture("hoist");
                }
                Until(); yield return null;
                Check(Cleared(wave) && Fixture(LoadRoster(),Builder.Oren).xp==50+wave*5+wave/5*5,
                    "Hoist clear "+wave);
                if (wave==3)
                {
                    Check(lastRunes.Any(ev=>ev.Kind=="Shock" && ev.TowerId==pinned.id),"Shock event");
                    Tap(1510,465); yield return null;
                    Tap(1110,145); yield return null;
                    Check(reviewing && reviewRunes && run.Clock==0,"Rune history");
                    Capture("runeHistory");
                    Tap(800,730); yield return null;
                }
                if (wave==MineDefense.LastWave) { Tap(1000,666); yield return null; }
            }
            roster=LoadRoster();
            Check(page==Page.Campaign && Fixture(roster,Builder.Oren).Progress(Contract.Hoist).runs==1 &&
                Fixture(roster,Builder.Oren).Level==3 && Fixture(roster,Builder.Oren).Points==1 && Fixture(roster,Builder.Oren).Has(Gift.Volley),"Hoist persisted");
            Check(Progress.crystals==1,"Contract yields glowstone");
            Tap(561,447); yield return null;
            Capture("cutter");
            Tap(222,681); yield return null;
            Tap(774,412); yield return null;
            Tap(201,482); yield return null;
            Check(Fixture(LoadRoster(),Builder.Oren).crystals==0 && run.Mastery.stock[0]==2,"Crack in town");
            var looseRune=Loose(run.Pack).ToList().FindIndex(i=>i is RuneItem);
            var looseRuneCell=EntryRect(layout.Items[looseRune]).center;
            Tap((int)looseRuneCell.x,(int)looseRuneCell.y); yield return null;
            var recipient=centerpiece as RuneItem;
            Check(recipient!=null,"Select rune for crafting");
            for(int i=0;i<2;i++)
            {
                Check(RightAt(EntryRect(layout.Items.Single(e=>e.Supply==i)).center),"Arm carried currency"); yield return null;
                Tap(285,522); yield return null;
                Check(Fixture(LoadRoster(),Builder.Oren).pack.runes.Single(r=>r.id==recipient.id).rolls.Length==i+1,"Craft at center");
            }
            Tap(741,415); yield return null;
            Tap(1050,520); yield return null;
            Tap(545,709); yield return null;
            Tap(1310,730); yield return null;
            Check(run.Mission==Contract.Sluice && run.Count==0,"Sluice entry");
            var team=new[]{TowerBase.Arrow,TowerBase.Cannon,TowerBase.Bounce,TowerBase.Vanguard,TowerBase.Chime};
            for(int wave=1;wave<=10;wave++)
            {
                if (wave<=2)
                {
                    for(int i=wave==1 ? 0 : 4;i<(wave==1 ? 4 : 5);i++)
                    {
                        if (!packOpen) { Tap(1400,740); yield return null; }
                        int index=run.Pack.towers.FindIndex(t=>t.family==team[i]);
                        Check(index>=0,"Sluice tower "+team[i]);
                        ScrollPack(index/PageSize-packPage); yield return null;
                        Tap(150,209+47*(index%PageSize)); yield return null;
                        Tap(220,632); yield return null;
                        Tap(i==4 ? 356 : px[i],i==4 ? 469 : py[i]); yield return null;
                        Check(run.Count==i+1,"Sluice placement "+i);
                    }
                    if (wave==2) Capture("five");
                }
                if (wave==3)
                {
                    Tap(80+157*(run.At(4).Item.kitSlot-1),807); yield return null;
                    Tap(1400,740); yield return null;
                    int index=run.Pack.towers.Count+run.Pack.runes.FindIndex(r=>r.family==RuneBase.Chain);
                    ScrollPack(index/PageSize-packPage); yield return null;
                    Tap(150,209+47*(index%PageSize)); yield return null;
                    Tap(220,632); yield return null;
                    Check(transfer!=null && run.Project(pinned,0,transfer.Rune).Effect==Operation.TempoAura,"Support preview");
                    Capture("tempo");
                    Tap(620,563); yield return null;
                    Tap(1400,740); yield return null;
                    Check(run.At(2).Item.family==TowerBase.Bounce && run.Stats(run.At(2).Item).Chains>0,"Cancel kept Chain");
                }
                if (wave==4)
                {
                    Tap(80+157*(run.At(0).Item.kitSlot-1),807); yield return null;
                    Tap(1400,740); yield return null;
                    int index=run.Pack.towers.FindIndex(t=>t.family==TowerBase.Arrow && t.id!=arrow.id);
                    Check(index>=0,"Reserve guaranteed");
                    ScrollPack(index/PageSize-packPage); yield return null;
                    Tap(150,209+47*(index%PageSize)); yield return null;
                    var spare=candidate;
                    Check(spare.Name=="Arrow" && spare.Required==1 && spare.itemLevel==3 && spare.rolls.Length>=1,"Usable magic or rare spare");
                    Tap(364,626); yield return null;
                    Check(inspecting && pinned.id==arrow.id && candidate==spare,"Compare bases");
                    var reloaded=Fixture(LoadRoster(),Builder.Oren).pack.FindTower(spare.id);
                    Check(JsonUtility.ToJson(reloaded)==JsonUtility.ToJson(spare),"Gear, rolls and tree reloaded");
                    Capture("rolls");
                    Tap(1220,750); yield return null;
                    int carried=run.XP(arrow.id);
                    Tap(220,632); yield return null;
                    Capture("swap");
                    Tap(650,632); yield return null;
                    Check(!swapping && run.At(0).Item.id==arrow.id && candidate==spare,"Cancel swap");
                    Tap(220,632); yield return null;
                    Tap(950,632); yield return null;
                    Check(pinned==spare && run.At(0).Item==spare && run.Level(spare)==1 && run.Count==5,"Swap");
                    Tap(220,632); yield return null;
                    Tap(950,632); yield return null;
                    Check(pinned.id==arrow.id && run.XP(arrow.id)==carried && carried>0,"Swap back");
                }
                if (wave==6)
                {
                    Tap(80+157*(run.At(0).Item.kitSlot-1),807); yield return null;
                    Tap(1400,740); yield return null;
                    Tap(320,162); yield return null;
                    Check(filter==Filter.Mod && rune?.family==RuneBase.Payload && pinned.id==arrow.id,"Filter mods");
                    Capture("filter");
                    var old=run.Stats(pinned);
                    Tap(220,632); yield return null;
                    Capture("payload");
                    Tap(951,563); yield return null;
                    Check(run.Stats(pinned).Hit==old.Hit*2 && run.Stats(pinned).Interval>old.Interval,"Payload applied");
                }
                Tap(1410,801); yield return null;
                Until(); yield return null;
                Check(Cleared(wave),"Sluice wave "+wave);
                if (wave==MineDefense.LastWave) { Tap(1000,666); yield return null; }
            }
            roster=LoadRoster();
            Check(page==Page.Campaign && Fixture(roster,Builder.Oren).Progress(Contract.Sluice).runs==1 &&
                Fixture(roster,Builder.Oren).xp==170 && Fixture(roster,Builder.Oren).pack.Equipped(arrow.id,Socket.Modification)?.family==RuneBase.Payload,
                "Sluice reload");
            Check(Progress.CanEnter(Contract.Foundry) && Progress.hunt==Mastery.Job.Ready,"Foundry and bounty");
            foreach(var spareGear in Loose(Progress.pack).ToArray())
                if (Progress.pack.FreeCells<40)
                    Check(Progress.Store(builder,spareGear,false,SaveTrade)==null,"Make room for Foundry drops");
            Tap(561,447); yield return null;
            int beforeClaim=Progress.crystals;
            Tap(245,278); yield return null;
            Check(Fixture(LoadRoster(),Builder.Oren).crystals==beforeClaim+1 && Progress.hunt==Mastery.Job.Paid,"Saved turn-in");
            Back(); yield return null;
            Tap(1050,520); yield return null;
            Tap(596,318); yield return null;
            Tap(1310,730); yield return null;
            Check(run.Mission==Contract.Foundry && run.Mastery.Workshop,"Foundry entry");
            var original=run.Pack.FindTower(arrow.id);
            string originalTree=JsonUtility.ToJson(original.tree);
            for(int i=0;i<5;i++)
            {
                if (!packOpen) { Tap(1400,740); yield return null; }
                int index=run.Pack.towers.FindIndex(t=>t.family==team[i]);
                ScrollPack(index/PageSize-packPage); yield return null;
                Tap(150,209+47*(index%PageSize)); yield return null;
                Tap(220,632); yield return null;
                Tap(i==4 ? 356 : px[i],i==4 ? 469 : py[i]); yield return null;
                Check(run.Count==i+1,"Foundry placement "+i);
            }
            for(int wave=1;wave<=10;wave++)
            {
                if (wave==2)
                {
                    Tap(80+157*(run.At(0).Item.kitSlot-1),807); yield return null;
                    Tap(1400,740); yield return null;
                    Tap(120,162); yield return null;
                    Check(SupplyCount==5 && candidate==original && run.Mastery.Workshop,"Currency unlocked");
                    Check(RightAt(new Vector2(590,120)),"Select Twinshard"); yield return null;
                    Tap(110,208); yield return null;
                    Check(original.rolls.Length==0 && held==SupplyKind.Pin && run.Mastery.stock[1]==2,"Reject wrong rarity");
                    Back(); yield return null;
                    Check(!held.HasValue && packOpen,"Canceled currency");
                    Capture("bench");
                    for(int stage=0;stage<4;stage++)
                    {
                        Check(RightAt(new Vector2(500+93*stage,120)),"Select currency"); yield return null;
                        if (stage==2) Capture("seal");
                        Tap(110,208); yield return null;
                        var banked=Fixture(LoadRoster(),Builder.Oren);
                        Check(!held.HasValue && banked.stock[stage]==(stage<2 ? 1 : 0) &&
                            banked.pack.FindTower(original.id).rolls.Length==stage+1 &&
                            banked.pack.Equipped(original.id,Socket.Type).id==burst.id,"Banked craft "+stage);
                    }
                    RightAt(new Vector2(866,120)); yield return null;
                    Capture("repair");
                    Tap(110,208); yield return null;
                    Check(original.rolls.Length==3 && run.Mastery.stock[3]==1 && run.Mastery.stock[4]==0,"Repair refund");
                    RightAt(new Vector2(777,120)); yield return null;
                    Tap(110,208); yield return null;
                    Check(original.rolls.Length==4 && JsonUtility.ToJson(original.tree)==originalTree,"Refit");
                    Tap(1400,740); yield return null;
                }
                if (wave==3)
                {
                    var variant=run.Pack.towers.Single(t=>t.Name=="Cinder");
                    Check(Fixture(LoadRoster(),Builder.Oren).pack.FindTower(variant.id).Base.key=="Cinder","Blueprint saved");
                    Tap(1400,740); yield return null;
                    Tap(120,162); yield return null;
                    int index=visible.IndexOf(variant);
                    ScrollPack(index/PageSize-packPage); yield return null;
                    Tap(150,209+47*(index%PageSize)); yield return null;
                    Tap(365,628); yield return null;
                    Tap(619,211); yield return null;
                    Check(showStats && candidate==variant && run.Stats(candidate).FireRes>=25,"Variant breakdown");
                    Capture("cinder");
                    Back(); yield return null;
                    Back(); yield return null;
                    Tap(1400,740); yield return null;
                }
                if (wave==4)
                {
                    Tap(1400,740); yield return null;
                    Tap(385,166); yield return null;
                    int idx=visible.FindIndex(item=>item is TowerItem t && t.family==TowerBase.Arrow && t.itemLevel>=4);
                    Check(idx>=0,"Rare Arrow reward");
                    ScrollPack(idx/PageSize-packPage); yield return null;
                    pointer=new Vector2(150,209+47*(idx%PageSize)); yield return null;
                    Check(hovered==visible[idx] && !Advanced,"hover rare");
                    Capture("hover");
                    replayAlt=true; yield return null;
                    Check(hovered==visible[idx] && Advanced,"Alt without moving");
                    Capture("advanced");
                    replayAlt=false;
                    Tap(150,209+47*(idx%PageSize)); yield return null;
                    Tap(365,628); yield return null;
                    Check(inspecting && pinned==original && candidate.Rarity==Quality.Rare,"Compare rare");
                    Capture("crafted");
                    Back(); yield return null;
                }
                Tap(1410,801); yield return null;
                Until(); yield return null;
                Check(Cleared(wave),"Foundry wave "+wave);
                if (wave==MineDefense.LastWave) { Tap(1000,666); yield return null; }
            }
            roster=LoadRoster();
            Check(Fixture(roster,Builder.Oren).xp==230 && Fixture(roster,Builder.Oren).Progress(Contract.Foundry).runs==1 &&
                Fixture(roster,Builder.Oren).pack.FindTower(arrow.id).rolls.Length==4 && speaker.mute,"Foundry persisted");
            Tap(890,837); yield return null;
            int firstHit=Atlas.Nodes[5].Links.First(id=>Atlas.Nodes[id].Stat==Focus.Damage);
            int secondHit=Atlas.Nodes[firstHit].Links.First(id=>id!=5);
            int thirdHit=Atlas.Nodes[secondHit].Links.First(id=>id!=firstHit);
            foreach (int node in new[]{firstHit,secondHit,thirdHit,7})
            {
                var pos=NodePosition(node);
                Tap((int)pos.x,(int)pos.y); yield return null;
                Tap((int)passiveCard.x+470,(int)passiveCard.yMax-42); yield return null;
            }
            foreach(int id in new[]{thirdHit,7})
            {
                var pos=NodePosition(id);
                Tap((int)pos.x,(int)pos.y); yield return null;
            }
            Check(refunds.Count==2 && Progress.Has(Gift.Powder),"Preview two allocations without charging");
            Capture("refundPlan");
            Back(); yield return null;
            Check(talents && refunds.Count==0 && Progress.Has(Gift.Powder),"Escape cancels the group");
            Tap(790,841); yield return null;
            Check(Fixture(LoadRoster(),Builder.Oren).Has(Gift.Powder),"Survey cluster");
            foreach (var destination in new[]{Contract.Spillway,Contract.Vault})
            {
                bool flood=destination==Contract.Spillway;
                Check(page==Page.Campaign && Progress.salvage==Mastery.Job.Ready,"Upper contracts");
                Tap(1050,520); yield return null;
                if (flood) Capture("journey");
                Tap(flood ? 788 : 992,487); yield return null;
                Tap(1310,730); yield return null;
                Check(run.Mission==destination && run.Count==0 && run.Level(run.Pack.FindTower(arrow.id))==1,
                    "New map "+destination);
                var places=flood ? new[]{new Point(373,351),new Point(843,435),new Point(610,290),
                    new Point(162,529),new Point(284,319)} :
                    new[]{new Point(873,354),new Point(323,568),new Point(645,408),
                    new Point(1060,516),new Point(944,303)};
                for(int i=0;i<5;i++)
                {
                    if (!packOpen) { Tap(1400,740); yield return null; }
                    int index=run.Pack.towers.FindIndex(t=>t.family==team[i]);
                    ScrollPack(index/PageSize-packPage); yield return null;
                    Tap(150,209+47*(index%PageSize)); yield return null;
                    Tap(220,632); yield return null;
                    Tap((int)places[i].X,(int)places[i].Y); yield return null;
                    Check(run.Count==i+1,"Zone placement "+i);
                }
                Tap(80+157*(run.At(0).Item.kitSlot-1),807); yield return null;
                int range=run.Stats(pinned).Radius;
                Check(terrain && currentMap==run.Map && pinned==run.At(0).Item,"Zone terrain");
                Capture(flood ? "spillway" : "vault");
                for(int wave=1;wave<=10;wave++)
                {
                    Tap(1410,801); yield return null;
                    if (wave==5)
                    {
                        Until(run.CalmTicks+8); yield return null;
                        int percent=Progress.Attribute(builder,Aptitude.Precision)/10+Progress.Increase(Focus.Range);
                        double penalty=flood ? 0 : 50+percent*.5;
                        Check(run.HazardActive && Math.Abs(range-run.Stats(pinned).Radius-penalty)<=.5,"Hazard");
                        Capture(flood ? "surge" : "eclipse");
                    }
                    Until(); yield return null;
                    Check(Cleared(wave),destination+" wave "+wave);
                    if (wave==MineDefense.LastWave) { Tap(1000,666); yield return null; }
                }
                roster=LoadRoster();
                Check(Fixture(roster,Builder.Oren).Progress(destination).runs==1 && Fixture(roster,Builder.Oren).xp==(flood ? 290 : 350),"Zone reload");
                if (flood)
                {
                    Check(page==Page.Ledger && Fixture(roster,Builder.Oren).NeedsTraining,"Ledger ready");
                    Capture("ledger");
                    Tap(1230,750); yield return null;
                    roster=LoadRoster();
                    Tap(1450,818); yield return null;
                    Check(page==Page.Ledger && Fixture(roster,Builder.Oren).NeedsTraining,"Resume ledger");
                    Tap(475,620); yield return null;
                    roster=LoadRoster();
                    Check(page==Page.Campaign && !Fixture(roster,Builder.Oren).NeedsTraining &&
                        !Fixture(roster,Builder.Oren).Specialize(builder,1),"Ledger grants no vow");
                }
            }
            int points=Fixture(roster,Builder.Oren).Points;
            Check(page==Page.Ending && !Fixture(roster,Builder.Oren).ExpeditionsUnlocked,"Cargo pending");
            Tap(390,274); yield return null;
            Check(page==Page.Ending && line==1 && !Progress.ExpeditionsUnlocked,"Show the ending before claiming");
            Back(); yield return null;
            roster=LoadRoster();
            Tap(1450,818); yield return null;
            Check(page==Page.Ending && line==0 && Fixture(roster,Builder.Oren).Points==points,"Resume ending");
            Tap(1322,654); yield return null;
            Capture("ending");
            Tap(1322,654); yield return null;
            roster=LoadRoster();
            Tap(790,841); yield return null;
            Check(page==Page.Campaign && talents && Fixture(roster,Builder.Oren).Points==points+1 &&
                Fixture(roster,Builder.Oren).ExpeditionsUnlocked && !Fixture(roster,Builder.Oren).ReturnCargo() && speaker.mute,"Final quest reward");
            for(int i=0;i<2;i++)
            {
                var vow=AscentPosition(i);
                Tap((int)vow.x,(int)vow.y); yield return null;
                Check(inspected==-i-1,"Select Ascendancy");
                Tap((int)passiveCard.x+470,(int)passiveCard.yMax-42); yield return null;
            }
            var specialist=Fixture(LoadRoster(),Builder.Oren);
            Check(specialist.Has(Discipline.Watch) && specialist.AscentPoints==0 && specialist.Points==points+1,"Spend two Ascendancy points");
            Capture("specialist");
            var chosenVow=AscentPosition(1);
            Tap((int)chosenVow.x,(int)chosenVow.y); yield return null;
            Tap(1410,40); yield return null;
            Tap((int)chosenVow.x,(int)chosenVow.y); yield return null;
            var vowRefund=Fixture(LoadRoster(),Builder.Oren);
            Check(vowRefund.AscentPoints==1 && vowRefund.Points==points+1 && vowRefund.Coins==specialist.Coins-Mastery.RefundPrice,
                "Ascendancy refund");
            Tap((int)passiveCard.x+470,(int)passiveCard.yMax-42); yield return null;
            CenterAtlas(); yield return null;
            var travel=NodePosition(Atlas.FirstRoad+12);
            Tap((int)travel.x,(int)travel.y); yield return null;
            Check(inspected==Atlas.FirstRoad+12 && !travelChoice.HasValue,"Choose a road stat");
            Tap((int)passiveCard.x+104,(int)passiveCard.y+106); yield return null;

            Tap((int)passiveCard.x+470,(int)passiveCard.yMax-42); yield return null;
            var traveler=Fixture(LoadRoster(),Builder.Oren);
            Check(traveler.Attribute(Builder.Oren,Aptitude.Command)==15 && traveler.Points==points &&
                traveler.CanUse(Builder.Oren,traveler.pack.towers.Concat(traveler.sorted.towers).First(t=>t.Name=="Cinder")),"Travel unlocks Cinder");
            Tap(790,841); yield return null;
            Tap(1390,571); yield return null;
            int scrap=Fixture(roster,Builder.Oren).Scrap;
            Check(page==Page.Surveys && scrap>=1 && tier==1,"Expedition board");
            Tap(200,688); yield return null;
            Tap(1140,278); yield return null;
            Tap(780,458); yield return null;
            Tap(1230,458); yield return null;
            Check(!ClickAt(new Vector2(1270,790)),"Locked payment button disabled"); yield return null;
            Check(page==Page.Surveys && site==Contract.Vault && tier==2 &&
                risks==(Risk.Reach|Risk.Fury) && Fixture(roster,Builder.Oren).Scrap==scrap,"Reject locked tier");
            Tap(952,278); yield return null;
            Tap(971,458); yield return null;
            Check(risks==(Risk.Reach|Risk.Fury|Risk.Migration),"Optional visitors");
            Capture("expeditions");
            Tap(971,458); yield return null;
            Tap(220,790); yield return null;
            Check(Fixture(LoadRoster(),Builder.Oren).Scrap==scrap && page==Page.Campaign,"Cancel expedition");
            Back(); yield return null;
            Tap(801,425); yield return null;
            Tap(1450,818); yield return null;
            Tap(1390,571); yield return null;
            Tap(780,458); yield return null;
            Tap(1230,458); yield return null;
            Tap(1270,790); yield return null;
            Check(run.Paid && Fixture(roster,Builder.Oren).Scrap==scrap-1 && Fixture(LoadRoster(),Builder.Oren).Scrap==scrap-1,"Pay once");
            var trips=ExpeditionRoute(team,arrow.id,scrap);
            while (trips.MoveNext()) yield return null;
            // Take a second builder through a fresh socket-free rescue and a full replay.
            Tap(1215,316); yield return null;
            Tap(1450,818); yield return null;
            Check(builder==Builder.Hag && Fixture(roster,Builder.Hag).pack.towers.Count==0,"Fresh Hag");
            Capture("hagChoice");
            for (int attempt=0;attempt<2;attempt++)
            {
                if (attempt>0)
                {
                    Tap(1050,520); yield return null;
                    Tap(148,459); yield return null;
                    Tap(1310,730); yield return null;
                }
                for (int beat=0;beat<4;beat++) { Tap(580,240); yield return null; }
                Check(page==Page.Field && run.Count==0 && run.Level(candidate)==1,"No retained field levels");
                Tap(220,632); yield return null;
                Tap(560,245); yield return null;
                for(int wave=1;wave<=MineDefense.LastWave;wave++)
                {
                    if (wave==4 || wave==7)
                    {
                        var family=wave==4 ? TowerBase.Cannon : TowerBase.Bounce;
                        int index=run.Pack.towers.FindIndex(t=>t.family==family);
                        Tap(1400,740); yield return null;
                        ScrollPack(index/PageSize-packPage); yield return null;
                        Tap(150,209+47*(index%PageSize)); yield return null;
                        Tap(220,632); yield return null;
                        if (wave==4) Tap(976,510); else Tap(450,473);
                        yield return null;
                    }
                    Tap(1410,801); yield return null;
                    if (wave==10 && attempt==0)
                    {
                        Until(173); yield return null;
                        Capture("noSockets");
                    }
                    Until(); yield return null;
                    if (wave==5 && attempt==0)
                    {
                        Tap(1355,465); yield return null;
                        Check(meterOpen && run.History.Any(r=>r.wave==1),"Meter archive");
                        Tap(1200,122); yield return null;
                        Tap(1200,268); yield return null;
                        var firstWave=run.Measure(run.At(0).Item.id,segment);
                        Check(segment==1 && firstWave.Total>0 && firstWave.Total==run.History.Single(r=>
                            r.wave==1 && r.id==run.At(0).Item.id).Total,"First wave Hag");
                        Tap(1200,122); yield return null;
                        Tap(1200,185); yield return null;
                        Check(segment==-1 && run.Records.All(d=>run.Measure(d.Item.id,-1).Total==d.Damage),"Overall history");
                        Tap(300,265); yield return null;
                        Check(run.Measure(meterItem.id,-1).damage[(int)Delivery.Fateweave]>0,"Hag periodic damage");
                        Capture("fateweave");
                        Tap(1250,750); yield return null;
                    }
                    Check(Cleared(wave) && run.Mastery.xp==attempt*50 &&
                          run.Pack.runes.TrueForAll(r=>string.IsNullOrEmpty(r.towerId)),"Hag wave "+wave);
                    if (wave==MineDefense.LastWave) { Tap(1000,666); yield return null; }
                }
                if (attempt==0)
                {
                    for (int beat=1;beat<=3;beat++)
                    {
                        Tap(1295,758); yield return null;
                        Check(page==Page.Homecoming && line==beat && Progress.AwaitingPell,"Reveal before claiming");
                    }
                    Tap(385,282); yield return null;
                    Check(!talents && Fixture(roster,Builder.Hag).Points==1,"Click to claim once");
                    Tap(790,841); yield return null;
                    Check(talents && vocation && illustrated==Builder.Hag && !Progress.ExpeditionsUnlocked,"Hag artwork");
                    Capture("hagPath");
                    var hagProgress=Progress;
                    foreach(var role in Guild.Origins)
                    {
                        builder=role;
                        int region=Guild.Region(role);
                        var sample=new Mastery {xp=700};
                        roster.Current.progress=sample;
                        zoom=region==0 || region==2 ? .83f : .76f;
                        atlasCenter=mapWindow.center-AxisVector(region)*793*zoom;
                        for(int side=0;side<2;side++)
                        {
                            int root=4*region+side,goal=root+2;
                            int one=Atlas.Nodes[root].Links.Where(i=>Atlas.Nodes[i].Stat!=Focus.Travel).ElementAt(side);
                            int two=Atlas.Nodes[one].Links.Single(i=>i!=root);
                            int three=Atlas.Nodes[two].Links.Single(i=>i!=one);
                            foreach(int id in new[]{root,one,two,three,goal})
                                Check(sample.Learn(role,id),"Reach first notable");
                            var choices=Atlas.Nodes[goal].Links.Where(i=>i>=Atlas.FirstNearby).ToArray();
                            Check(choices.Length==3 && choices.All(i=>sample.Available(role,i)),"Three forward choices");
                            foreach(int choice in choices)
                            {
                                // Clicking clears the control list until the next repaint.
                                yield return null;
                                var location=NodePosition(choice);
                                Tap((int)location.x,(int)location.y);
                                Check(inspected==choice,"Select point six for "+role);
                                ClearSelection();
                            }
                            // Show the shared route from one side and an independent one from the other.
                            int step=choices[side];
                            int target=Atlas.Nodes[step].Links.Single(i=>i!=goal);
                            Check(sample.Learn(role,step),"Commit point six");
                            yield return null;
                            var destination=NodePosition(target);
                            Tap((int)destination.x,(int)destination.y);
                            Check(inspected==target,"Select the next notable for "+role);
                            ClearSelection();
                            Check(sample.Learn(role,target) && Atlas.Nodes[target].Notable,
                                "Allocate the next notable in two picks");
                        }
                        Check(sample.ValidPath(role) && sample.Spent==14 && sample.roads.Length==0,"Both paths without travel");
                        pointer=new Vector2(100,20);
                        yield return null;
                        Capture("pair"+role);
                    }
                    builder=Builder.Hag;
                    var example=new Mastery {xp=2500};
                    roster.Current.progress=example;
                    zoom=.214f;
                    atlasCenter=mapWindow.center;
                    pointer=new Vector2(100,20);
                    yield return null;
                    Capture("sixStarts");
                    // Allocate through the same adjacency checks as a player.
                    int west=Atlas.FirstRoad+16;
                    foreach(int id in new[]{8,west,west+1,west+2,west+3})
                        Check(example.Learn(builder,id),"Enter the highway");
                    int junction=Atlas.Nodes[west+3].Links.Single(Atlas.OnHighway);
                    for(int step=0;step<36;step++)
                    {
                        Check(example.Learn(builder,junction),"Walk the highway");
                        if (step<35) junction=Atlas.Nodes[junction].Links.First(id=>Atlas.OnHighway(id) && !example.Knows(id));
                    }
                    Check(example.ValidPath(builder) && example.Spent==41,"Full attribute circuit");
                    yield return null;
                    Capture("highway");
                    roster.Current.progress=hagProgress;
                    CenterAtlas();
                    yield return null;
                    Tap(790,841); yield return null;
                }
                var again=LoadRoster();
                Check(page==Page.Campaign && Fixture(again,Builder.Hag).clears==attempt+1 && Fixture(again,Builder.Hag).xp==50 &&
                      Fixture(again,Builder.Hag).Points==1 && Fixture(again,Builder.Hag).stock[0]==1 && Fixture(again,Builder.Hag).stock[1]==1 && Fixture(again,Builder.Oren).Has(Gift.Volley),"One level across repeats");
            }
            Back(); yield return null;
            Tap(801,425); yield return null;
            string firstHagId=roster.selected;
            Tap(1100,819); yield return null;
            Tap(875,655); yield return null;
            Step(1.9f); yield return null;
            Tap(1410,835); yield return null;
            Check(page==Page.Creation && !chosenClass,"Click during door opening");
            Tap(1260,590); yield return null;
            foreach(char c in "Briar") TypeName(c);
            yield return null;
            Tap(1200,834); yield return null;
            Back(); yield return null;
            roster=LoadRoster();
            Check(roster.Current.role==Builder.Hag && roster.selected!=firstHagId && Progress.Level==1 &&
                Progress.pack.towers.Count==0 && roster.entries.Single(c=>c.id==firstHagId).progress.Level==2,"Separate Hags");
            Capture("twoHags");
            Tap(1270,811); yield return null;
            Back(); yield return null;
            Check(roster.entries.Count==7,"Cancel delete");
            Tap(1270,811); yield return null;
            Tap(1390,661); yield return null;
            Check(LoadRoster().entries.Count==6 && roster.entries.Any(c=>c.id==firstHagId),"Delete one Hag");
            Tap(1160,665); yield return null;
            Tap(1450,818); yield return null;
            Tap(1300,703); yield return null;
            Tap(240,821); yield return null;
            Tap(526,824); yield return null;
            Tap(526,824); yield return null;
            Check(run.Builder==Builder.Mara && run.Brace && run.Count==0 && run.Pack.towers.Count==1,"Builder switch");
            Tap(220,632); yield return null;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftArrow)); yield return null;
            HandleInput();
            Check(pointer.x<450 && placing!=null,"Keyboard movement");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter)); yield return null;
            HandleInput();
            Check(placing==null && run.Count==1,"Keyboard placement");
            InputSystem.RemoveDevice(keyboard);
            yield return null;
            Tap(1500,34); yield return null;
            Tap(750,540); yield return null;
            Check(page==Page.Title && !paused,"Leave campaign via main menu");
            Tap(710,844); yield return null;
            Check(page==Page.List && roster.Current.role==Builder.Mara,"Resume selection");
            var pack = Fixture(roster,Builder.Mara).pack;
            var first = pack.Add(TowerBase.Arrow);
            var second = pack.Add(TowerBase.Arrow);
            var fire = pack.Add(RuneBase.Fireburst);
            Check(pack.Preview(fire.id, first.id).Confirm(), "Equip");
            Save();
            Check(pack.Preview(fire.id, second.id).Confirm(), "Move");
            var cancel = pack.Preview(fire.id, first.id);
            Check(cancel != null && cancel.From == second.id, "Preview");
            Save();
            var copy = LoadRoster();
            Check(saved && Fixture(copy,Builder.Mara).pack.Equipped(second.id, Socket.Type)?.id == fire.id &&
                Fixture(copy,Builder.Mara).pack.Equipped(first.id, Socket.Type) == null &&
                Fixture(copy,Builder.Oren).pack.FindTower(first.id) == null, "Reload gear by owner");
            File.WriteAllText(profile, "{}");
            roster = LoadRoster();
            Check(recoveredBackup && Fixture(roster,Builder.Mara).pack.Equipped(first.id, Socket.Type)?.id == fire.id, "Backup recovery");
            Save();
            Check(saved && LoadRoster().IsValid(), "Repair primary");
            var loadoutTest=LiveLoadout();
            while(loadoutTest.MoveNext()) yield return loadoutTest.Current;
            const string legacy = "{\"mara\":{\"xp\":50,\"force\":1},\"oren\":{\"xp\":10}}";
            profile = Path.Combine(evidence,"migrated.json");
            File.WriteAllText(legacyProfile,legacy);
            roster=LoadRoster(out var migratedRoster);
            Check(roster.entries.Count==2 && roster.IsValid(),"Import played slots only");
            Check(migratedRoster.IsValid() && migratedRoster.mara.force == 1 && migratedRoster.oren.xp == 10 &&
                migratedRoster.mara.pack.towers.Count == 0, "Legacy import");
            Save();
            Check(saved && File.ReadAllText(legacyProfile) == legacy, "Preserve legacy file");
            File.WriteAllText(profile,"{\"version\":1,\"mara\":"+JsonUtility.ToJson(migratedRoster.mara)+
                ",\"oren\":"+JsonUtility.ToJson(migratedRoster.oren)+"}");
            LoadRoster(out migratedRoster);
            Check(migratedRoster.IsValid() && migratedRoster.mara.force==1 && migratedRoster.oren.xp==10 &&
                migratedRoster.hag.pack.towers.Count==0 && migratedRoster.cantor.Points==0,"Upgrade two-builder roster");
            var oldTower=migratedRoster.oren.pack.Add(TowerBase.Cannon);
            var oldRune=migratedRoster.oren.pack.Add(RuneBase.Ignite);
            Check(migratedRoster.oren.pack.Preview(oldRune.id,oldTower.id).Confirm(),"Legacy socket");
            string legacyTower=JsonUtility.ToJson(oldTower.tree);
            string v3=JsonUtility.ToJson(migratedRoster).Replace("\"version\":"+Roster.Version,"\"version\":3")
                .Replace(",\"tree\":"+legacyTower,"");
            File.WriteAllText(profile,v3);
            LoadRoster(out migratedRoster);
            Check(!v3.Contains("\"tree\":") && migratedRoster.IsValid() &&
                migratedRoster.oren.pack.Equipped(oldTower.id,Socket.Type)?.id==oldRune.id &&
                JsonUtility.ToJson(migratedRoster.oren.pack.FindTower(oldTower.id).tree)==legacyTower,"Upgrade v3 gear");
            string v4=JsonUtility.ToJson(migratedRoster).Replace("\"version\":"+Roster.Version,"\"version\":4")
                .Replace(",\"rolls\":[]","").Replace(",\"frame\":0","");
            File.WriteAllText(profile,v4);
            LoadRoster(out migratedRoster);
            var migrated=migratedRoster.oren.pack.FindTower(oldTower.id);
            Check(!v4.Contains("\"rolls\":") && migratedRoster.IsValid() && migrated.Rarity==Quality.Common &&
                JsonUtility.ToJson(migrated.tree)==legacyTower && migratedRoster.oren.pack.Equipped(migrated.id,Socket.Type)?.id==oldRune.id,
                "Upgrade v4 inventory");
            string v5=JsonUtility.ToJson(migratedRoster).Replace("\"version\":"+Roster.Version,"\"version\":5")
                .Replace(",\"stock\":[0,0,0,0,0]","").Replace(",\"refits\":0","");
            File.WriteAllText(profile,v5);
            LoadRoster(out migratedRoster);
            Check(!v5.Contains("\"stock\":") && migratedRoster.IsValid() && migratedRoster.oren.stock.All(n=>n==0) &&
                migratedRoster.oren.pack.Equipped(oldTower.id,Socket.Type)?.id==oldRune.id,"Upgrade v5 workshop");
            foreach (int previous in new[]{6,7,8,9,10,11,12,13})
            {
                string prior=JsonUtility.ToJson(migratedRoster).Replace("\"version\":"+Roster.Version,"\"version\":"+previous)
                    .Replace(",\"discipline\":0","").Replace(",\"returnedCargo\":false","");
                File.WriteAllText(profile,prior);
                LoadRoster(out migratedRoster);
                Check(!recoveredBackup && !prior.Contains("\"discipline\":") && migratedRoster.IsValid() &&
                    !migratedRoster.oren.ExpeditionsUnlocked && migratedRoster.oren.discipline==Discipline.None &&
                    migratedRoster.oren.pack.Equipped(oldTower.id,Socket.Type)?.id==oldRune.id,"Upgrade v"+previous+" quests");
            }
            var priorBook=Characters.Import(migratedRoster);
            priorBook.version=16;
            var oldBuilder=Fixture(priorBook,Builder.Oren);
            oldBuilder.xp=150;
            oldBuilder.passives=80;
            oldBuilder.learned=new[]{18};
            File.WriteAllText(profile,JsonUtility.ToJson(priorBook));
            var refunded=Fixture(LoadRoster(),Builder.Oren);
            Check(refunded.Points==3 && refunded.Spent==0 && refunded.pack.Equipped(oldTower.id,Socket.Type)?.id==oldRune.id,
                "Refund old paths without losing sockets");
            priorBook.version=18;
            oldBuilder.learned=new[]{Atlas.FirstRoad+8};
            oldBuilder.roads=new[]{Aptitude.Command};
            File.WriteAllText(profile,JsonUtility.ToJson(priorBook));
            var rerouted=Fixture(LoadRoster(),Builder.Oren);
            Check(rerouted.Points==1 && rerouted.Has(Gift.Reach) && !rerouted.Has(Gift.Draw) &&
                rerouted.Attribute(Builder.Oren,Aptitude.Command)==15 && rerouted.Coins==oldBuilder.Coins &&
                rerouted.pack.Equipped(oldTower.id,Socket.Type)?.id==oldRune.id,"Reprice v18 paths and preserve road, gold and socket");
            priorBook.version=19;
            oldBuilder.passives=1<<4;
            oldBuilder.learned=new[]{Atlas.FirstRoad+8,Atlas.FirstRoad+9,6};
            oldBuilder.roads=new[]{Aptitude.Command,Aptitude.Precision};
            oldBuilder.xp=200;
            File.WriteAllText(profile,JsonUtility.ToJson(priorBook));
            var separated=Fixture(LoadRoster(),Builder.Oren);
            Check(separated.Spent==3 && !separated.Has(Gift.Draw) && separated.roads.SequenceEqual(oldBuilder.roads)
                && separated.Coins==oldBuilder.Coins,"Retain v19 highway and return disconnected shortcut");
            priorBook.version=20;
            int lane=Atlas.FirstLane+12; // Oren's original inner lane and onward road
            oldBuilder.passives=(1<<4)|(1<<6);
            oldBuilder.learned=new[]{lane,lane+1,lane+2,lane+5,Atlas.FirstRoad+8};
            oldBuilder.roads=new[]{Aptitude.Command,Aptitude.Precision};
            oldBuilder.xp=350;
            File.WriteAllText(profile,JsonUtility.ToJson(priorBook));
            var shifted=Fixture(LoadRoster(),Builder.Oren);
            Check(shifted.Spent==7 && shifted.Has(Gift.Draw) && !shifted.Knows(lane+5) &&
                shifted.TravelEffect(Atlas.FirstRoad+8)=="+5 Precision" && shifted.TravelEffect(Atlas.FirstRoad+9)=="+5 Command" &&
                shifted.pack.Equipped(oldTower.id,Socket.Type)?.id==oldRune.id && shifted.Coins==oldBuilder.Coins,
                "Preserve v20 attributes, chosen road, gold and sockets");
            const string future = "{\"version\":999}";
            File.WriteAllText(profile,future);
            roster = LoadRoster();
            Save();
            Check(!saved && File.ReadAllText(profile)==future, "Protect future schema");
            File.Delete(profile);
            File.Delete(legacyProfile);
        }
    }
}
