using System;
using System.Collections;
using System.IO;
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

        void Until(int tick=500)
        {
            for (int i=0; i<500 && run.Phase==Phase.Fight && run.Clock<tick; i++) Step(.1f);
        }

        IEnumerator Sequence()
        {
            yield return null;
            Check(speaker.mute,"Game audio must start muted");
            Capture("title");
            Tap(710,844); yield return null;
            Tap(1300,660); yield return null;
            Capture("builders");
            Tap(990,838); yield return null;
            Tap(1300,779); yield return null;
            Check(run.Count==0 && run.Pack.towers.Count==1 && candidate.family==TowerBase.Arrow,"Pell's Arrow");
            Capture("inventory");
            Tap(220,632); yield return null;
            Tap(357,290); yield return null;
            Check(placing!=null && run.Count==0,"Trail blocked");
            Back(); yield return null;
            Check(placing==null && run.Count==0,"Cancel placement");
            Tap(1400,740); yield return null;
            Tap(220,632); yield return null;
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
            Check(run.Cargo>0 && run.Phase==Phase.Report,"First rescue");
            Capture("rescue");
            Tap(1000,666); yield return null;
            var arrow=pinned;
            int xp=run.XP(arrow.id);
            Tap(1500,390); yield return null;
            Check(run.Count==0 && pinned==null && candidate==arrow,"Recall");
            Tap(220,632); yield return null;
            Tap(560,245); yield return null;
            Check(run.At(0).Surface==Surface.Floor && run.XP(arrow.id)==xp && xp>0,"Floor");
            Tap(1410,801); yield return null;
            Until(); yield return null;
            Check(run.Cargo>0 && run.Pack.runes.Exists(r=>r.family==RuneBase.Fireburst),"Fireburst");
            Tap(1000,666); yield return null;
            Tap(1400,740); yield return null;
            int fireIndex=run.Pack.towers.Count;
            while (packPage<fireIndex/PageSize) { Tap(343,118); yield return null; }
            Tap(150,173+53*(fireIndex%PageSize)); yield return null;
            Tap(220,632); yield return null;
            Tap(951,563); yield return null;
            var burst=rune;
            Check(burst.towerId==arrow.id,"Socket");
            Tap(1410,801); yield return null;
            Until(); yield return null;
            Check(run.Cargo>0 && run.Pack.towers.Count>=2,"Cannon");
            Tap(1000,666); yield return null;
            Tap(1400,740); yield return null;
            ScrollPack(-packPage); yield return null;
            Tap(150,226); yield return null;
            Tap(1330,103); yield return null;
            Capture("comparison");
            Check(!liveStats && candidate!=arrow && pinned==arrow,"Independent selection");
            Tap(220,632); yield return null;
            Tap(976,510); yield return null;
            var cannon=pinned;
            Tap(1400,740); yield return null;
            Tap(150,171); yield return null;
            Tap(150,226); yield return null;
            Tap(1540,508); yield return null;
            fireIndex=run.Pack.towers.Count;
            while (packPage<fireIndex/PageSize) { Tap(343,118); yield return null; }
            Tap(150,173+53*(fireIndex%PageSize)); yield return null;
            Tap(220,632); yield return null;
            Capture("transfer");
            Tap(642,563); yield return null;
            Check(burst.towerId==arrow.id && pinned==cannon && metric==2,"Pin after sort and cancel");
            Tap(220,632); yield return null;
            Tap(951,563); yield return null;
            Check(LoadRoster().oren.pack.Equipped(cannon.id,Socket.Type)?.id==burst.id,"Transfer saved");
            Tap(125,810); yield return null;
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
                    Tap(150,173+53*(index%PageSize)); yield return null;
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
                    Tap(150,173+53*(index%PageSize)); yield return null;
                    Tap(220,632); yield return null;
                    Capture("chain");
                    Tap(951,563); yield return null;
                    Check(run.Stats(pinned).Chains==2 && run.Stats(pinned).Bounces==2,"Combined");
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
                Check(run.Cargo>0 && run.Phase==Phase.Report,"Wave "+wave);
                if(wave<MineDefense.LastWave) { Tap(1000,666); yield return null; }
            }
            Check(run.Finished && run.Mastery.xp==0 && LoadRoster().oren.pack.runes.Exists(r=>r.family==RuneBase.Cadence),"Boss reward");
            Check(speaker.mute,"Game audio must remain muted through combat");
            Capture("victory");
            Tap(1000,666); yield return null;
            string before=File.ReadAllText(profile);
            Tap(1320,845); yield return null;
            Check(run.Drill && run.Count==0,"Start drill");
            int[] rows={226,280,173,335}, xs={598,510,450,976}, ys={290,222,473,510};
            for(int i=0;i<4;i++)
            {
                if (i!=0) { Tap(1400,740); yield return null; }
                Tap(144,rows[i]); yield return null;
                Tap(202,632); yield return null;
                Tap(xs[i],ys[i]); yield return null;
                Check(run.Count==i+1,"Deploy drill "+i);
            }
            Tap(105,800); yield return null;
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
            Tap(294,628); yield return null;
            Tap(990,838); yield return null;
            Tap(1300,703); yield return null;
            Tap(1300,703); yield return null;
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
            var pack = roster.mara.pack;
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
            Check(saved && copy.mara.pack.Equipped(second.id, Socket.Type)?.id == fire.id &&
                copy.mara.pack.Equipped(first.id, Socket.Type) == null &&
                copy.oren.pack.FindTower(first.id) == null, "Reload gear by owner");
            File.WriteAllText(profile, "{}");
            roster = LoadRoster();
            Check(recoveredBackup && roster.mara.pack.Equipped(first.id, Socket.Type)?.id == fire.id, "Backup recovery");
            Save();
            Check(saved && LoadRoster().IsValid(), "Repair primary");
            const string legacy = "{\"mara\":{\"xp\":50,\"force\":1},\"oren\":{\"xp\":10}}";
            profile = Path.Combine(evidence,"migrated.json");
            File.WriteAllText(legacyProfile,legacy);
            roster = LoadRoster();
            Check(roster.IsValid() && roster.mara.force == 1 && roster.oren.xp == 10 &&
                roster.mara.pack.towers.Count == 0, "Legacy import");
            Save();
            Check(saved && File.ReadAllText(legacyProfile) == legacy, "Preserve legacy file");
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
