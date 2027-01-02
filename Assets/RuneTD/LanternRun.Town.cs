using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        enum Shelf { Currency, Runes, Towers, General, Maps }
        Shelf tab;
        int stashPage,bagPage,groupBy,runeFilter;
        Gear centerpiece;
        static readonly string[] grouping={"Item level","Base type","Rarity"};
        static readonly string[] runeTabs={"All","Type","Augment","Mod"};

        enum View { Stash, Bag, Sheet }
        View view;

        void Visit(View open=View.Stash)
        {
            var town=MineDefense.VisitTown(builder,Progress);
            if (town==null) return;
            Show(Page.Town);
            run=town;
            view=open;
            sheetPage=0;
            tab=Shelf.Currency;
            centerpiece=null;
            stashPage=bagPage=runeFilter=groupBy=0;
        }

        void Deposit(Gear item,bool general)
        {
            bool leaving=run.Mastery.OwnerOf(item)==run.Pack;
            string error=run.Mastery.Store(builder,item,general,SaveTrade);
            tradeNote=error ?? ItemName(item)+(leaving ? " stored." : " withdrawn.");
            if (error!=null) return;
            if (centerpiece==item) centerpiece=null;
            if (leaving)
            {
                tab=general ? Shelf.General : item is TowerItem ? Shelf.Towers : Shelf.Runes;
                runeFilter=stashPage=0;
            }
        }

        void SelectItem(Gear item)
        {
            tradeNote=null;
            if (view!=View.Stash) { centerpiece=item; view=View.Bag; return; }
            if (Keyboard.current?.ctrlKey.isPressed==true) Deposit(item,false);
            else if (tab==Shelf.Currency) centerpiece=centerpiece==item ? null : item;
            else Deposit(item,tab==Shelf.General);
        }

        void Tile(Gear item,Inventory owner,Rect box,Action click)
        {
            bool hot=Hot(box,click);
            var grade=GradeColor(item);
            Color bg=item.Rarity==Quality.Rare ? RGB(0x382c22) :
                item.Rarity==Quality.Magic ? RGB(0x192b48) : RGB(0x111621);
            Frame(box,hot ? Cream : item==centerpiece ? Mint : item.Rarity==Quality.Common ? Edge : grade,
                hot ? Color.Lerp(bg,grade,.15f) : bg);
            bool small=box.width<100;
            var p=box.center+(small ? Vector2.zero : Vector2.down*8);
            float size=Mathf.Min(box.width,box.height)-(small ? 3 : 21);
            if (item is TowerItem tower) Art(tower,p,size);
            else
            {
                var r=(RuneItem)item;
                Color light=r.Rule.Element=="Fire" ? RGB(0xff914c) : r.Rule.Element=="Lightning" ? Ice :
                    r.Slot==Socket.Modification ? RGB(0xd3a5ff) : Mint;
                Gem(p,size*.67f,light);
                Cell(gear,3,Square(p,size*.88f));
                if (small) Text(box,r.Slot==Socket.Type ? "T" : r.Slot==Socket.Augment ? "A" : "M",13,Ink,false,0,true);
                else Text(R(box.x+4,box.y+3,box.width-9,22),r.Slot==Socket.Type ? "T" : r.Slot==Socket.Augment ? "A" : "M",14,light,false,-1,true);
            }
            if (!small) Text(R(box.x+2,box.yMax-27,box.width-4,23),ItemName(item),15,grade,false,0,true);
            Hover(box,item,owner);
            if (owner==run.Pack) CraftTarget(box,item);
        }

        static IEnumerable<Gear> Loose(Inventory bag) => bag.towers.Where(t=>t.kitSlot<=0).Cast<Gear>()
            .Concat(bag.runes.Where(r=>string.IsNullOrEmpty(r.towerId)));

        void Pager(int x,int y,int index,int count,Action<int> jump)
        {
            Button(R(x,y,44,37),"‹",index>0 ? ()=>jump(index-1) : null);
            Text(R(x+44,y,82,37),$"{index+1} / {Math.Max(1,count)}",17,Muted);
            Button(R(x+126,y,44,37),"›",index+1<count ? ()=>jump(index+1) : null);
        }

        // Pack whole 2x3 frames first, then fill individual cells with loose runes.
        static IEnumerable<(Gear item,int page,Rect rect)> Cells(IEnumerable<Gear> items,int cols,int rows,int x,int y,int unit)
        {
            int used=0, area=cols*rows;
            foreach (var item in items.OfType<TowerItem>())
            {
                int col=used%(cols*3)/3, row=used%area/(cols*3)*3;
                yield return (item,used/area,R(x+unit*col,y+unit*row,2*unit-1,3*unit-1));
                used+=6;
            }
            int firstRow=used/(cols*3)*3, inset=used%(cols*3)/3;
            int line=firstRow, cell=inset;
            foreach (var rune in items.OfType<RuneItem>())
            {
                yield return (rune,line/rows,R(x+cell*unit,y+line%rows*unit,unit-1,unit-1));
                if (++cell==cols) { line++; cell=line<firstRow+3 ? inset : 0; }
            }
        }

        const int BagX=969,BagY=533,BagUnit=36;
        static string Space(Inventory pack) => pack.FreeCells<0 ? $"Over capacity by {-pack.FreeCells}" :
            $"{pack.FreeCells} / {Inventory.Capacity} free";
        void GridItems(IEnumerable<Gear> items,Inventory owner,int cols,int rows,int x,int y,int unit,ref int page)
        {
            var cells=Cells(items,cols,rows,x,y,unit).ToList();
            int count=cells.Count==0 ? 1 : cells.Last().page+1;
            page=Mathf.Clamp(page,0,count-1);
            bool pack=owner==run.Pack;
            if (count>1 && this.page==Page.Town) Pager(pack ? 1375 : 342,pack ? 484 : 700,page,count,
                n=>{ if (pack) bagPage=n; else stashPage=n; });
            for(int i=0;i<cols*rows;i++)
                Frame(R(x+i%cols*unit,y+i/cols*unit,unit-1,unit-1),RGB(0x292d39),Ink);
            foreach(var entry in cells)
                if (entry.page==page) Tile(entry.item,owner,entry.rect,()=>{
                    if (this.page==Page.Field) ChooseGear(entry.item);
                    else SelectItem(entry.item);
                });
        }

        void Assign(TowerItem t,int slot)
        {
            if (t.kitSlot==slot && !Progress.pack.RoomFor(t)) { tradeNote="Make space for a 2 × 3 tower first."; return; }
            if (!Progress.Equip(builder,t,slot,SaveTrade)) { tradeNote=Progress.CanUse(builder,t) ? "Could not save." : "Requires "+t.Requirements; return; }
            tradeNote=t.Name+(t.kitSlot<0 ? " returned to inventory." : " equipped in slot "+slot+".");
            centerpiece=null;
        }

        void Carry()
        {
            PrepareCompany();
            Text(R(969,104,576,46),CharacterName,27,Cream,true);
            Text(R(969,148,576,33),$"{Guild.Classes[(int)builder]}    ·    Level {Progress.Level}    ·    {Progress.xp%50} / 50 XP",18,Gold);
            Fill(R(1097,189,320,3),Edge);
            Fill(R(1097,189,320*(Progress.xp%50)/50f,3),Mint);
            Actor(Array.IndexOf(Guild.Order,builder),new Vector2(1257,430),1,206,false);
            for(int i=0;i<Mastery.Slots;i++)
            {
                int slot=i+1;
                var box=R(976+i%2*82+i/4*404,213+i%4/2*116,76,110);
                var t=Progress.InSlot(slot);
                Action click=()=>{
                    if (view==View.Bag && centerpiece is TowerItem chosen) Assign(chosen,slot);
                    else if (t!=null) SelectItem(t);
                };
                if (t!=null)
                {
                    Tile(t,run.Pack,box,click);
                    rightActions.Add((box,()=>Assign(t,slot)));
                }
                else Frame(box,Hot(box,click) ? Gold : Edge,Ink);
                Text(R(box.x+4,box.y+2,19,22),slot.ToString(),15,Gold,false,0,true);
            }
            Text(R(969,450,576,32),"Tower Loadout    ·    1–8 on the battlefield",17,Muted);
            Text(R(969,484,397,39),"Inventory    ·    "+Space(run.Pack),19,Gold,true,-1);
            GridItems(Loose(run.Pack),run.Pack,Inventory.Columns,Inventory.Rows,BagX,BagY,BagUnit,ref bagPage);
            for(int i=0;i<SupplyCount;i++) StockCell(i,R(1414+i%2*67,533+i/2*69,64,66),false,true);
        }

        string Group(Gear item) => groupBy==0 ? "Item level "+item.itemLevel :
            groupBy==1 ? ItemName(item) : item.Rarity.ToString();

        void Shelves()
        {
            bool general=tab==Shelf.General;
            var bag=general ? run.Mastery.general : run.Mastery.sorted;
            var entries=Loose(bag);
            if (tab==Shelf.Runes)
            {
                for(int i=0;i<4;i++)
                {
                    int pick=i;
                    Button(R(57+114*i,194,112,38),runeTabs[i],()=>{runeFilter=pick; stashPage=0;},pick==runeFilter,16);
                }
                entries=entries.Where(i=>i is RuneItem r && (runeFilter==0 || 1+(int)r.Slot==runeFilter));
            }
            else
            {
                if (!general) entries=entries.Where(i=>i is TowerItem);
                Text(R(57,194,456,38),general ? "Click carried gear to file it here." : "Socketed runes travel with their tower.",17,Muted);
            }
            var ordered=entries.OrderByDescending(i=>groupBy==0 ? i.itemLevel : groupBy==2 ? (int)i.Rarity : 0).ThenBy(Group);
            GridItems(ordered,bag,12,12,57,239,38,ref stashPage);
            Button(R(57,700,260,41),"Sort by    "+grouping[groupBy]+"   ›",()=>{ groupBy=(groupBy+1)%3; stashPage=0; },false,17);
        }

        void InclusionsTab()
        {
            Text(R(56,211,456,40),"Currency    ·    5,000 per stack",19,Muted);
            for(int i=0;i<SupplyCount;i++) StockCell(i,R(284-48*SupplyCount+96*i,257,94,112),true);
            Flourish(284,404,380);
            Text(R(56,421,456,43),"Crafting slot",23,Gold,true);
            var target=R(219,481,130,139);
            if (centerpiece==null)
            {
                Frame(target,Edge,Ink);
                Gem(target.center,62,Edge);
                Gem(target.center,52,Panel);
                Text(target,"+",32,Gold);
            }
            else Tile(centerpiece,run.Pack,target,()=>centerpiece=null);
            Text(R(56,639,456,84),"Click carried gear to set it here.\nRight-click currency, then click a glowing item.",17,Cream);
        }

        void MapShelf()
        {
            var m=run.Mastery;
            Text(R(56,210,456,40),"Survey routes    ·    Choose a destination",21,Gold,true);
            for(int i=0;i<Survey.Names.Length;i++)
            {
                var id=(Contract)i;
                int y=270+i*70;
                Monster(Habitat.For(id),0,R(69,y,62,62));
                Text(R(132,y,190,62),Survey.Names[i],20,Cream,false,-1);
                for(int n=1;n<=Survey.MaxTier;n++)
                {
                    int rank=n;
                    Button(R(325+62*(n-1),y+4,58,51),"T"+n,m.ExpeditionsUnlocked && m.Cleared(id) && n<=m.OpenTier ?
                        ()=>{ OpenSurveys(); site=id; tier=rank; } : null,false,18);
                }
            }
            Text(R(56,692,456,42),m.ExpeditionsUnlocked ? "Review risks and cost before booking." : "Finish the campaign to unlock expeditions.",18,Muted);
        }

        void SwitchView(View next)
        {
            view=next;
            tradeNote=null;
            centerpiece=null;
            tab=Shelf.Currency;
            ResetFocus();
        }

        void Loadout()
        {
            var gearItem=centerpiece;
            Text(R(56,140,456,55),ItemName(gearItem),31,GradeColor(gearItem),true);
            Tile(gearItem,run.Pack,R(199,212,170,170),()=>{});
            if (gearItem is TowerItem tower)
            {
                Text(R(56,392,456,45),ShotLine(run.Stats(tower)),17,Cream);
                Text(R(56,441,456,33),"Requires "+tower.Requirements,17,Progress.CanUse(builder,tower) ? Mint : RGB(0xff8369));
                for(int i=0;i<3;i++)
                {
                    int x=58+153*i;
                    var socket=(Socket)i;
                    var runeItem=run.Pack.Equipped(tower.id,socket);
                    Text(R(x,486,145,45),socket.ToString(),18,Gold);
                    var rect=R(x,537,145,136);
                    if (runeItem!=null) Tile(runeItem,run.Pack,rect,()=>{});
                    else { Frame(rect,Edge,Ink); Text(rect,"Empty",18,Muted); }
                }
                Text(R(56,698,456,39),"Change sockets between waves.",18,Muted);
            }
            else
            {
                var r=(RuneItem)gearItem;
                Text(R(56,399,456,65),r.Slot+" rune    ·    Item level "+r.itemLevel,23,Gold);
                Text(R(56,481,456,84),"Hover for effects. Hold Alt for roll details.",19,Cream);
            }
        }

        void BuilderSheet()
        {
            var m=Progress;
            Text(R(56,126,456,42),Guild.Classes[(int)builder],25,Gold,true);
            Text(R(56,171,456,65),Guild.Perks[(int)builder],18,Cream);
            if (m.discipline!=Discipline.None) Text(R(56,237,456,55),Quests.Lesson(m.discipline),17,Mint);
            int c=m.Attribute(builder,Aptitude.Command),p=m.Attribute(builder,Aptitude.Precision),a=m.Attribute(builder,Aptitude.Attunement);
            Text(R(62,299,443,32),$"Command   {c}     ·     {c/5}% increased health",18,Gold);
            Text(R(62,335,443,32),$"Precision   {p}     ·     {p/10}% increased range",18,Mint);
            Text(R(62,371,443,32),$"Attunement   {a}     ·     +{a/10}% elemental resistance",18,Ice);
            Flourish(284,425,397);
            Text(R(56,439,456,45),$"{m.Spent} passive{(m.Spent==1 ? "" : "s")} learned    ·    {m.Points} available",20,Gold);
            var learned=Enumerable.Range(0,Atlas.Nodes.Count).Where(m.Knows).ToList();
            if (learned.Count==0) Text(R(56,485,456,60),"Choose a path in Passives to strengthen your towers.",17,Muted);
            for(int j=0;j<6 && sheetPage*6+j<learned.Count;j++)
                Text(R(58,488+33*j,450,32),m.TravelEffect(learned[sheetPage*6+j]),17,Mint,false,-1);
            if (learned.Count>6) Pager(198,697,sheetPage,(learned.Count+5)/6,n=>sheetPage=n);
        }

        int sheetPage;
        void Town()
        {
            if (!squareArt) squareArt=Resources.Load<Texture2D>("Square");
            GUI.DrawTexture(Full,squareArt);
            Fill(Full,Fade(Ink,.44f));
            if (view!=View.Bag || centerpiece!=null) Frame(R(36,102,497,659),Copper,Panel);
            Frame(R(949,102,616,659),Copper,Panel);
            Button(R(949,45,204,49),"Stash",()=>SwitchView(View.Stash),view==View.Stash,19);
            Button(R(1155,45,204,49),"Inventory",()=>SwitchView(View.Bag),view==View.Bag,19);
            Button(R(1361,45,204,49),"Character",()=>SwitchView(View.Sheet),view==View.Sheet,19);
            if (view==View.Sheet) BuilderSheet();
            else if (view==View.Bag) { if (centerpiece!=null) Loadout(); }
            else
            {
                int tabs=run.Mastery.ExpeditionsUnlocked ? 5 : 4;
                for(int i=0;i<tabs;i++)
                {
                    var choice=(Shelf)i;
                    Button(R(50+470/tabs*i,127,470/tabs-2,49),choice.ToString(),()=>{tab=choice; stashPage=0; tradeNote=null;},choice==tab,16);
                }
                if (tab==Shelf.Currency) InclusionsTab();
                else if (tab==Shelf.Maps) MapShelf();
                else Shelves();
            }
            Carry();
            int crystals=run.Mastery.crystals;
            Button(R(36,789,275,54),$"Crack glowstone   ×{crystals}",crystals==0 ? null : ()=>{
                tradeNote=run.Mastery.Crack(SaveTrade) ? "+1 Seedstone    ·    +1 Twinshard" : "Could not crack glowstone.";
            },crystals>0,18);
            Frame(R(318,789,983,54),Edge,Ink);
            Text(R(322,790,975,52),Instruction ?? (view==View.Stash ? "Ctrl-click to transfer    ·    Hold Alt for rolls" :
                centerpiece is TowerItem ? "Click a slot to equip or swap    ·    Click the same slot to stow" :
                "Select a tower to equip    ·    Right-click a slot to stow    ·    Hold Alt for rolls"),18,Ice);
            Button(R(1310,789,255,54),"Town   ›",Back,false,20);
        }
    }
}
