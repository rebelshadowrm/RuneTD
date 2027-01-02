using System;
using System.Linq;
using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        static Vector2 ScreenPoint(Point p) => new Vector2(p.X,p.Y);
        static readonly Rect Mine = R(0,64,1280,640);
        Texture2D cliffs,terrain;
        Battlefield currentMap;

        // Cache bands of broken rock under the actual build polygons. Sample the painted
        // floor in the top face so the strata keep the same texture as the mine.
        void DrawCliffs()
        {
            if (currentMap!=run.Map)
            {
                if (cliffs) Destroy(cliffs);
                cliffs=null;
                currentMap=run.Map;
                terrain=currentMap==MineMap.Layout ? mine : Resources.Load<Texture2D>(currentMap.Art);
            }
            GUI.DrawTexture(Mine,terrain);
            if (!cliffs)
            {
                cliffs = new Texture2D(1280,640,TextureFormat.RGBA32,false);
                var pixels = new Color32[1280*640];
                bool jade=currentMap==Zones.Spillway, vault=currentMap==Zones.Vault;
                Color dark=jade ? RGB(0x11291d) : vault ? RGB(0x281227) : RGB(0x0b1024);
                Color lightStone=jade ? RGB(0xc3b174) : vault ? RGB(0xce8659) : RGB(0x6e8cbc);
                foreach (var ledge in currentMap.Ledges)
                {
                    int min=(int)ledge.Min(p=>p.Y), max=(int)ledge.Max(p=>p.Y);
                    for (int y=min; y<=max; y++)
                    {
                        float left=1280, right=0;
                        for (int i=0;i<ledge.Length;i++)
                        {
                            Point a=ledge[i], b=ledge[(i+1)%ledge.Length];
                            if ((a.Y>y)==(b.Y>y)) continue;
                            float x=a.Between(b,(y-a.Y)/(b.Y-a.Y)).X;
                            left=Mathf.Min(left,x);
                            right=Mathf.Max(right,x);
                        }
                        for (int x=(int)left;x<right;x++)
                        {
                            int index=(703-y)*1280+x;
                            int column=x+Mathf.RoundToInt(3*Mathf.Sin(x*.31f)+y*.15f);
                            // Sloped rock faces. Break the side into independent blocks,
                            // with a narrow lit lip and dark seams below the top face.
                            int relief=22+(int)(9*Mathf.PerlinNoise(.12f*x,.1f*y));
                            for(int depth=relief+6;depth>0;depth--)
                            {
                                int u=column+depth/4;
                                float grain=Mathf.PerlinNoise(.042f*u,.071f*depth+.003f*y);
                                int seam=(u+(int)(grain*16))%27;
                                float light=grain+.14f-depth*.014f;
                                if (seam<3 || depth>relief) light*=.23f;
                                else if (seam<6 || depth<4) light+=.27f;
                                var rock=Color.Lerp(dark,lightStone,light);
                                if (depth>relief) rock.a=.5f;
                                pixels[index-1280*depth]=rock;
                            }
                            pixels[index]=jade || vault ? Fade(lightStone,.26f) : new Color(.48f,.59f,.71f,.14f);
                        }
                    }
                }
                cliffs.SetPixels32(pixels);
                cliffs.Apply(false,true);
            }
            GUI.DrawTexture(Mine,cliffs);
            foreach (var ledge in currentMap.Ledges)
                for(int i=0;i<ledge.Length;i++)
                    Beam(ScreenPoint(ledge[i]),ScreenPoint(ledge[(i+1)%ledge.Length]),2,
                         placing!=null ? Ice : currentMap==MineMap.Layout ? RGB(0x8596ad) : Gold);
        }

        static void Ring(Vector2 center, float radius, Color color)
        {
            Vector2 last=center + Vector2.right*radius;
            for (int i=1;i<=64;i++)
            {
                float t=i*Mathf.PI/32;
                Vector2 next=center + new Vector2(Mathf.Cos(t),Mathf.Sin(t))*radius;
                Beam(last,next,2,color);
                last=next;
            }
        }

        void Art(TowerItem item, Vector2 center, float size)
        {
            if (item.Base.counterOnly)
            {
                for(int i=-1;i<=1;i++)
                {
                    var c=center+new Vector2(i*size*.34f,size*.12f);
                    TowerArt(Role.Vanguard,c,size*.76f,false);
                    Beam(c+Vector2.up*size*.18f,c+Vector2.up*size*.33f,4,Gold);
                }
                return;
            }
            if (item.family==TowerBase.Vanguard || item.family==TowerBase.Chime)
            {
                TowerArt(item.family==TowerBase.Vanguard ? Role.Vanguard : Role.Chime,center,size,false);
                return;
            }
            if (item.family==TowerBase.Bounce)
            {
                TowerArt(Role.Watch,center,size,true);
                Vector2 orb=center-Vector2.up*size*.2f;
                Ring(orb,size*.18f,Ice);
                Gem(orb,size*.20f,Ice);
                return;
            }
            bool cannon=item.family==TowerBase.Cannon;
            TowerArt(Role.Watch,center,size,cannon);
            if (!cannon) return;
            Vector2 b=center+new Vector2(.02f,-.05f)*size, tip=b+new Vector2(.28f,-.08f)*size;
            Beam(b,tip,.155f*size,Ink);
            Beam(b,tip,.11f*size,Copper);
            Beam(b,tip,.065f*size,Panel);
            Beam(Vector2.Lerp(b,tip,.81f),tip,.168f*size,Gold);
            Beam(Vector2.Lerp(b,tip,.93f),tip,.127f*size,Ink);
        }

        void DrawHazard(bool surge)
        {
            var tint=surge ? Ice : RGB(0xea93ff);
            if (run.HazardActive)
            {
                Fill(Mine,Fade(surge ? RGB(0x168695) : RGB(0x16042b),surge ? .15f : .32f));
                if (surge)
                    for (int i=0;i<24;i++)
                    {
                        float t=(i+run.Clock%6/6f)*.5f;
                        Beam(ScreenPoint(run.Map.Trail(t)),ScreenPoint(run.Map.Trail(t+.22f)),6,Fade(Ice,.84f));
                    }
            }
            int ticks=run.HazardActive ? run.CycleTicks-run.CalmTicks : run.CalmTicks;
            int left=run.Phase==Phase.Plan ? ticks : run.UntilChange;
            Frame(R(456,80,368,69),run.HazardActive ? tint : Copper,Ink);
            Text(R(460,85,360,40),$"{run.Map.Danger}    ·    {(run.HazardActive ? "Ends in" : "Starts in")} {left/10f:0.0} s",20,
                run.HazardActive ? tint : Cream,true);
            Bar(R(478,128,324,9),left/(float)ticks,tint);
        }

        Texture2D bestiary;
        // Split the three rows at the transparent gaps between individual sprites.
        static readonly int[] MonsterTop={0,284,568,887};
        static readonly int[,] Edges={
            {0,292,590,883,1184,1464,1774},
            {0,294,598,883,1182,1492,1774},
            {0,302,579,887,1173,1485,1774}
        };

        void Monster(Habitat pool,int row,Rect dest,bool reverse=false)
        {
            if (!bestiary) bestiary=Resources.Load<Texture2D>("Bestiary");
            int i=(int)pool.Site;
            float u=Edges[row,i]/1774f,v=Edges[row,i+1]/1774f;
            GUI.DrawTextureWithTexCoords(dest,bestiary,R(reverse ? v : u,1-MonsterTop[row+1]/887f,
                reverse ? u-v : v-u,(MonsterTop[row+1]-MonsterTop[row])/887f));
        }

        static Color Tint(Element type) => type==Element.Fire ? RGB(0xff8b39) : type==Element.Ice ? Ice :
            type==Element.Lightning ? RGB(0xffe875) : type==Element.Mystic ? RGB(0xdb9aff) : Cream;

        static void ArrowHead(Vector2 tip,Vector2 direction)
        {
            var side=Vector2.Perpendicular(direction);
            var tail=tip-direction*31;
            Beam(tail,tip,5,Ink);
            Beam(tail,tip,2,Gold);
            for(int sign=-1;sign<=1;sign+=2)
            {
                Beam(tip,tip-direction*9+sign*side*4,3,Cream);
                Beam(tail,tail-direction*7+sign*side*4,4,Red);
            }
        }

        // Instant skills retain their original hit tick. These short trails are
        // cosmetic. Longbow arrows use actual flight coordinates below.
        void AttackTrail(Strike hit,Vector2 end)
        {
            var start=ScreenPoint(hit.From)-Vector2.up*54;
            float t=Mathf.Clamp01(hit.Age/.15f);
            var p=Vector2.Lerp(start,end,t);
            if (hit.Chain)
            {
                var kink=(start+end)*.5f+Vector2.up*23;
                var light=Fade(Ice,1-t);
                Beam(start,kink,5,light);
                Beam(kink,end,4,light);
            }
            else if (hit.Family==TowerBase.Cannon)
            {
                if (t<1)
                {
                    p.y-=160*t*(1-t);
                    Ring(p,10,Gold);
                    Gem(p,13,Panel);
                    Gem(p+new Vector2(-3,-4),5,Cream);
                }
                else Ring(end,12+(hit.Age-.15f)*385,Fade(Gold,1-(hit.Age-.15f)/.14f));
            }
            else if (t<1)
            {
                if (hit.Family==TowerBase.Arrow) ArrowHead(p,(end-start).normalized);
                else if (hit.Family==TowerBase.Bounce) Ring(p,10,Gold);
                else if (hit.Family==TowerBase.Vanguard)
                    Beam(end+new Vector2(-27,23),end+new Vector2(27,-23),6,Fade(Cream,1-t));
                else Ring(end,8+t*31,Fade(Mint,1-t));
            }
        }

        void UseSlot(int slot)
        {
            var t=run.Mastery.InSlot(slot);
            if (t==null) { packOpen=true; placing=null; return; }
            if (Slot(t)>0) { Pin(t); return; }
            ApplyFilter(Filter.All);
            ChooseGear(t);
            packPage=run.Pack.towers.IndexOf(t)/PageSize;
            if (run.Phase==Phase.Fight) { packOpen=true; return; }
            if (run.Count<Expedition.Capacity) Aim(t);
            else
            {
                packOpen=true;
                tradeNote=$"{run.Count} of {Expedition.Capacity} deployed. Select a tower to replace.";
                if (pinned!=null) swapping=true;
            }
        }

        void LoadoutButton(int slot)
        {
            int width=1260/Mastery.Slots,x=13+(slot-1)*width;
            Rect box=R(x,752,width-5,135);
            var t=run.Mastery.InSlot(slot);
            var d=t!=null && Slot(t)>0 ? run.Record(t.id) : null;
            bool over=Hot(box,()=>UseSlot(slot));
            bool selected=t!=null && (t==pinned || t==placing);
            Frame(box,selected ? Ice : over ? Cream : d!=null ? Copper : Edge,t==null ? Ink : Panel);
            Text(R(x+6,756,23,25),slot.ToString(),16,Gold);
            if (t==null) Text(box,"Empty",16,Muted);
            else
            {
                Art(t,new Vector2(box.center.x,790),69);
                Text(R(x+3,819,width-11,27),t.Name,17,selected ? Ice : Cream,true);
                string state=d==null ? run.Phase==Phase.Fight ? "Locked" : "Reserve" :
                    d.HP==0 ? "Fallen" : $"Field {Slot(t)}   ·   Lv {run.Level(t)}";
                Text(R(x+3,846,width-11,25),state,16,d==null ? Muted : d.HP==0 ? Red : Mint);
                if (d!=null) Bar(R(x+10,875,width-25,6),run.ProgressXP(t)/(float)MineDefense.Cost(run.Level(t)),Ice);
            }
            if (!modal && packOpen && run.Phase==Phase.Plan && d==null && candidate!=null && candidate.kitSlot<=0)
                rightActions.Add((box,()=>{
                    tradeNote=run.Mastery.Equip(builder,candidate,slot,()=>run.Drill || SaveTrade()) ?
                        "Equipped "+candidate.Name+"." : "Check tower requirements and expedition status.";
                }));
        }

        void Field()
        {
            DrawCliffs();
            string hint = run.Phase==Phase.Fight ? "Inspect deployed towers or prepare loose gear in Inventory.   •   Equipped towers are locked."
                : run.Count==0 ? "Place a tower on the trail, floor or ridge.   •   Stop the swarm before they reach the cart."
                : "Protect the cart. Three breaches lose the wave.   •   Select a tower to move it or inspect its gear.";
            if (run.Drill) hint=run.Phase==Phase.Plan
                ? "Practice only   •   Place all four towers. Use Vanguard to draw fire and Chime to protect nearby allies."
                : "Red targets first threat. Purple targets second. Melee cannot reach ledges. Select Vanguard to taunt.";
            if (run.Returning && run.Phase==Phase.Plan)
                hint=run.BossWave ? $"{run.BossName} approaches from the east. Stop the boss before it reaches the cart." :
                    run.Wave==2 ? "Deploy Vanguard on the road. Armor softens the rats’ small physical hits." :
                    run.Wave==3 ? "Hot coals bypass armor. Check Shock’s fire resistance before choosing which tower to protect." :
                    "Defend the west cart. Enemies enter from the right. Haste shortens the time between shots.";
            if (run.Mission==Contract.Sluice && run.Phase==Phase.Plan)
                hint=run.Wave==1 ? "Protect the east gate. Every third newt sprays water. Keep a Vanguard near the front." :
                    run.Wave==2 ? "Place Chime near your front line. Its ward and healing reach allies within 4.8 m." :
                    run.Wave==4 ? "With five deployed, select a field tower, then a reserve in Inventory to compare and swap." :
                    run.Wave==6 ? "Payload fills the third socket. It doubles hit damage but takes longer to fire." :
                    run.BossWave ? $"{run.BossName} arrives from the west. Keep the gate secure." :
                    "Check your tower trees for unspent points. Swapping keeps XP and runes on each item.";
            if (run.Mission==Contract.Foundry && run.Phase==Phase.Plan)
                hint=run.Wave==1 ? "Enemies enter from the east. Guard the smith to earn crafting supplies." :
                    run.Wave==2 ? "Open Inventory. Right-click Seedstone, then click a glowing common tower or rune." :
                    run.Wave==4 && !run.Mastery.Cleared(Contract.Sluice) ? "Deploy the rare Arrow from your inventory before the Kiln Drake arrives." :
                    run.Wave==4 ? "Filter for Rare in Inventory. Compare your new Arrow with your own work." :
                    run.BossWave ? $"{run.BossName} approaches from the east. Defend the smith." :
                    "Use Grit on a four-affix rare to recover a Starshard. Your gear keeps its tree and sockets.";
            if (!run.Returning && !run.Drill && run.Phase==Phase.Plan && run.Count>0)
            {
                switch(run.Wave)
                {
                    case 2:
                        if (run.Records.Any(d=>run.Unspent(d.Item)>0))
                            hint="Tower point available. Select your tower and open Tree to spend it.";
                        break;
                    case 3: hint="Try Fireburst   •   Select a tower, press I, then select the Type rune to preview splash damage."; break;
                    case 4: hint="Cannon has built-in splash. Place it from Inventory to catch beetles past your Arrow."; break;
                    case 7: hint="Bounce can strike three different targets. Look for a bend where enemies travel close together."; break;
                    case 8: hint="Chain forks from every bounce. Each fork can return to targets already hit by the main attack."; break;
                    case 10: hint="The Quarry King follows the pack. If he reaches the cart, the rescue fails."; break;
                }
            }
            if (!run.Paid && run.Mission==Contract.Sluice && run.Plan.Seeded && run.Wave>=3 && run.Phase==Phase.Plan && !run.BossWave)
                hint="Watch the banks for Spray newts. Their positions change on repeat visits.";
            if (run.Paid)
                hint=$"Tier {run.Route.Tier}    ·    +{run.Route.HealthPercent}% health    ·    Risks   {run.Route.Risks}    ·    "+
                    (run.RetrySpent ? "No retries left" : "One retry left")+
                    (run.BossWave ? "    ·    Stop "+run.BossName : run.Reversed ? "    ·    From the east" : "    ·    From the west");
            if (run.Map.Danger!=Hazard.None)
            {
                bool surge=run.Map.Danger==Hazard.Surge;
                string rule=surge ? "Surge   ·   Non-boss enemies move 50% faster for 2 s" :
                    "Eclipse   ·   Ridge towers lose 1 m of range for 3 s";
                hint=rule+"   •   "+(run.Phase==Phase.Fight ? "Select a tower to see its live range." :
                    (run.Reversed ? "Enemies from the east." : "Enemies from the west.")+
                    (run.BossWave ? "   "+run.BossName+" approaches." : ""));
                DrawHazard(surge);
            }
            if (run.Phase==Phase.Plan && run.Paid && run.Route.Has(Risk.Migration))
                hint+="    ·    Visitors   "+Habitat.For(run.Mission).Visitors;
            TowerItem preview = placing ?? pinned;
            if (preview!=null)
            {
                bool ghost=placing!=null;
                var p=ghost ? CursorPoint : run.Record(preview.id).Position;
                var weapon=run.Stats(preview);
                Color tint=Ice;
                if (ghost)
                {
                    Hot(Mine,Place);
                    string reason=run.CheckPlacement(preview,p,out var surface);
                    tint=reason!=null ? Red : Mint;
                    bool covers=false;
                    for (int i=1;i<currentMap.Road.Length;i++)
                        covers |= p.ToSegment(currentMap.Road[i-1],currentMap.Road[i])<=weapon.Radius;
                    hint = (reason ?? $"{(surface==Surface.Ridge ? "Ridge  ·  Z1" : "Ground  ·  Z0")}   •   Click to place {preview.Name}") +
                        (reason==null && !covers ? "   •   Out of reach of the trail!" : "") + "   •   Arrows to adjust   •   Esc cancels";
                }
                if (!ghost || Mine.Contains(pointer))
                {
                    Ring(ScreenPoint(p),weapon.Radius,Fade(tint,.80f));
                    for(int i=0;i<=48;i++)
                    {
                        var step=currentMap.Trail(i*.25f);
                        if (step.Distance(p)<=weapon.Radius) Gem(ScreenPoint(step),11,tint);
                    }
                    if (ghost)
                    {
                        Ring(pointer,MineMap.Footprint,tint);
                        if (placing.Base.span>0) Beam(pointer-Vector2.right*placing.Base.span,pointer+Vector2.right*placing.Base.span,5,tint);
                        GUI.color=Fade(tint,.84f);
                        Art(placing,pointer-Vector2.up*40,121);
                        GUI.color=Color.white;
                        Gem(pointer,9,tint);
                    }
                }
            }
            var cart=ScreenPoint(run.Cart);
            Cell(sheet,2,Square(cart-Vector2.up*21,144));
            if (breachAge<1.5f) Text(R(run.Reversed ? 18 : 1040,223,230,40),impact,22,Red,true);
            for (int i=0;i<5;i++)
            {
                var d=run.At(i);
                if (d==null || d.Item==placing) continue;
                Vector2 p=ScreenPoint(d.Position);
                int span=d.Item.Base.span;
                bool hover=placing==null && Hot(R(p.x-42-span,p.y-100,84+2*span,132),()=>Pin(d.Item));
                bool selected=d.Item==pinned;
                Ring(p,35,selected ? Ice : hover ? Cream : Edge);
                if (run.Eclipsed && d.Surface==Surface.Ridge)
                {
                    Ring(p,40,RGB(0xea93ff));
                    GUI.color=RGB(0xd289fc);
                }
                if (d.HP==0) GUI.color=Fade(Red,.43f);
                Art(d.Item,p-Vector2.up*40,121);
                GUI.color=Color.white;
                if (d.HP==0) Text(R(p.x-63,p.y-81,126,43),"Fallen",18,Red,true);
                else if (run.Phase==Phase.Fight)
                {
                    Bar(R(p.x-37,p.y-103,74,11),(float)d.HP/d.MaxHP,Mint);
                    if (d.Ward>0) Bar(R(p.x-37,p.y-110,74,8),d.Ward/3f,Ice);
                    if (d.Stripped(run.Clock)>0) Text(R(p.x-81,p.y-141,162,27),
                        $"Mystic −{d.Stripped(run.Clock)}%",16,RGB(0xe7a0ff),true,0,true);
                    var pulse=d.Item.Base.Pulse;
                    if (pulse!=null) Ring(p,pulse.radius,Fade(Gold,.45f*(1-run.Clock%run.Frequency(pulse)/(float)run.Frequency(pulse))));
                }
                Frame(R(p.x-15,p.y+10,30,30),selected ? Ice : Copper,Ink);
                Text(R(p.x-15,p.y+10,30,30),$"{i+1}",17,selected ? Ice : Gold,false,0,true);
            }
            // Keep attackers visible as they cross occupied road tiles.
            foreach(var e in run.Enemies)
            {
                var pos=ScreenPoint(e.Position);
                if (e.Windup>0)
                {
                    if (e.Attack==Attack.Slash)
                        pos=Vector2.Lerp(pos,ScreenPoint(e.Target.Position),.58f*Mathf.Pow((8-e.Windup)/7f,3));
                }
                bool ranged=e.RangedBody;
                float gait=e.Windup>0 ? 0 : Mathf.Abs(Mathf.Sin(e.Age*.75f));
                Monster(e.Habitat,e.Boss ? 2 : ranged ? 1 : 0,
                    Square(pos-Vector2.up*(14+5*gait),e.Boss ? 111 : e.Elite ? 93 : 69),e.Reverse);
                if (e.Windup>0 || e.Boss || e.Elite || ranged) Text(R(pos.x-85,pos.y-87,170,30),
                    e.Windup>0 && e.Moves!=null ? e.Move.Name : e.Boss ? run.BossName : e.Elite ? "Elite "+e.Habitat.Ground : ranged ? e.Habitat.Ranged : e.Habitat.Ground,16,e.Elite ? Gold : Tint(e.Element),false,0,true);
                Bar(R(pos.x-31,pos.y-54,62,10),(float)e.Health/e.MaxHealth,e.Fire!=null ? Gold : e.ShockUntil>run.Clock ? Ice : Red);
            }
            foreach (var e in run.Enemies)
            {
                if (e.Windup<=0) continue;
                Telegraph(e,e.Target,false);
                Telegraph(e,e.Second,true);
            }
            foreach(var flight in run.Flights)
            {
                var p=ScreenPoint(flight.Position);
                var dir=(ScreenPoint(flight.Target.Position)-p).normalized;
                ArrowHead(p,dir);
            }
            foreach (var hit in strikes)
            {
                Vector2 end=ScreenPoint(hit.To);
                if (hit.Jump)
                {
                    Vector2 start=ScreenPoint(hit.From);
                    var color=Fade(hit.Chain ? Ice : Gold,Mathf.Max(0,1-hit.Age*2));
                    Vector2 mid=(start+end)/2+Vector2.up*(hit.Chain ? -24 : 13);
                    Beam(start,mid,4,color);
                    Beam(mid,end,4,color);
                    continue;
                }
                if (hit.Damage<0)
                {
                    var color=hit.Direct ? RGB(0xe7a0ff) : Red;
                    if (hit.Age<.28f) Ring(end,26+hit.Age*77,color);
                    Text(R(end.x-55,end.y-108-hit.Age*62,110,43),$"{hit.Damage}",24,color,true);
                    continue;
                }
                if (hit.Direct && hit.Age<.29f) AttackTrail(hit,end);
                Text(R(end.x-36,end.y-67-hit.Age*55,72,33),hit.Damage.ToString(),24,
                     Fade(hit.Direct ? Cream : Red,1-hit.Age),true);
            }
            Frame(R(0,0,1600,67),Copper,Ink);
            Text(R(24,6,301,53),run.Paid ? $"T{run.Route.Tier}   {run.Location}" : run.Location,run.Paid ? 22 : 28,Cream,true,-1);
            Text(R(308,6,190,53),run.Drill ? "DRILL" : $"WAVE   {run.Wave} / {MineDefense.LastWave}",21,Gold,false,0,true);
            var pool=Habitat.For(run.Mission);
            Monster(pool,run.BossWave ? 2 : 0,R(511,5,55,55));
            Text(R(574,6,170,53),$"{run.Kills} / {run.Size} slain",21,Cream,false,-1);
            Text(R(748,6,172,53),run.Brace ? "Cart  +  Brace" : "Cart",21,Ice,false,1,true);
            for (int i=0;i<3;i++) Gem(new Vector2(950+35*i,33),20,run.Cargo>i ? Ice : Edge);
            Text(R(1043,6,235,53),$"{CharacterName}   ·   Lv {run.Mastery.Level}",20,Gold,true);
            Button(R(1292,8,108,49),speed+"×",()=>speed=speed==1 ? 2 : 1);
            Button(R(1406,8,182,49),"Pause   Esc",()=>paused=true);
            Frame(R(1278,64,322,642),Edge,Panel);
            Inspector();
            Fill(R(0,702,1600,198),Ink);
            if (packOpen && candidate!=null && candidate.kitSlot<=0 && run.Phase==Phase.Plan && run.Mastery.EmptySlot()==0)
                hint=$"All {Mastery.Slots} slots occupied. Right-click a reserve below to replace it.";
            Text(R(21,705,1240,43),hint,19,placing!=null ? Cream : Gold,false,-1);
            for (int slot=1;slot<=Mastery.Slots;slot++) LoadoutButton(slot);
            Button(R(1290,716,295,63),$"Inventory   [ I ]      {run.Count} / {Expedition.Capacity}",TogglePack);
            bool fight=run.Phase==Phase.Fight;
            Button(R(1290,786,295,101),fight ? "Pause" : placing!=null ? "Cancel" : "Start Wave",
                placing!=null ? ()=>placing=null : run.Count==0 ? null : Primary,true,25);
            // Paint only. The banner must never register an input target.
            if (bannerTime>0 && !packOpen && placing==null && !modal)
            {
                float a=Mathf.Clamp01(bannerTime*2);
                bool loot=!string.IsNullOrEmpty(lootNotice);
                Fill(R(382,79,516,loot ? 86 : 56),Fade(Ink,.91f*a));
                Fill(R(382,79,516,2),Fade(Copper,a));
                Text(R(392,83,496,46),$"Wave {clearedWave} clear    ·    {clearTicks/10f:0.0} s",25,Fade(Gold,a),true);
                if (loot) Text(R(394,126,492,31),lootNotice,17,Fade(Cream,a),false,0,true);
            }
            if (packOpen) { PackPanel(); FieldCurrency(); FieldBag(); }
        }

        void Telegraph(Crawler e,Defender target,bool hateful)
        {
            if (target==null) return;
            Vector2 a=ScreenPoint(e.Position), b=ScreenPoint(target.Position)-Vector2.up*36;
            Color color=hateful ? RGB(0xe7a0ff) : Red;
            Ring(b,16+e.Windup*2,color);
            float phase=(8-e.Windup)/7f;
            if (e.Attack==Attack.Spit)
            {
                var bolt=Vector2.Lerp(a,b,phase)-Vector2.up*(78*phase*(1-phase));
                Ring(bolt,10,color);
                Gem(bolt,15,Tint(e.Element));
                Gem(bolt-(b-a).normalized*15,8,Tint(e.Element));
            }
            else
            {
                Vector2 middle=Vector2.Lerp(a,b,phase);
                var tangent=Vector2.Perpendicular((b-a).normalized);
                Beam(middle-19*tangent,middle+19*tangent,6,color);
                Gem(middle,11,Cream);
            }
            float y=Mathf.Max(68,b.y-109);
            Fill(R(b.x-60,y,120,30),Fade(Ink,.88f));
            Text(R(b.x-80,y,160,31),hateful ? "2   Hateful" :
                 e.ForceTime>0 && e.Forced==target ? "1   Taunt" : "1   Threat",18,color,false,0,true);
        }

        bool reviewRunes;
        void ReviewFight()
        {
            Frame(R(301,92,998,716),Copper,Ink);
            var attacks=clearedWave>0 ? lastAttacks : run.Trace;
            var events=clearedWave>0 ? lastRunes : run.RuneEvents;
            Text(R(345,114,460,60),$"Wave {(clearedWave>0 ? clearedWave : run.Wave)}   ·   Combat log",30,Cream,true,-1);
            Button(R(831,119,187,49),"Attacks",attacks.Count>0 ? ()=>{reviewRunes=false; tracePage=0;} : null,!reviewRunes,18);
            Button(R(1028,119,187,49),"Runes",events.Count>0 ? ()=>{reviewRunes=true; tracePage=0;} : null,reviewRunes,18);
            Text(R(339,177,914,40),reviewRunes ? "Bonus damage is already included in the attacker’s total." : "Enemy number    •    target slot and threat at commitment    •    actual damage",19,Muted);
            Flourish(800,238,876);
            const int rows=11;
            int count=reviewRunes ? events.Count : attacks.Count;
            for (int i=0;i<rows;i++)
            {
                int index=count-1-tracePage*rows-i;
                if (index<0) break;
                string entry=reviewRunes ? events[index].Line : attacks[index];
                if (i%2==0) Fill(R(354,258+i*37,892,36),Panel);
                Text(R(370,258+i*37,860,36),entry,19,entry.Contains("destroyed") ? Red :
                    entry.Contains("Hateful") ? RGB(0xe7a0ff) : Cream,false,-1);
            }
            Button(R(372,700,254,63),"Newer",tracePage>0 ? ()=>tracePage-- : null);
            Button(R(672,700,254,63),"Back",Back,true);
            Button(R(972,700,254,63),"Older",(tracePage+1)*rows<count ? ()=>tracePage++ : null);
        }

        void Report()
        {
            bool won=run.Cargo>0;
            Button(R(1280,198,260,54),"Combat details",OpenMeter);
            Frame(R(350,166,900,568),Copper,Ink);
            Text(R(370,199,860,70),!won ? "Cart overrun" : run.Drill ? "Line held" : run.Finished ? (run.Returning ? run.Location+" secured" : "Glowstone recovered") : $"Wave {run.Wave} cleared",42,won ? Cream : Red,true);
            Text(R(386,276,828,45),$"{run.Kills} slain    ·    +{run.WaveGold} gold    ·    {run.Cargo} crystals safe    ·    {run.Clock*.1f:0.0} seconds",22,Muted);
            Flourish(800,341,735);
            if (run.Trace.Count==0 && run.RuneEvents.Count==0) Cell(won ? gear : sheet,3,R(732,365,136,136));
            else
            {
                var down=run.Records.FirstOrDefault(d=>d.HP==0);
                Text(R(391,358,818,53),down!=null ? $"{Label(down.Item)} fell to {down.LastHit}" : "Your towers survived.",22,down!=null ? Red : Mint);
                bool events=run.RuneEvents.Count>0;
                if (run.Trace.Count>0) Button(R(events ? 410 : 590,429,events ? 376 : 420,61),"Review attacks",
                    ()=>{reviewRunes=false; reviewing=true; tracePage=0;});
                if (events) Button(R(run.Trace.Count>0 ? 804 : 612,429,376,61),"Rune record",
                    ()=>{reviewRunes=true; reviewing=true; tracePage=0;},true);
            }
            if (run.Paid)
            {
                Text(R(385,506,830,77),run.Summary,21,Gold);
                Button(R(417,632,332,65),run.Closed ? "Tavern" : "Save and leave",LeaveField);
                Button(R(760,632,418,65),!saved ? "Retry save" : run.Closed ? "Expeditions" : "Use last retry",Next,true,23);
                return;
            }
            Text(R(385,506,830,77),!won && run.BossWave && run.Enemies.Count==0 ? $"{run.BossName} reached the cart. Cover a longer stretch of trail." : !won ? "Move your towers to cover more of the trail.\nRetry keeps your gear and resets this wave's XP."
                : run.Drill ? "Practice complete. Temporary towers stay here."
                : run.Returning ? (run.BuilderXP>0 ? $"+{run.BuilderXP} builder XP    ·    Level {run.Mastery.Level}    ·    {run.Mastery.Points} points available\n" : "")+run.Reward
                : "Quarry King defeated   •   Cadence fits an Augment socket.\n"+run.Reward,21,Gold);
            bool replay=run.Finished && PendingStory(run.Mastery,Page.Campaign)==Page.Campaign;
            Button(R(417,632,332,65),replay ? "Replay" : "Main Menu",replay ? Restart : LeaveField);
            Button(R(760,632,418,65),run.Finished ? (replay ? "Return to campaign" : StoryLabel(run.Mastery)) : "Retry Wave",Next,true,23);
        }
    }
}
