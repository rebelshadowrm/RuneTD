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
            string error=run.Mastery.Store(item,general,SaveTrade);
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
            var p=box.center+Vector2.down*8;
            float size=Mathf.Min(box.width,box.height)-21;
            if (item is TowerItem tower) Art(tower,p,size);
            else
            {
                var r=(RuneItem)item;
                Color light=r.Rule.Element=="Fire" ? RGB(0xff914c) : r.Rule.Element=="Lightning" ? Ice :
                    r.Slot==Socket.Modification ? RGB(0xd3a5ff) : Mint;
                Gem(p,size*.67f,light);
                Cell(gear,3,Square(p,size*.88f));
                Text(R(box.x+4,box.y+3,box.width-9,22),r.Slot==Socket.Type ? "T" : r.Slot==Socket.Augment ? "A" : "M",14,light,false,-1,true);
            }
            Text(R(box.x+2,box.yMax-27,box.width-4,23),ItemName(item),15,grade,false,0,true);
            Hover(box,item,owner);
            if (owner==run.Pack) CraftTarget(box,item);
        }

        static IEnumerable<Gear> Loose(Inventory bag) => bag.towers.Cast<Gear>()
            .Concat(bag.runes.Where(r=>string.IsNullOrEmpty(r.towerId)));

        void Pager(int x,int y,int index,int count,Action<int> jump)
        {
            Button(R(x,y,44,37),"‹",index>0 ? ()=>jump(index-1) : null);
            Text(R(x+44,y,82,37),$"{index+1} / {Math.Max(1,count)}",17,Muted);
            Button(R(x+126,y,44,37),"›",index+1<count ? ()=>jump(index+1) : null);
        }

        void Carry()
        {
            var items=Loose(run.Pack).ToList();
            int pages=(items.Count+17)/18;
            bagPage=Mathf.Clamp(bagPage,0,Math.Max(0,pages-1));
            PrepareCompany();
            Frame(R(898,60,158,214),Edge,Ink);
            Actor(Array.IndexOf(Guild.Order,builder),new Vector2(977,264),1,185,false);
            Text(R(1075,62,460,49),CharacterName,27,Cream,true,-1);
            Text(R(1075,116,460,40),$"{Guild.Classes[(int)builder]}    ·    Level {Progress.Level}    ·    {Progress.xp%50} / 50 XP",19,Gold,false,-1);
            Fill(R(1075,157,449,4),Edge);
            Fill(R(1075,157,449*(Progress.xp%50)/50f,4),Mint);
            for(int i=0;i<SupplyCount;i++) StockCell(i,R(1074+92*i,177,89,97),false);
            Text(R(904,283,380,46),$"Gear    ·    {items.Count} items",21,Gold,true,-1);
            Pager(1359,288,bagPage,pages,n=>bagPage=n);
            for(int j=0;j<18;j++)
            {
                int idx=bagPage*18+j;
                var cell=R(903+j%6*105,341+j/6*109,102,106);
                if (idx>=items.Count) { Frame(cell,RGB(0x353744),Ink); continue; }
                var item=items[idx];
                Tile(item,run.Pack,cell,()=>SelectItem(item));
            }
            Text(R(893,678,647,33),view==View.Stash ? "Ctrl-click gear for automatic storage    ·    Hold Alt for rolls" : "Select gear to inspect it    ·    Hold Alt for rolls",17,Muted);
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
                    Button(R(69+154*i,198,152,41),runeTabs[i],()=>{runeFilter=pick; stashPage=0;},pick==runeFilter,17);
                }
                entries=entries.Where(i=>i is RuneItem r && (runeFilter==0 || 1+(int)r.Slot==runeFilter));
            }
            else
            {
                if (!general) entries=entries.Where(i=>i is TowerItem);
                Text(R(65,198,631,40),general ? "Click carried gear to file it here." : "Towers keep their socketed runes.",19,Muted);
            }
            var groups=entries.GroupBy(Group).OrderByDescending(g=>groupBy==0 ? g.First().itemLevel :
                groupBy==2 ? (int)g.First().Rarity : 0).ThenBy(g=>g.Key);
            var rows=new List<(string title,List<Gear> items)>();
            foreach (var g in groups)
            {
                var list=g.ToList();
                for(int i=0;i<list.Count;i+=6) rows.Add((g.Key,list.GetRange(i,Math.Min(6,list.Count-i))));
            }
            int pages=(rows.Count+2)/3;
            stashPage=Mathf.Clamp(stashPage,0,Math.Max(0,pages-1));
            for(int j=0;j<3;j++)
            {
                int y=250+139*j,k=stashPage*3+j;
                bool exists=k<rows.Count;
                if (exists) Text(R(69,y,600,28),rows[k].title,17,Gold,false,-1,true);
                for(int col=0;col<6;col++)
                {
                    var cell=R(68+104*col,y+30,101,103);
                    if (!exists || col>=rows[k].items.Count) Frame(cell,RGB(0x353744),Ink);
                    else
                    {
                        var item=rows[k].items[col];
                        Tile(item,bag,cell,()=>Deposit(item,false));
                    }
                }
            }
            if (rows.Count==0)
            {
                Fill(R(68,390,621,96),Fade(Ink,.97f));
                Text(R(70,400,616,70),"No stored items in this view",21,Muted);
            }
            Button(R(70,686,300,45),"Group by    "+grouping[groupBy]+"   ›",()=>{ groupBy=(groupBy+1)%3; stashPage=0; },false,18);
            Pager(519,690,stashPage,pages,n=>stashPage=n);
        }

        void InclusionsTab()
        {
            Text(R(66,203,630,40),"Left-click a stack to move it between stash and inventory.",18,Muted);
            for(int i=0;i<SupplyCount;i++) StockCell(i,R(67+126*i,256,118,104),true);
            if (SupplyCount==2)
                Text(R(338,254,339,108),"Keep spare currency here.\nOnly carried stacks travel\nwith you into a chapter.",18,Muted,false,-1);
            Flourish(379,397,502);
            Text(R(65,414,626,43),"Crafting slot",23,Gold,true);
            var target=R(300,467,155,160);
            if (centerpiece==null)
            {
                Frame(target,Edge,Ink);
                Gem(target.center,62,Edge);
                Gem(target.center,52,Panel);
                Text(target,"+",32,Gold);
            }
            else Tile(centerpiece,run.Pack,target,()=>centerpiece=null);
            Text(R(57,643,642,72),"Click carried gear to set it here. It stays in your inventory.\nRight-click currency, then click a glowing item.",18,Cream);
        }

        void MapShelf()
        {
            var m=run.Mastery;
            Text(R(64,210,635,40),"Survey routes    ·    Choose a destination",21,Gold,true);
            for(int i=0;i<Survey.Names.Length;i++)
            {
                var id=(Contract)i;
                int y=270+i*70;
                Monster(Habitat.For(id),0,R(69,y,62,62));
                Text(R(149,y,265,62),Survey.Names[i],20,Cream,false,-1);
                for(int n=1;n<=Survey.MaxTier;n++)
                {
                    int rank=n;
                    Button(R(405+94*(n-1),y+4,88,51),"T"+n,m.ExpeditionsUnlocked && m.Cleared(id) && n<=m.OpenTier ?
                        ()=>{ OpenSurveys(); site=id; tier=rank; } : null,false,18);
                }
            }
            Text(R(66,692,620,42),m.ExpeditionsUnlocked ? "Review risks and cost before booking." : "Finish the campaign to unlock expeditions.",18,Muted);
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
            var gearItem=centerpiece ?? run.Pack.towers[0];
            Text(R(62,140,638,55),ItemName(gearItem),31,GradeColor(gearItem),true);
            Tile(gearItem,run.Pack,R(295,212,170,170),()=>{});
            if (gearItem is TowerItem tower)
            {
                Text(R(65,402,632,54),ShotLine(run.Stats(tower)),20,Cream);
                for(int i=0;i<3;i++)
                {
                    int x=96+199*i;
                    var socket=(Socket)i;
                    var runeItem=run.Pack.Equipped(tower.id,socket);
                    Text(R(x,486,164,45),socket.ToString(),18,Gold);
                    var rect=R(x,537,164,136);
                    if (runeItem!=null) Tile(runeItem,run.Pack,rect,()=>{});
                    else { Frame(rect,Edge,Ink); Text(rect,"Empty",18,Muted); }
                }
                Text(R(64,698,631,39),"Change sockets between waves.",18,Muted);
            }
            else
            {
                var r=(RuneItem)gearItem;
                Text(R(62,399,638,65),r.Slot+" rune    ·    Item level "+r.itemLevel,23,Gold);
                Text(R(62,481,638,84),"Hover for effects. Hold Alt for roll details.",19,Cream);
            }
        }

        void BuilderSheet()
        {
            var m=Progress;
            Text(R(63,153,631,50),Guild.Regions[Guild.Region(builder)]+"    ·    "+Guild.Classes[(int)builder],27,Gold,true);
            Text(R(66,219,628,75),Guild.Perks[(int)builder],22,Cream);
            if (m.discipline!=Discipline.None) Text(R(66,307,628,58),Quests.Lesson(m.discipline),19,Mint);
            Flourish(381,378,532);
            Text(R(66,390,628,58),$"{m.Spent} passives learned    ·    {m.Points} available",22,Gold);
            var learned=Atlas.Nodes.Where((n,id)=>m.Knows(id)).ToList();
            if (learned.Count==0) Text(R(65,485,630,60),"Choose a path in Passives to strengthen your towers.",19,Muted);
            for(int j=0;j<6 && sheetPage*6+j<learned.Count;j++)
                Text(R(85,457+36*j,605,34),learned[sheetPage*6+j].Effect,18,Mint,false,-1);
            if (learned.Count>6) Pager(294,697,sheetPage,(learned.Count+5)/6,n=>sheetPage=n);
        }

        int sheetPage;
        void Town()
        {
            Fill(Full,Fade(Ink,.54f));
            Frame(R(36,39,688,728),Copper,Panel);
            Frame(R(875,39,688,728),Copper,Panel);
            Button(R(63,60,205,52),"Stash",()=>SwitchView(View.Stash),view==View.Stash,19);
            Button(R(278,60,205,52),"Inventory",()=>SwitchView(View.Bag),view==View.Bag,19);
            Button(R(493,60,205,52),"Character",()=>SwitchView(View.Sheet),view==View.Sheet,19);
            if (view==View.Sheet) BuilderSheet();
            else if (view==View.Bag) Loadout();
            else
            {
                int tabs=run.Mastery.ExpeditionsUnlocked ? 5 : 4;
                for(int i=0;i<tabs;i++)
                {
                    var choice=(Shelf)i;
                    Button(R(61+638/tabs*i,127,638/tabs-2,54),choice.ToString(),()=>{tab=choice; stashPage=0; tradeNote=null;},choice==tab,17);
                }
                if (tab==Shelf.Currency) InclusionsTab();
                else if (tab==Shelf.Maps) MapShelf();
                else Shelves();
            }
            Carry();
            int crystals=run.Mastery.crystals;
            Frame(R(36,778,1527,91),Copper,Ink);
            if (!glowstone) glowstone=Resources.Load<Texture2D>("Glowstone");
            GUI.DrawTextureWithTexCoords(R(48,787,73,73),glowstone,R(0,0,1f/3,1));
            Button(R(130,795,278,59),$"Crack glowstone   ×{crystals}",crystals==0 ? null : ()=>{
                tradeNote=run.Mastery.Crack(SaveTrade) ? "+1 Seedstone    ·    +1 Twinshard" : "Could not crack glowstone.";
            },crystals>0,19);
            Text(R(421,788,868,70),Instruction ?? (view!=View.Stash ? "Right-click carried currency to craft." : tab==Shelf.Currency ? "Clear a new chapter to bring back raw glowstone." :
                "Click to move gear    ·    Right-click currency to craft"),19,Ice);
            Button(R(1310,795,231,59),"Town   ›",Back,false,20);
        }
    }
}
