using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RuneTD
{
    public sealed partial class LanternRun : MonoBehaviour
    {
        enum Page { Title, List, League, Arrival, Creation, Story, Field, Homecoming, Campaign, Ledger, Ending, Surveys, Town }
        Page page;
        Builder builder;
        Characters roster;
        Mastery Progress => roster.Current.progress;
        string CharacterName => roster.Current.name;
        MineDefense run;
        int tracePage, line, metric, speed = 1, packPage;
        bool reviewing, paused, saved = true, talents, packOpen, liveStats;
        TowerItem pinned, candidate, placing;
        RuneItem rune;
        Inventory.Transfer transfer;
        float clock, time, breachAge;
        string impact;
        string profile, legacyProfile;
        bool protectProfile, recoveredBackup;
        Texture2D tavern, sheet, mine, gear;
        Font serif, sans;
        AudioSource speaker;
        AudioClip click, glass, thump, shot;
        readonly List<Strike> strikes = new List<Strike>();
        struct Strike { public TowerBase Family; public Point From, To; public bool Direct, Jump, Chain; public int Damage; public float Age; }

        void OnEnable() { if (!replaying) BindKeyboard(Keyboard.current); }
        void OnDisable() => BindKeyboard(null);

        void Awake()
        {
            TowerCatalog.Install(JsonUtility.FromJson<TowerCatalog>(Resources.Load<TextAsset>("Towers").text));
            RuneRule.Install(JsonUtility.FromJson<RuneCatalog>(Resources.Load<TextAsset>("Runes").text));
            Application.targetFrameRate = 60;
            tavern = Resources.Load<Texture2D>("Tavern");
            sheet = Resources.Load<Texture2D>("Lookouts");
            mine = Resources.Load<Texture2D>("Mine");
            gear = Resources.Load<Texture2D>("Gear");
            serif = Font.CreateDynamicFontFromOSFont(new[] {"Georgia", "Cambria", "Arial"}, 32);
            sans = Font.CreateDynamicFontFromOSFont(new[] {"Segoe UI", "Arial"}, 22);
            speaker = gameObject.AddComponent<AudioSource>();
            // Keep the cues available while playtesting silently.
            speaker.mute = true;
            click = Sound(480, .075f, .1f);
            glass = Sound(1100, .38f, .14f);
            thump = Sound(105, .38f, .35f);
            shot = Sound(290, .12f, .08f);
            profile = Path.Combine(Application.persistentDataPath, "roster.json");
            legacyProfile = Path.Combine(Application.persistentDataPath, "builders.json");
            ConfigureReplay();
            if (replaying) BindKeyboard(null);
            roster = LoadRoster();
        }

        // Short synthesized impacts. No external sound assets needed.
        static AudioClip Sound(float hz, float duration, float volume)
        {
            float[] data = new float[(int)(duration * 22050)];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / 22050f, u = t / duration;
                float phase = 2 * Mathf.PI * hz * t * (1 - u * (hz < 500 ? .35f : .015f));
                data[i] = volume * (Mathf.Sin(phase) + .35f * Mathf.Sin(2.45f * phase))
                    * Mathf.Min(1, t * 300) * Mathf.Pow(1 - u, 3);
            }
            var clip = AudioClip.Create("Cue", data.Length, 1, 22050, false);
            clip.SetData(data, 0);
            return clip;
        }

        Characters LoadRoster() => LoadRoster(out _);

        Characters LoadRoster(out Roster old)
        {
            old=null;
            // The prototype's builders.json remains a read-only migration source.
            bool migrate = !File.Exists(profile) && !File.Exists(profile + ".bak");
            string source = migrate ? legacyProfile : profile;
            bool found = false;
            foreach (string path in new[] {source, source + ".bak"})
            {
                if (!File.Exists(path)) continue;
                found = true;
                try
                {
                    var data = File.ReadAllText(path);
                    var loaded = new Roster { version=0, mara=null, oren=null, hag=null, warden=null, fletch=null, cantor=null };
                    JsonUtility.FromJsonOverwrite(data, loaded);
                    if (loaded.version>=14 && loaded.version<=Characters.Version)
                    {
                        var book=JsonUtility.FromJson<Characters>(data);
                        if (loaded.version<17)
                            foreach(var c in book.entries) c.progress.MigrateTree(c.role);
                        if (loaded.version<18)
                            foreach(var c in book.entries) c.progress.MigrateVows(c.role);
                        if (loaded.version<21)
                            foreach(var c in book.entries) c.progress.MigrateOpenings(c.role,loaded.version==20);
                        book.version=Characters.Version;
                        if (!book.IsValid()) continue;
                        recoveredBackup=path!=source;
                        return book;
                    }
                    if (loaded.version > Roster.Version)
                    {
                        protectProfile = true;
                        break;
                    }
                    if (migrate && loaded.mara != null && loaded.oren != null)
                    {
                        loaded.version=1;
                        loaded.mara.pack = new Inventory();
                        loaded.oren.pack = new Inventory();
                    }
                    if (loaded.version==1)
                    {
                        loaded.warden=new Mastery();
                        loaded.fletch=new Mastery();
                        loaded.hag=new Mastery();
                        loaded.cantor=new Mastery();
                        loaded.version=2;
                    }
                    if (loaded.version==2)
                    {
                        foreach (var who in Guild.Order)
                        {
                            var m=loaded.For(who);
                            if (m!=null) m.contracts=new List<ContractRecord>();
                        }
                        loaded.version=3;
                    }
                    if (loaded.version==3)
                    {
                        foreach (var who in Guild.Order)
                        {
                            var towers=loaded.For(who)?.pack?.towers;
                            if (towers==null) continue;
                            foreach (var t in towers)
                                if (t!=null && Guid.TryParseExact(t.id,"N",out _) && Enum.IsDefined(typeof(TowerBase),t.family))
                                    t.tree=TowerTree.Generate(t);
                        }
                        loaded.version=4;
                    }
                    if (loaded.version==4)
                    {
                        foreach (var who in Guild.Order)
                        {
                            var pack=loaded.For(who)?.pack;
                            if (pack?.towers==null || pack.runes==null) continue;
                            foreach (var t in pack.towers)
                            {
                                t.frame=FrameKind.Standard;
                                t.rolls=Array.Empty<Affix>();
                            }
                            foreach (var jewel in pack.runes)
                            {
                                jewel.itemLevel=1;
                                jewel.rolls=Array.Empty<Affix>();
                            }
                        }
                        loaded.version=5;
                    }
                    if (loaded.version==5)
                    {
                        foreach (var who in Guild.Order)
                            if (loaded.For(who)!=null) loaded.For(who).stock=new int[5];
                        loaded.version=6;
                    }
                    // New contract IDs must not be mistaken for a damaged v6 profile by RC5.
                    if (loaded.version==6)
                    {
                        loaded.version=7;
                    }
                    if (loaded.version==7)
                    {
                        foreach (var who in Guild.Order)
                        {
                            var m=loaded.For(who);
                            if (m==null) continue;
                            m.discipline=Discipline.None;
                            m.returnedCargo=false;
                        }
                        loaded.version=8;
                    }
                    if (loaded.version==8)
                    {
                        foreach (var who in Guild.Order)
                            if (loaded.For(who)!=null) loaded.For(who).highestTier=0;
                        loaded.version=9;
                    }
                    if (loaded.version==9)
                    {
                        foreach (var who in Guild.Order)
                            if (loaded.For(who)!=null) loaded.For(who).ticket=new Ticket();
                        loaded.version=10;
                    }
                    // Shock has a new persistent item ID. Older players must leave this save alone.
                    if (loaded.version==10) loaded.version=11;
                    if (loaded.version==11) loaded.version=12;
                    if (loaded.version==12)
                    {
                        foreach (var who in Guild.Order)
                        {
                            var m=loaded.For(who);
                            if (m==null) continue;
                            m.general=new Inventory();
                            m.sorted=new Inventory();
                            m.vault=new int[5];
                            m.crystals=0;
                        }
                        loaded.version=Roster.Version;
                    }
                    foreach(var role in Guild.Order) { loaded.For(role)?.MigrateTree(role); loaded.For(role)?.MigrateVows(role); loaded.For(role)?.MigrateOpenings(role); }
                    if (!loaded.IsValid()) continue;
                    recoveredBackup = !migrate && path != source;
                    old=loaded;
                    return Characters.Import(loaded);
                }
                catch (Exception ex) { Debug.LogWarning(ex.Message); }
            }
            if (found) { protectProfile = true; saved = false; }
            return new Characters();
        }

        void Save()
        {
            if (protectProfile || !roster.IsValid()) { saved = false; return; }
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(profile));
                File.WriteAllText(profile + ".tmp", JsonUtility.ToJson(roster, true));
                if (File.Exists(profile)) File.Replace(profile + ".tmp", profile, recoveredBackup ? null : profile + ".bak");
                else File.Move(profile + ".tmp", profile);
                recoveredBackup = false;
                saved = true;
            }
            catch (Exception ex)
            {
                saved = false;
                Debug.LogWarning(ex.Message);
            }
        }

        void Show(Page next)
        {
            page = next;
            grab=Grab.None; dragging=false;
            bagVisible=false;
            groundIndex=0;
            pendingDelete=null;
            lastRow=null;
            if (next==Page.List) listPage=Math.Max(0,roster.entries.IndexOf(roster.Current))/Rows;
            if (next==Page.Arrival) { chosenClass=false; draftName=""; builder=Guild.Order[0]; }
            sceneTime=0;
            meterOpen=segmentMenu=false;
            held=null;
            tradeNote=null;
            showStats=false;
            hub=Hub.Square;
            filter=Filter.All;
            inspecting = swapping = reviewing = paused = talents = packOpen = false;
            treeItem = pinned = candidate = placing = socketHost = null;
            rune = null;
            transfer = null;
            packPage = line = 0;
            ResetFocus();
        }

        void Begin() => EnterMine(false);
        void Restart() => EnterMine(run.Drill,run.Mission);
        void EnterMine(bool practice, Contract mission=Contract.Rescue,MineDefense booked=null)
        {
            Show(Page.Field);
            ClearHistory();
            run = booked ?? new MineDefense(builder, Progress,practice,mission);
            run.Impact += (e,d,damage,hateful) =>
            {
                strikes.Add(new Strike { From=e.Position, To=d.Position, Damage=-damage, Direct=hateful });
                speaker.PlayOneShot(thump,.7f);
            };
            run.Jump += (from,to,chain) => strikes.Add(new Strike { From=from, To=to, Jump=true, Chain=chain });
            run.Hit += (d, pos, amount, direct) =>
            {
                strikes.Add(new Strike { Family=d.Item.family, From=d.Position, To=pos, Damage=amount, Direct=direct, Chain=direct && run.Stats(d.Item).Effect==Operation.Arc });
                if (direct) speaker.PlayOneShot(shot);
            };
            run.Breach += shield =>
            {
                impact = shield ? "BRACE BROKEN" : "−1 CRYSTAL";
                breachAge = 0;
                speaker.PlayOneShot(thump);
            };
            candidate = run.Mastery.InSlot(1) ?? run.Pack.towers[0];
            packOpen = true;
            liveStats = true;
            metric = 0;
            ResetField();
            if (!practice && booked==null) Save();
        }

        readonly List<string> lastAttacks=new List<string>();
        readonly List<RuneEvent> lastRunes=new List<RuneEvent>();
        int clearedWave, clearTicks;
        string lootNotice;
        float bannerTime;

        void ClearHistory()
        {
            lastAttacks.Clear();
            lastRunes.Clear();
            clearedWave=0;
            bannerTime=0;
        }

        void PlanAfterClear()
        {
            // Capture the settled wave before Prepare resets counters and restores towers.
            clearedWave=run.Wave;
            clearTicks=run.Clock;
            lootNotice=run.Reward;
            lastAttacks.AddRange(run.Trace);
            lastRunes.AddRange(run.RuneEvents);
            run.Prepare();
            ResetField();
            bannerTime=3;
        }

        void ResetField()
        {
            clock = 0;
            breachAge = 10;
            strikes.Clear();
            ResetFocus();
        }

        void Pin(TowerItem item)
        {
            socketHost=null;
            pinned = item;
            placing = null;
        }

        void TogglePack()
        {
            placing = null;
            packOpen = !packOpen;
            tradeNote=null;
            ResetFocus();
        }

        void Aim(TowerItem item)
        {
            pointer = Slot(item)>0 ? ScreenPoint(run.Record(item.id).Position) : run.Map==MineMap.Layout ? new Vector2(450,473) : new Vector2(392,335);
            placing = item;
            packOpen = false;
        }

        void Place()
        {
            if (!run.Place(placing, CursorPoint)) return;
            if (!run.Drill && !run.Paid) Save();
            Pin(placing);
            speaker.PlayOneShot(glass);
        }

        Point CursorPoint => new Point(pointer.x,pointer.y);

        void Recall()
        {
            if (!run.Recall(pinned.id)) return;
            candidate = pinned;
            rune = null;
            pinned = null;
            filter=Filter.All;
            packPage = run.Pack.towers.IndexOf(candidate) / PageSize;
            packOpen = true;
        }

        void Launch()
        {
            if (placing != null || run.Count == 0) return;
            packOpen = false;
            run.Start();
            if (run.Phase==Phase.Fight) ClearHistory();
            ResetFocus();
        }

        void Next()
        {
            if (run.Paid && !saved && !SaveSurvey()) return;
            if (run.Paid && run.Closed) OpenSurveys();
            else if (run.Finished) Show(run.Drill ? Page.Campaign : PendingStory(run.Mastery,Page.Campaign));
            else { run.Prepare(); ResetField(); }
        }

        void Primary()
        {
            if (inspecting || swapping || treeItem!=null) return;
            if (meterOpen || reviewing) { Back(); return; }
            if (transfer != null) return;
            switch (page)
            {
                case Page.Title: Show(Page.List); break;
                case Page.List: if (pendingDelete==null) PlayCharacter(); break;
                case Page.League: Show(Page.Arrival); break;
                case Page.Arrival:
                    AdvanceArrival(sceneTime<DoorTime ? DoorTime : ArrivalEnd);
                    break;
                case Page.Creation: CreateCharacter(); break;
                case Page.Ending: FinishStory(); break;
                case Page.Homecoming:
                    if (line==3) CloseRescue(); else line++;
                    break;
                case Page.Story:
                    if (sceneTime<WalkEnd) sceneTime=WalkEnd;
                    else if (line<2) line++; else Begin();
                    break;
                case Page.Field:
                    if (run.Phase == Phase.Report) Next();
                    else if (paused || run.Phase == Phase.Fight) paused = !paused;
                    else Launch();
                    break;
            }
        }

        void Back()
        {
            if (held.HasValue) { CancelCurrency(); return; }
            if (page==Page.Town) { Show(Page.Campaign); return; }
            if (segmentMenu) segmentMenu=false;
            else if (meterOpen) meterOpen=false;
            else if (inspecting) CloseDetails();
            else if (swapping) swapping=false;
            else if (treeItem!=null) treeItem=null;
            else if (reviewing) reviewing=false;
            else if (transfer != null) transfer = null;
            else if (talents && (inspected!=NoNode || refunds.Count>0)) ClearSelection();
            else if (talents) talents = false;
            else if (paused) paused = false;
            else if (pendingDelete!=null) pendingDelete=null;
            else if (page==Page.List) Show(Page.Title);
            else if (page==Page.Creation || page==Page.Arrival || page==Page.League) Show(Page.List);
            else if (page==Page.Surveys) Show(Page.Campaign);
            else if (page==Page.Campaign) hub=hub==Hub.Square ? Hub.Options : Hub.Square;
            else if (page==Page.Story || page==Page.Homecoming || page==Page.Ledger || page==Page.Ending) Show(Page.List);
            else if (page == Page.Field)
            {
                if (placing != null) placing = null;
                else if (packOpen) packOpen = false;
                else if (run.Phase == Phase.Report) LeaveField();
                else paused = !paused;
            }
            ResetFocus();
        }

        void Update()
        {
            if (replaying) return;
            BindKeyboard(Keyboard.current);
            HandleInput();
            Step(Time.deltaTime);
        }

        void Step(float delta)
        {
            if (paused || meterOpen) return;
            time += delta;
            if (page==Page.Arrival) AdvanceArrival(sceneTime+delta);
            else if (page==Page.Story) sceneTime+=delta;
            if (page != Page.Field) return;
            breachAge += delta;
            bannerTime=Mathf.Max(0,bannerTime-delta);
            for (int i = strikes.Count - 1; i >= 0; i--)
            {
                var hit = strikes[i];
                hit.Age += delta * speed;
                if (hit.Age > .75f) strikes.RemoveAt(i);
                else strikes[i] = hit;
            }
            if (run.Phase != Phase.Fight) return;
            clock += delta * speed * 10;
            while (clock >= 1 && run.Phase == Phase.Fight)
            {
                clock--;
                run.Tick();
                if (run.Phase == Phase.Report)
                {
                    packOpen = false;
                    transfer=null;
                    held=null;
                    inspecting=showStats=false;
                    socketHost=null;
                    if (run.Cargo > 0 && !run.Drill) Save();
                    if (run.Cargo>0 && !run.Closed && (!run.Paid || saved)) PlanAfterClear();
                    else ResetFocus();
                    speaker.PlayOneShot(run.Cargo > 0 ? glass : thump);
                }
            }
        }

        void HandleInput()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 p = mouse.position.ReadValue();
                p.y = Screen.height - p.y;
                bool moved=mouse.delta.ReadValue().sqrMagnitude>0;
                if (moved) focus=-1;
                if (placing==null || moved || mouse.leftButton.wasPressedThisFrame)
                    pointer=(p-Offset)/Scale;
                float wheel=mouse.scroll.ReadValue().y;
                if (talents) MapInput(mouse,wheel);
                if (packOpen && !meterOpen && !inspecting && !swapping && treeItem==null && !paused && transfer==null && wheel!=0) ScrollPack(wheel>0 ? -1 : 1);
                if (grab!=Grab.None)
                {
                    if (mouse.rightButton.wasPressedThisFrame || kb!=null && kb.escapeKey.wasPressedThisFrame)
                    { grab=Grab.None; dragging=false; }
                    else MoveGrab(pointer,!mouse.leftButton.isPressed);
                    return;
                }
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    if (page==Page.Town && !held.HasValue && BeginGrab(pointer)) return;
                    ClickAt(pointer);
                    return;
                }
                if (mouse.rightButton.wasPressedThisFrame) { if (!RightAt(pointer) && page!=Page.Town) Back(); return; }
            }
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame) { Back(); return; }
            if (held.HasValue) return;
            if (talents && focus<0 && kb.enterKey.wasPressedThisFrame) return;
            if (page==Page.Creation && kb.backspaceKey.wasPressedThisFrame && draftName.Length>0)
                draftName=draftName.Substring(0,draftName.Length-1);
            if (page==Page.Creation && kb.spaceKey.wasPressedThisFrame) return;
            if (TownKeys(kb)) return;
            if (placing!=null && !paused)
            {
                var delta=new Vector2((kb.rightArrowKey.isPressed ? 1 : 0)-(kb.leftArrowKey.isPressed ? 1 : 0),
                                      (kb.downArrowKey.isPressed ? 1 : 0)-(kb.upArrowKey.isPressed ? 1 : 0));
                if (delta!=Vector2.zero)
                {
                    pointer+=delta.normalized*Time.unscaledDeltaTime*(kb.shiftKey.isPressed ? 60 : 340);
                    pointer.x=Mathf.Clamp(pointer.x,0,1279);
                    pointer.y=Mathf.Clamp(pointer.y,65,702);
                    focus=-1;
                }
                if (focus<0 && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                {
                    InvokeAction(Place);
                    return;
                }
            }
            if (kb.tabKey.wasPressedThisFrame && actions.Count > 0)
            {
                focus = (focus + (kb.shiftKey.isPressed ? actions.Count - 1 : 1)) % actions.Count;
                return;
            }
            if (kb.enterKey.wasPressedThisFrame && focus >= 0 && focus < actions.Count)
            {
                InvokeAction(actions[focus].Do);
                return;
            }
            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) { Primary(); return; }
            if (page == Page.Creation)
            {
                int index=Array.IndexOf(Guild.Order,builder);
                int direction=kb.leftArrowKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame ? -1 :
                    kb.rightArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame ? 1 : 0;
                if (direction!=0)
                {
                    SelectClass((index+direction+6)%6);
                    focus=-1;
                    pointer=Seal(Array.IndexOf(Guild.Order,builder));
                }
            }
            if (page != Page.Field || meterOpen || reviewing || paused || inspecting || swapping || treeItem!=null || transfer != null || run.Phase == Phase.Report) return;
            if (kb.iKey.wasPressedThisFrame) { TogglePack(); return; }
            for (int i=0;i<Mastery.Slots;i++)
                if (kb[Key.Digit1+i].wasPressedThisFrame) { UseSlot(i+1); return; }
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
