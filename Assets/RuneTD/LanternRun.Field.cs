using System;
using System.Collections.Generic;
using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        static readonly Vector2[] Road = {
            new(61,420),new(161,402),new(247,331),new(356,290),new(460,309),
            new(545,363),new(628,434),new(731,474),new(826,473),new(904,447),
            new(988,396),new(1081,367),new(1191,363)
        };
        static readonly Vector2[] Sites = { new(233,207),new(590,552),new(1090,228),new(414,453),new(790,306) };
        static readonly string[] Metrics = {"Damage","Blocks","Aid","XP"};
        static readonly string[] MetricsHelp = {"Effective damage this run","Hits absorbed by armor","Assisted damage + repairs","Tower XP this run"};
        static readonly string[] Roles = {"Watchtower","Vanguard","Chime"};
        static readonly string[] Details = {"3x XP for damage","3x XP for blocks","3x XP for aid"};
        static readonly string[] Abilities = {"Steady ranged damage","Stops a beetle for 1s","Marks foes, repairs armor"};
        static Color Tint(Role role) => role == Role.Vanguard ? Red : role == Role.Chime ? Mint : Gold;
        readonly List<Tower> ranking = new List<Tower>(5);

        void Field()
        {
            GUI.DrawTexture(R(0,64,1280,640),mine);
            Fill(R(0,750,1600,150),Ink);
            bool planning = run.Phase == Phase.Plan;
            int preview = selectedSite;
            for (int i = 0; i < 5; i++)
            {
                int site = i;
                if (Card(i,planning)) preview = i;
                if (run.Index == 0 && i > 2) continue;
                if (!planning && run.At(i) == null) continue;
                if (Hot(R(Sites[i].x-69,Sites[i].y-90,138,180),()=>SelectSite(site))) preview = i;
            }
            if (preview >= 0 || planning)
            {
                int site = preview >= 0 ? preview : run.Ready ? run.Lit.Site : 0;
                for (int i = 0; i < 12; i++)
                {
                    bool covered = run.Covers(site,i,run.At(site)?.Rune ?? Rune.None);
                    Gem(Road[i],covered ? 17 : 10,covered ? Ice : Edge);
                }
            }
            for (int i = 0; i < 5; i++)
            {
                if (run.Index == 0 && i > 2) continue;
                Tower t = run.At(i);
                if (t == null && !planning) continue;
                DrawSite(i,t,preview == i);
            }
            DrawCart();
            if (!planning) Battle();
            DrawHeader();
            Sidebar(planning);
            CommandStrip(planning,preview);
        }

        void DrawSite(int i, Tower t, bool hot)
        {
            Vector2 p = Sites[i];
            bool lit = t != null && t == run.Lit;
            Color trim = hot ? Cream : lit ? Ice : Copper;
            if (t == null)
            {
                Gem(p,68,trim);
                Gem(p,59,Panel);
                Text(Square(p,70),"+",46,hot ? Cream : Gold,true);
            }
            else
            {
                TowerArt(t.Role,p,138,lit);
                if (lit)
                {
                    float a = Mathf.Clamp01(transferAge/.39f);
                    var light = Vector2.Lerp(transferFrom,p,a);
                    light.y -= 77 + Mathf.Sin(a*Mathf.PI)*Mathf.Min(90,light.y-185) + Mathf.Sin(time*3)*3;
                    Cell(gear,2,Square(light,53));
                }
                if (t.Role == Role.Vanguard)
                    Bar(R(p.x-42,p.y+51,84,9),t.Armor/(float)t.MaxArmor,Red);
            }
            var label = R(p.x-68,p.y+61,136,34);
            Frame(label,trim,Ink);
            Text(label,$"{i+1}   {Expedition.Sites[i]}",17,hot ? Cream : lit ? Ice : Gold,false,0,true);
        }

        void DrawCart()
        {
            var cart = Road[12];
            Cell(sheet,2,Square(cart + new Vector2(breachAge < .28f ? Mathf.Sin(breachAge*80)*7 : 0,-10),148));
            Frame(R(1134,409,114,42),Edge,Ink);
            for (int i = 0; i < 3; i++) Gem(new Vector2(1160+31*i,430),19,i < run.Cargo ? Ice : Edge);
            if (run.Brace) Text(R(1132,450,120,38),"BRACED",18,Gold,false,0,true);
            if (breachAge < 1.6f) Text(R(1016,483-breachAge*20,264,40),impact,24,Red,false,0,true);
        }

        void Battle()
        {
            int until = -1;
            foreach (int s in run.Wave.Side)
                if (s >= run.Second) { until = s - run.Second + 1; break; }
            if (until > 0 && until <= 5)
            {
                int x = 736 + (int)(3*Mathf.Sin(time*34));
                Beam(Road[7],new Vector2(x+34,531),5,Red);
                Gem(Road[7],23,Red);
                Frame(R(x-38,528,256,48),Red,Ink);
                Text(R(x-38,528,256,48),$"Side tunnel in {until}s!",21,Red,false,0,true);
            }
            int n = 0;
            foreach (var e in run.Enemies)
            {
                Vector2 p = Vector2.Lerp(Road[e.PreviousStep],Road[e.Step],clock);
                p.y += 3*Mathf.Sin(time*19 + n++) - 7;
                float size = e.MaxHp >= 20 ? 103 : 85;
                Cell(sheet,3,Square(p,size),true);
                Bar(R(p.x-30,p.y-size*.42f,60,10),e.Hp/(float)e.MaxHp,e.Mark != null ? Mint : Red);
            }
            foreach (var hit in strikes)
            {
                var start = Sites[hit.From.Site] + Vector2.down*22;
                var end = Road[hit.Step];
                Color color = hit.From == run.Lit ? Ice : Tint(hit.From.Role);
                if (hit.Age < .26f)
                {
                    Beam(start,end,5,Fade(color,.7f));
                    Beam(start,end,2,Cream);
                    Gem(end,17,Cream);
                }
                Text(R(end.x-38+(hit.From.Site-2)*21,end.y-73-hit.Age*46,76,43),$"{hit.Damage}",26,color,true);
            }
        }

        void DrawHeader()
        {
            Frame(R(-3,-3,1606,70),Copper,Ink);
            Text(R(25,0,314,64),"Glowstone Mine",28,Cream,true,-1);
            Text(R(327,0,171,64),$"WAVE   {run.Index+1} / 3",21,Gold,false,-1,true);
            Cell(sheet,3,R(511,4,58,56));
            Text(R(577,0,200,64),$"{run.Kills} / {run.Wave.Count} slain",20,Cream,false,-1);
            Text(R(790,0,290,64),$"Cargo   {run.Cargo} / 3",22,Ice,false,-1,true);
            for (int i = 0; i < 3; i++) Gem(new Vector2(956+i*32,32),20,i<run.Cargo ? Ice : Edge);
            Text(R(1104,0,136,64),$"0:{run.Second:00}",23,Muted,false,1);
            Button(R(1294,8,107,48),$"{speed}x",()=>speed=speed==1?2:1);
            Button(R(1410,8,176,48),"Pause   Esc",()=>paused=true,false,19);
        }

        int Amount(Tower t) => metric switch {0=>t.Damage,1=>t.Guarded,2=>t.Aid,_=>t.XP};

        void Sidebar(bool plan)
        {
            Frame(R(1278,63,325,644),Edge,Panel);
            Portrait(builder,R(1298,84,81,81));
            Text(R(1392,82,194,43),$"{builder}  ·  Lv {run.Mastery.Level}",22,Cream,true,-1);
            Text(R(1393,123,190,36),builder == Builder.Mara ? run.Brace ? "Brace ready" : "Brace spent" : "+1 tower reach",18,Gold,false,-1);
            Flourish(1440,185,270);
            Text(R(1299,201,285,43),"Combat log",26,Cream,true,-1);
            for (int i = 0; i < 4; i++)
            {
                int m = i;
                float x = new[]{1296,1391,1473,1532}[i];
                Rect r = R(x,253,new[]{93,80,57,53}[i],37);
                bool hot = Hot(r,()=>metric=m);
                Fill(r,hot ? Edge : metric == i ? RGB(0x594029) : Ink);
                Text(r,Metrics[i],16,metric == i ? Gold : Cream,false,0,true);
            }
            ranking.Clear();
            ranking.AddRange(run.Towers);
            ranking.Sort((a,b)=>Amount(b).CompareTo(Amount(a)));
            for (int i = 0; i < ranking.Count; i++)
            {
                var t = ranking[i];
                float y = 300+i*38;
                Color color = Tint(t.Role);
                Fill(R(1298,y,283,34),Ink);
                Fill(R(1298,y,283*Amount(t)/(float)Math.Max(1,Amount(ranking[0])),34),Fade(color,.31f));
                Text(R(1307,y,202,34),$"{t.Site+1}   {Roles[(int)t.Role]}",18,Cream,false,-1,true);
                Text(R(1504,y,68,34),Amount(t).ToString(),18,color,false,1,true);
            }
            Text(R(1294,490,292,37),MetricsHelp[metric],17,Muted);
            Flourish(1440,541,270);
            Tower lit = run.Lit;
            if (plan && run.Index > 0)
            {
                Text(R(1295,550,289,38),$"Socket  /  {Expedition.Sites[lit.Site]}",21,Cream,true);
                Button(R(1296,591,288,43),"Ember   +1 damage",()=>run.Socket(lit,Rune.Ember),lit.Rune == Rune.Ember,17);
                Button(R(1296,642,288,43),"Lens   +1 reach",()=>run.Socket(lit,Rune.Lens),lit.Rune == Rune.Lens,17);
            }
            else
            {
                Cell(gear,2,R(1302,558,64,64));
                Text(R(1375,555,212,43),Expedition.Sites[lit.Site],24,Ice,true,-1);
                Text(R(1376,594,205,36),"Double damage",18,Cream,false,-1);
                Text(R(1295,635,289,51),plan ? "Runes unlock after wave 1" : $"Lantern transfers   {run.Transfers}",18,Muted);
            }
        }

        bool Card(int site, bool plan)
        {
            var r = R(14+site*251,756,246,131);
            Tower t = run.At(site);
            bool enabled = t != null || (plan && (run.Index > 0 || site < 2));
            bool hot = Hot(r,enabled ? ()=>SelectSite(site) : null);
            Color color = hot ? Cream : selectedSite == site || run.Lit == t ? Ice : enabled ? Copper : Edge;
            Frame(r,color,Panel);
            int x = (int)r.x;
            if (t == null)
            {
                Text(R(x,778,246,42),$"{site+1}   {Expedition.Sites[site]}",23,enabled ? Gold : Muted,true);
                Text(R(x,827,246,32),enabled ? run.Index == 0 ? "Place watchtower" : "+  Build here" : run.Index == 0 ? "Opens in wave 2" : "Empty",18,Muted);
            }
            else
            {
                TowerArt(t.Role,new Vector2(x+46,809),80,run.Lit==t);
                Text(R(x+86,767,155,32),$"{site+1}  {Roles[(int)t.Role]}",18,Cream,false,-1,true);
                Text(R(x+87,801,154,27),$"Lv {t.Level}    {t.XP%60}/60 XP",16,Muted,false,-1);
                Text(R(x+87,830,154,26),t.Rune == Rune.None ? Expedition.Sites[site] : $"{t.Rune} rune",17,t.Rune == Rune.None ? Gold : Ice,false,-1);
                Bar(R(x+16,862,214,11),t.XP%60/60f,Tint(t.Role));
            }
            return hot;
        }

        void CommandStrip(bool plan, int preview)
        {
            Fill(R(0,703,1600,49),Ink);
            string hint = !plan ? "Click a tower or press 1–5 to move the lantern. Keep at least one crystal safe."
                : run.Index > 0 ? "Build on empty sites. Select a tower to move the lantern and socket a rune."
                : run.Ready ? "Click either tower to move the lantern. The lit tower deals double damage."
                : "Place your watchtower at the Shelf or Bend. Blue diamonds show its reach.";
            Tower inspected = preview >= 0 ? run.At(preview) : null;
            if (inspected != null && run.Ready)
            {
                string stat = inspected.Role switch {
                    Role.Watch => $"Base damage {inspected.Power}",
                    Role.Vanguard => $"Armor {inspected.Armor}/{inspected.MaxArmor}",
                    _ => $"Mark +{inspected.Power} damage"
                };
                hint = $"{Abilities[(int)inspected.Role]}    /    {stat}    /    {Details[(int)inspected.Role]}    /    {inspected.Kills} kills";
            }
            Text(R(23,705,1240,44),hint,21,Cream,false,-1);
            Text(R(1290,705,300,44),$"{run.Towers.Count} / 5  TOWERS",17,Gold,false,0,true);
            Button(R(1287,756,300,131),plan ? run.Ready ? "Start Wave" : "Place Tower" : "Pause",!plan ? Back : run.Ready ? Launch : null,true,26);
            if (selectedSite >= 0 && plan)
            {
                Frame(R(83,525,1113,167),Gold,Ink);
                for (int i = 0; i < 3; i++)
                {
                    Role role = (Role)i;
                    int x = 100+i*355;
                    var r = R(x,542,345,133);
                    Frame(r,Hot(r,()=>Build(role)) ? Cream : Copper,Panel);
                    TowerArt(role,new Vector2(x+51,607),96,false);
                    Text(R(x+102,553,233,40),Roles[i],23,Tint(role),true,-1);
                    Text(R(x+103,597,237,32),Abilities[i],17,Cream,false,-1);
                    Text(R(x+103,631,230,29),Details[i],17,Muted,false,-1);
                }
                Button(R(1158,541,32,42),"×",()=>selectedSite=-1,false,18);
            }
        }

        void Report()
        {
            bool win = run.Cargo > 0;
            Frame(R(346,104,908,692),Copper,Ink);
            Cell(gear,2,R(745,42,110,110));
            Text(R(360,160,880,68),!win ? "The cart fell" : run.Final ? "The bridge is lit" : $"Wave {run.Index+1} cleared",45,Cream,true);
            Text(R(360,237,880,51),$"{run.Cargo} / 3 crystals saved    ·    {run.Kills} beetles slain",25,Ice);
            Text(R(360,296,880,38),$"Breaches     Mine  {run.MainLeaks}     /     Side tunnel  {run.SideLeaks}     /     Blocked  {(builder == Builder.Mara && !run.Brace ? 1 : 0)}",20,Muted);
            Flourish(800,359,732);
            Portrait(builder,R(437,400,110,110));
            var m = run.Mastery;
            Text(R(579,395,587,52),$"{builder}   ·   Level {m.Level}      +{run.Reward} XP",28,Gold,true,-1);
            Bar(R(580,456,566,15),m.xp%50/50f,Ice);
            Text(R(581,478,580,37),$"{m.xp%50} / 50 XP     ·     Unspent talent points   {m.Points}",19,Muted,false,-1);
            Text(R(370,538,860,81),run.Final ? "Builder XP carries over. A new run resets your towers and runes."
                : run.Index == 0 ? "Three sites and two runes unlocked. Your towers keep their XP.\nBuild a Vanguard to hold the line or a Chime to aid allies."
                : "The last swarm has thicker shells. Check your runes before the fight.",21,Cream);
            Button(R(412,674,225,63),"Change Builder",()=>Show(Page.Builders),false,20);
            Button(R(651,674,210,63),"Run Stats",()=>recap=true,false,19);
            Button(R(876,674,308,63),run.Final ? win ? "New Run" : "Retry" : "Next Wave",Next,true,24);
        }

        void Recap()
        {
            Frame(R(260,143,1080,614),Copper,Ink);
            Text(R(260,181,1080,62),"Run Statistics",40,Cream,true);
            Flourish(800,265,938);
            Text(R(320,293,290,40),"Tower",20,Gold,false,-1,true);
            string[] headings = {"Level","Damage","Kills","Blocks","Aid","XP"};
            for (int i=0; i<headings.Length; i++)
                Text(R(625+i*111,293,100,40),headings[i],19,Gold,false,1,true);
            for (int row=0; row<run.Towers.Count; row++)
            {
                Tower t = run.Towers[row];
                int y = 341 + row*53;
                Fill(R(308,y,984,49),Panel);
                Text(R(320,y,309,49),$"{Expedition.Sites[t.Site]}  /  {Roles[(int)t.Role]}",20,Tint(t.Role),false,-1,true);
                int[] stats = {t.Level,t.Damage,t.Kills,t.Guarded,t.Aid,t.XP};
                for (int i=0; i<stats.Length; i++)
                    Text(R(625+i*111,y,100,49),stats[i].ToString(),21,Cream,false,1);
            }
            Text(R(272,611,1056,42),"Every 60 XP adds damage, armor or mark power at the start of the next wave.",20,Muted);
            Button(R(686,669,228,56),"Back",Back,true);
        }
    }
}
