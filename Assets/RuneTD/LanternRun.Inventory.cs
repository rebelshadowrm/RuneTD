using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        const int PageSize=5;
        TowerItem socketHost;
        TowerItem SocketHost => socketHost ?? pinned;
        string Owner(string id)
        {
            var item=run.Pack.FindTower(id);
            return item==null ? "Inventory" : Label(item);
        }

        string Label(TowerItem item) => $"{item.Name}  #{run.Pack.towers.FindIndex(t=>t.id==item.id)+1}";
        int Slot(TowerItem t) => run.Line.SlotOf(t.id)+1;
        string SocketName(TowerItem t, Socket slot) => run.Pack.Equipped(t.id,slot)?.family.ToString() ?? "Open";
        static string FocusEffect(Weapon w)
        {
            if (w.Rule!=null && w.Effect==w.Rule.Support) return w.Rule.Describe(TowerBase.Chime);
            if (w.Effect==Operation.Expose) return $"Shock +{w.Rule.Amount}%   ·   {w.Rule.Duration/10f:0.#} s";
            if (w.Effect==Operation.Burn) return $"Ignite {w.TickDamage(w.Hit)} × {w.BurnCount}   ·   spreads";
            if (w.Bounces+w.Chains+w.Burn+w.Splash==0) return "Single target";
            if (w.Splash>0 && w.Bounces+w.Chains+w.Burn==0) return $"Splash {Math.Max(1,w.Hit/2)} in {w.Splash/50f:0.00} m";
            return ((w.Bounces>0 ? $"Bounce ×{w.Bounces+1} " : "")+(w.Chains>0 ? $"Chain ×{w.Chains} " : "")+
                    (w.Splash>0 ? "Splash " : "")+(w.Burn>0 ? $"Burn {10f*w.Burn/w.Period:0.#}/s" : "")).Trim();
        }

        string RuneText(RuneItem r) => r.Rule.Describe((pinned ?? run.Pack.FindTower(r.towerId))?.family ?? TowerBase.Arrow);

        static string ShotLine(Weapon w) => $"{w.Hit} hit    ·    {w.Interval/10f:0.0} s    ·    {w.Radius/50f:0.00} m";

        int Contribution(Defender d) => metric==0 ? d.Damage+d.WaveDamage :
            metric==1 ? d.Taken+d.WaveTaken : metric==3 ? d.Aid+d.WaveAid : run.XP(d.Item.id);

        void Inspector()
        {
            Button(R(1294,80,136,44),"Item",()=>liveStats=false,!liveStats,18);
            Button(R(1433,80,150,44),"In play",()=>liveStats=true,liveStats,18);
            var t=pinned;
            if (t==null)
            {
                Cell(sheet,0,R(1377,139,126,126));
                Text(R(1297,267,286,40),"No tower selected",21,Gold,true);
                Text(R(1298,312,284,91),"Place a tower, then select it\non the field or press 1–5\nto pin its details here.",18,Muted);
            }
            else
            {
                var w=run.Stats(t,!liveStats);
                Text(R(1300,134,282,40),Label(t),24,Cream,true,-1);
                Text(R(1489,134,91,40),$"Slot {Slot(t)}",16,Ice,false,1,true);
                var d=run.Record(t.id);
                int level=run.Level(t);
                Text(R(1300,177,280,30),liveStats ? $"{d.Surface}   ·   Lv {level}   ·   {run.ProgressXP(t)}/{MineDefense.Cost(level)} XP" :
                    $"{t.Rarity}   ·   Item level {t.itemLevel}",18,Ice,false,-1);
                Text(R(1300,211,280,29),ShotLine(w),19,Cream,false,-1,true);
                Text(R(1300,243,280,28),t.Base.counterOnly ? $"Thorns   ·   {w.Interval/10f:0.#} s cooldown" : liveStats && w.Rule!=null ? FocusEffect(w) : t.Base.Pulse!=null ? $"Threat pulse   ·   {t.Base.Pulse.radius/50f:0.#} m" : d.Support ? "Heal + ward   ·   4.8 m" : FocusEffect(w),liveStats && d.Support ? 15 : 18,Gold,false,-1);
                if (liveStats)
                {
                    Text(R(1300,274,280,29),$"{d.HP}/{d.MaxHP} HP   +{d.Ward} ward   ·   {run.Pressure(d)} threat",17,d.HP==0 ? Red : Mint,false,-1);
                    Text(R(1300,304,280,27),t.Base.counterOnly ? $"{w.Hit} thorns   ·   {d.Kills+d.WaveKills} slain" : $"Lv +{level-1} hit  ·  {w.Hit*10f/w.Interval:0.#} DPS  ·  {d.Kills+d.WaveKills} slain",16,Muted,false,-1);
                    Text(R(1300,333,280,28),d.HP==0 ? d.LastHit : $"{SocketName(t,Socket.Type)}" +
                        (builder==Builder.Oren ? "   +0.5 m" : "   •   "+builder) +
                        (w.Fourth>0 ? $"   4th +{w.Fourth}" : ""),17,Gold,false,-1);
                }
                else
                {
                    Text(R(1300,274,280,29),$"Type    {SocketName(t,Socket.Type)}",17,Gold,false,-1);
                    Text(R(1300,304,280,27),$"Aug    {SocketName(t,Socket.Augment)}     Mod    {SocketName(t,Socket.Modification)}",17,Muted,false,-1);
                    Text(R(1300,333,280,28),"Item stats before sockets",16,Muted,false,-1);
                }
                bool edit=run.Phase==Phase.Plan && placing==null;
                if (run.Phase==Phase.Fight)
                {
                    if (d.Tank)
                        Button(R(1295,370,288,46),d.TauntCooldown>0 ? $"Taunt   {d.TauntCooldown/10f:0.0} s" : "Taunt nearby",
                            d.HP>0 && d.TauntCooldown==0 && run.Enemies.Any(e=>e.Position.Distance(d.Position)<=220)
                                ? ()=>run.Taunt(d) : null,true,17);
                    else Text(R(1300,370,278,46),d.LastHit ?? "No incoming hits",17,Muted,false,-1);
                }
                else
                {
                    Button(R(1295,370,86,46),"Move",edit ? ()=>Aim(t) : null,false,18);
                    Button(R(1383,370,100,46),TreeLabel(t),edit ? ()=>OpenTree(t) : null,run.Unspent(t)>0,17);
                    Button(R(1485,370,98,46),"Recall",edit ? Recall : null,false,18);
                }
            }
            Flourish(1440,434,274);
            Button(R(1294,447,145,37),"Details",OpenMeter,false,17);
            if (clearedWave>0 && (lastAttacks.Count>0 || lastRunes.Count>0))
                Button(R(1447,447,136,37),$"Wave {clearedWave} log",()=>{
                    reviewing=true;
                    reviewRunes=lastAttacks.Count==0;
                    tracePage=0;
                },false,16);
            Button(R(1294,489,78,40),"Dmg",()=>metric=0,metric==0,14);
            Button(R(1373,489,80,40),"Taken",()=>metric=1,metric==1,14);
            Button(R(1454,489,64,40),"Aid",()=>metric=3,metric==3,14);
            Button(R(1519,489,64,40),"XP",()=>metric=2,metric==2,15);
            int y=534;
            var sorted=run.Records.Where(d=>Slot(d.Item)>0).OrderByDescending(Contribution).ToArray();
            int total=sorted.Sum(Contribution);
            foreach (var d in sorted)
            {
                var row=R(1298,y,282,26);
                bool over=Hot(row,()=>Pin(d.Item));
                int value=Contribution(d);
                Fill(row,Ink);
                Fill(R(1298,y,282f*value/Math.Max(1,total),26),RGB(0x28516a));
                Text(R(1306,y,192,26),$"{Slot(d.Item)}   {Label(d.Item)}",17,d.Item==pinned ? Ice : over ? Gold : Cream,false,-1,true);
                Text(R(1499,y,75,26),$"{value}",17,Gold,false,1);
                y+=29;
            }
            Text(R(1296,675,288,24),run.Phase==Phase.Fight ? "Live totals • banked on clear" : "Deployed towers this run",15,Muted);
        }

        enum Filter { All, Towers, Type, Aug, Mod, Rare }
        Filter filter;
        bool inspecting;
        readonly List<Gear> visible=new List<Gear>();

        void RefreshList()
        {
            visible.Clear();
            foreach (var t in run.Pack.towers)
                if (filter==Filter.All || filter==Filter.Towers || filter==Filter.Rare && t.Rarity==Quality.Rare)
                    visible.Add(t);
            foreach (var j in run.Pack.runes)
                if (filter==Filter.All || (int)filter==2+(int)j.Slot || filter==Filter.Rare && j.Rarity==Quality.Rare)
                    visible.Add(j);
        }

        void ChooseGear(Gear item)
        {
            candidate=item as TowerItem;
            rune=item as RuneItem;
        }

        void ApplyFilter(Filter choice)
        {
            filter=choice;
            RefreshList();
            packPage=0;
            ChooseGear(visible.FirstOrDefault());
        }

        void ScrollPack(int direction)
        {
            RefreshList();
            int last=Math.Max(0,(visible.Count-1)/PageSize);
            packPage=Mathf.Clamp(packPage+direction,0,last);
            ResetFocus();
        }

        bool bagVisible;
        int groundIndex;
        void FieldBag()
        {
            int count=run.Drops.Ground.Count;
            if (run.Mastery.Workshop && !run.Drill)
                Button(R(451,223,482,42),$"Bag    ·    {Space(run.Pack)}    ·    {count} on ground",()=>bagVisible=!bagVisible,bagVisible,17);
            if (!bagVisible) return;
            var area=R(451,271,482,count>0 ? 399 : 259);
            Hot(area,()=>{});
            Frame(area,Copper,Panel);
            int first=0;
            GridItems(Loose(run.Pack),run.Pack,Inventory.Columns,Inventory.Rows,476,291,BagUnit,ref first);
            if (count==0) return;
            groundIndex=Mathf.Clamp(groundIndex,0,count-1);
            var item=run.Drops.Ground[groundIndex];
            Text(R(461,520,460,39),"Ground loot expires when you leave this map.",17,Gold);
            Pager(467,562,groundIndex,count,i=>groundIndex=i);
            var take=R(657,560,260,44);
            Hover(take,item,run.Pack);
            Button(take,"Take "+ItemName(item),run.Pack.RoomFor(item) ? ()=>{
                if (run.Drops.Take(run.Pack,item,SaveTrade)) ChooseGear(item);
            } : null,false,16);
            Text(R(461,610,460,44),run.Pack.RoomFor(item) ? "Hold Alt over the item to inspect rolls." :
                "Make space by equipping towers or socketing runes.",16,Muted);
        }

        void PackPanel()
        {
            var pack=run.Pack;
            RefreshList();
            int count=visible.Count;
            if (count>0 && candidate==null && rune==null) ChooseGear(visible[0]);
            int pages=Math.Max(1,(count+PageSize-1)/PageSize);
            packPage=Mathf.Clamp(packPage,0,pages-1);
            var panel=R(14,81,425,606);
            Hot(panel,()=>{});
            Frame(panel,Copper,Ink);
            Text(R(34,96,232,47),"Inventory",28,Cream,true,-1);
            if (pages>1)
            {
                Button(R(216,99,42,40),"‹",packPage>0 ? ()=>packPage-- : null);
                Text(R(258,99,66,40),$"{packPage+1}/{pages}",17,Gold);
                Button(R(325,99,42,40),"›",packPage+1<pages ? ()=>packPage++ : null);
            }
            Button(R(376,98,45,42),"×",TogglePack);
            for(int k=0;k<6;k++)
            {
                var choice=(Filter)k;
                Button(R(31+65*k,145,65,39),choice.ToString(),()=>ApplyFilter(choice),filter==choice,14);
            }
            if (count==0)
            {
                Text(R(30,280,390,95),"No matching items",22,Muted);
                Button(R(90,414,270,61),"Show all",()=>ApplyFilter(Filter.All));
                return;
            }
            for(int j=0;j<PageSize;j++)
            {
                int i=j+packPage*PageSize;
                int y=186+j*47;
                var r=R(33,y,386,46);
                if (i>=count) { Fill(r,Fade(Panel,.5f)); continue; }
                var entry=visible[i];
                Hover(r,entry,pack);
                var t=entry as TowerItem;
                var jewel=entry as RuneItem;
                bool tower=t!=null;
                bool active=tower ? rune==null && candidate==t : rune==jewel;
                bool over=Hot(r,()=>ChooseGear(entry));
                Frame(r,active ? Gold : over ? Cream : Panel,active ? RGB(0x353441) : Panel);
                CraftTarget(r,entry);
                if (tower) Art(t,r.center+Vector2.left*160,44);
                else Cell(gear,3,R(44,y+2,42,42));
                Text(R(93,y,185,46),tower ? Label(t) : jewel.family.ToString(),18,GradeColor(entry),false,-1,true);
                Text(R(251,y,154,46),tower ? (Slot(t)==0 ? t.kitSlot>0 ? "Reserve "+t.kitSlot : "In bag" : $"Field  {Slot(t)}") :
                     Owner(jewel.towerId),17,tower && Slot(t)>0 ? Ice : Muted,false,1);
            }
            Flourish(226,431,360);
            Button(R(329,598,89,65),"Details",placing==null ? ()=>inspecting=true : null,false,17);
            bool edit=run.Phase==Phase.Plan && placing==null;
            if (rune==null)
            {
                bool raw=pinned!=null && !liveStats;
                var w=run.Stats(candidate,raw);
                Text(R(38,445,375,33),$"{Label(candidate)}   ·   {candidate.Rarity}   ·   iLvl {candidate.itemLevel}",18,GradeColor(candidate),true,-1);
                Text(R(38,481,375,29),ShotLine(w)+(raw ? "    (base)" : "    (projected)"),18,Ice,false,-1);
                Text(R(38,512,375,29),$"{FocusEffect(w)}   ·   Type   {SocketName(candidate,Socket.Type)}",17,Muted,false,-1);
                string comparison=candidate.Base.counterOnly ? "Thorns only. Attack speed shortens cooldown." :
                    candidate.Base.block>0 ? "Armored. Chance to block after evasion." :
                    candidate.Base.stagger>0 ? "Evades and delays incoming damage." :
                    candidate.family==TowerBase.Vanguard ? "Pulses threat. Taunt nearby attackers." :
                    candidate.family==TowerBase.Chime ? "Heals and shields a nearby ally." : "Place on the floor or a raised stone ledge.";
                if (pinned!=null)
                {
                    var basis=run.Stats(pinned,raw);
                    comparison=pinned==candidate ? "Pinned on the field" :
                        $"vs {Label(pinned)}    {w.Hit-basis.Hit:+0;-0;0} hit    {(w.Interval-basis.Interval)/10f:+0.0;-0.0;0} s    {(w.Radius-basis.Radius)/50f:+0.00;-0.00;0} m";
                }
                if (!run.Mastery.CanUse(builder,candidate)) comparison="Requires "+candidate.Requirements;
                Text(R(38,540,375,29),comparison,16,Gold,false,-1);
                bool active=Slot(candidate)>0;
                bool full=!active && run.Count>=Expedition.Capacity;
                bool locked=!run.Mastery.CanUse(builder,candidate);
                if (candidate.kitSlot<=0)
                {
                    Button(R(34,569,382,27),edit ? "Socket here    ·    Right-click a reserve to equip" : "Socket a rune into this tower",()=>{
                        socketHost=candidate;
                        ApplyFilter(Filter.Type);
                    },false,14);
                }
                Button(R(231,598,96,65),TreeLabel(candidate),edit ? ()=>OpenTree(candidate) : null,false,16);
                Button(R(34,598,195,65),!edit ? "Locked" : locked ? "Requirements unmet" : full ? (pinned==null ? "Select a field tower" : "Swap with slot "+Slot(pinned)) :
                    active ? "Reposition" : "Place "+candidate.Name,
                    !edit || locked ? null : !full ? ()=>Aim(candidate) : pinned!=null ? ()=>swapping=true : null,true,16);
            }
            else
            {
                Text(R(38,445,375,33),$"{rune.family}   ·   {rune.Rarity}   ·   {rune.Slot}",18,GradeColor(rune),true,-1);
                Text(R(38,481,375,29),RuneText(rune),18,Ice,false,-1);
                var host=SocketHost;
                bool remove=host!=null && host.id==rune.towerId;
                int fire=rune.Bonus(Stat.FireWard);
                string defense=fire>0 ? $"    ·    +{fire}% fire resistance" : "";
                Text(R(38,512,375,29),Owner(rune.towerId)+defense,17,fire>0 ? Mint : Muted,false,-1);
                Text(R(38,547,375,36),host==null ? "Choose a tower or select Socket here." :
                    $"On {Label(host)}    •    {SocketName(host,rune.Slot)}",17,Gold,false,-1);
                bool can=host!=null && run.Editable(host) && run.Editable(pack.FindTower(rune.towerId));
                Button(R(34,598,292,65),!can ? host==null ? "Choose tower" : "Equipped gear locked" : remove ? "Unsocket" : "Preview socket",
                    can ? ()=>transfer=pack.Preview(rune.id,remove ? "" : host.id) : null,true);
            }
        }

        bool swapping;
        void SwapDialog()
        {
            Frame(R(282,182,1036,523),Copper,Ink);
            Text(R(295,212,1010,57),$"Replace tower in slot {Slot(pinned)}?",34,Cream,true);
            for (int i=0;i<2;i++)
            {
                var t=i==0 ? pinned : candidate;
                int x=320+i*491;
                Frame(R(x,291,468,217),i==0 ? Edge : Ice,Panel);
                Art(t,new Vector2(x+70,354),102);
                Text(R(x+133,313,315,42),Label(t)+"    ·    Lv "+run.Level(t),24,Cream,true,-1);
                Text(R(x+133,356,315,35),i==0 ? "Return to reserve" : "Deploy here",19,i==0 ? Muted : Ice,false,-1);
                Text(R(x+10,404,448,40),ShotLine(run.Stats(t)),21,Gold);
                Text(R(x+10,447,448,40),$"{SocketName(t,Socket.Type)}   /   {SocketName(t,Socket.Augment)}   /   {SocketName(t,Socket.Modification)}",18,Muted);
            }
            Text(R(313,526,974,51),"Each tower keeps its XP, talents and sockets. The position stays the same.",21,Cream);
            Button(R(498,596,297,70),"Cancel",Back);
            Button(R(804,596,297,70),"Swap",()=>{
                if (run.Swap(pinned,candidate))
                {
                    if (!run.Drill && !run.Paid) Save();
                    var old=pinned;
                    Pin(candidate);
                    candidate=old;
                    filter=Filter.All;
                    packPage=run.Pack.towers.IndexOf(candidate)/PageSize;
                }
                swapping=false;
            },true);
        }

        void TransferDialog()
        {
            Frame(R(445,250,710,397),Copper,Ink);
            Text(R(460,279,680,55),transfer.Rune.family+"   ·   "+transfer.Rune.Slot,31,Cream,true);
            Text(R(460,348,680,52),$"{Owner(transfer.From)}   →   {Owner(transfer.To)}",24,Ice);
            var target=run.Pack.FindTower(transfer.To);
            int fire=transfer.Rune.Bonus(Stat.FireWard);
            string defense=fire>0 ? $"Removes +{fire}% fire resistance from {Owner(transfer.From)}" : "";
            if (target!=null)
            {
                bool type=transfer.Rune.Slot==Socket.Type;
                var after=run.Project(target,run.Chosen(target),transfer.Rune);
                var before=run.Stats(target);
                if (fire>0 || before.FireRes!=after.FireRes)
                    defense=$"Fire resistance    {Defenses.Effective(before.FireRes)}%   →   {Defenses.Effective(after.FireRes)}%";
                Text(R(460,400,680,37),transfer.Rune.Slot==Socket.Modification ?
                    ShotLine(before)+"    →    "+ShotLine(after) :
                    transfer.Rune.Rule.Attack==Operation.FasterShots ?
                    $"Shot interval   {before.Interval/10f:0.0} s   →   {after.Interval/10f:0.0} s" :
                    !type && builder==Builder.Hag ? "Fateweave ticks twice as fast." :
                    !type && after.Burn==0 && after.Effect!=Operation.Burn && after.Effect!=Operation.FlameAura ? "Inactive until this tower gains a periodic effect." :
                    type ? (target.family==TowerBase.Chime ? "Chime    ·    " : target.family==TowerBase.Vanguard ? "Guard hit    ·    " : "")+
                        FocusEffect(after)+"    /    "+ShotLine(after) :
                    $"Tick rate   {10f/before.Period:0.##}×   →   {10f/after.Period:0.##}×",17,Gold);
            }
            if (defense.Length>0) Text(R(460,438,680,36),defense,20,Mint,true);
            Text(R(460,defense.Length>0 ? 475 : 450,680,49),transfer.Displaced!=null ? $"{transfer.Displaced.family} will return to inventory."
                : run.Drill ? "Practice gear stays here." : "This change stays with your gear between runs.",21,Muted);
            Button(R(510,534,280,65),"Cancel",Back);
            Button(R(800,534,290,65),"Confirm",()=>{
                if (!run.SocketChange(transfer,()=>run.Drill || SaveTrade())) tradeNote="Socket change canceled. Check free bag space.";
                socketHost=null;
                transfer=null;
            },true);
        }
    }
}
