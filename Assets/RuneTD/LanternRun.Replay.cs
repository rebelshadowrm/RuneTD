using System;
using System.Collections;
using System.IO;
using UnityEngine;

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

        void Until(int second)
        {
            for (int i = 0; i < 80 && run.Phase == Phase.Fight && run.Second < second; i++)
                Step(i == 0 && clock >= 1 ? .01f : 1);
        }

        IEnumerator Sequence()
        {
            yield return null;
            Capture("title");
            Tap(710,844); yield return null;
            Tap(1300,660); yield return null;
            Capture("builders");
            Tap(990,838); yield return null;
            Tap(1300,779); yield return null;
            Tap(590,540); yield return null;
            Tap(233,211); yield return null;
            Capture("placement");
            Tap(1410,801); yield return null;
            Tap(1500,34); yield return null;
            Step(3);
            Check(paused && run.Second==0,"Pause");
            Tap(789,382); yield return null;
            Until(19); yield return null;
            Capture("warning");
            Until(70); yield return null;
            Check(run.Cargo == 0 && run.Phase == Phase.Report,"Oren loss");
            Tap(1000,703); yield return null;
            Check(run.Towers.Count==1 && run.Lit.XP==0 && run.Mastery.xp>0,"Retry isolation");
            Tap(233,211); yield return null;
            Tap(1410,801); yield return null;
            Until(20); yield return null;
            Tap(1090,228); yield return null;
            Until(70); yield return null;
            Check(run.Cargo==2 && run.Phase==Phase.Report,"Oren rescue");
            Capture("rescue");
            Tap(1000,703); yield return null;
            Tap(590,550); yield return null;
            Capture("craft");
            Tap(243,607); yield return null;
            Tap(414,450); yield return null;
            Tap(954,610); yield return null;
            Tap(1400,661); yield return null;
            Tap(790,308); yield return null;
            Tap(580,604); yield return null;
            Tap(1090,230); yield return null;
            Tap(1400,607); yield return null;
            Tap(233,211); yield return null;
            Check(run.Towers.Count==5 && run.At(3).Rune==Rune.Lens && run.At(2).Rune==Rune.Ember,"Sockets");
            for (int i=1; i<3; i++)
            {
                Tap(1420,803); yield return null;
                Until(run.Wave.Side[0]-1); yield return null;
                Tap(1090,230); yield return null;
                Step(.45f); yield return null;
                Capture("battle"+i);
                Until(70); yield return null;
                Check(run.Cargo>0 && run.Phase==Phase.Report,"Failed wave "+(i+1));
                if (i==1)
                {
                    Tap(1000,703); yield return null;
                    Tap(233,211); yield return null;
                }
            }
            Capture("victory");
            Tap(719,706); yield return null;
            Capture("stats");
            Tap(799,698); yield return null;
            Tap(513,709); yield return null;
            Tap(701,846); yield return null;
            Capture("training");
            Tap(1090,408); yield return null;
            var loaded = LoadRoster();
            Check(saved && loaded.oren.force==1 && loaded.oren.xp==roster.oren.xp && loaded.mara.xp==0,"Profile");
            Tap(820,655); yield return null;
            Tap(294,628); yield return null;
            Tap(990,838); yield return null;
            Tap(1300,703); yield return null;
            Tap(1300,703); yield return null;
            Check(run.Builder==Builder.Mara && run.Brace && run.Towers.Count==1,"Builder switch");
            Tap(233,211); yield return null;
            Tap(1410,801); yield return null;
            Until(70); yield return null;
            Check(run.Cargo==1 && !run.Brace,"Mara shield");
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
