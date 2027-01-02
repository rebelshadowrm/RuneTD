using System;
using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        int inspected;
        static Color Banner(int region) => region==0 ? Gold : region==1 ? Ice : RGB(0xdda0ff);

        Vector2 atlasCenter,panStart,panOrigin;
        float zoom;
        Aptitude? travelChoice;
        bool classOpen,panning;
        Texture2D disc;
        readonly Vector2[] positions=new Vector2[Atlas.Nodes.Count];
        static readonly Rect mapWindow=R(22,116,1556,534);
        static readonly string[] glyphs={"+","A","◆","R","◎","∿","+","F","C","L","M","✦","C","P","A"};

        void OpenTraining()
        {
            talents=true;
            classOpen=panning=false;
            inspected=Guild.Region(builder)*4;
            travelChoice=null;
            CenterAtlas();
            ResetFocus();
        }

        void CenterAtlas()
        {
            zoom=.84f;
            atlasCenter=mapWindow.center-AxisVector(Guild.Region(builder))*536*zoom;
        }

        static Vector2 AxisVector(int region)
        {
            float a=Guild.Angles[region]*Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a),Mathf.Sin(a));
        }

        Vector2 NodePosition(int id)
        {
            var n=Atlas.Nodes[id];
            return atlasCenter+new Vector2((float)n.X,(float)n.Y)*zoom;
        }

        void ZoomAtlas(float next,Vector2 pivot)
        {
            next=Mathf.Clamp(next,.128f,2.1f);
            atlasCenter=pivot+(atlasCenter-pivot)*(next/zoom);
            zoom=next;
            ResetFocus();
        }

        void MapInput(UnityEngine.InputSystem.Mouse mouse,float wheel)
        {
            if (mouse.leftButton.wasReleasedThisFrame) panning=false;
            if (classOpen) return;
            if (panning && mouse.leftButton.isPressed)
            {
                atlasCenter=panOrigin+pointer-panStart;
                ResetFocus();
            }
            if (wheel!=0 && mapWindow.Contains(pointer))
                ZoomAtlas(zoom*(wheel>0 ? 1.24f : 1/1.24f),pointer);
        }

        void Disc(Vector2 point,float radius,Color color)
        {
            if (!disc)
            {
                var pixels=new Color32[64*64];
                for(int y=0;y<64;y++)
                for(int x=0;x<64;x++)
                    pixels[64*y+x]=Fade(Color.white,Mathf.Clamp01(32-Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f))));
                disc=SpritePixels(64,64,pixels);
            }
            GUI.color=color;
            GUI.DrawTexture(Square(point,radius*2),disc);
            GUI.color=Color.white;
        }

        static Color Affinity(Focus stat) => stat switch
        {
            Focus.Travel=>RGB(0xc5d6ee), Focus.Precision=>Mint, Focus.Attunement=>RGB(0xd8a4ff),
            Focus.Fire=>RGB(0xff7243), Focus.Cold=>RGB(0x62dfff), Focus.Lightning=>RGB(0xb4a0ff),
            Focus.Mystic=>RGB(0xe388fa), Focus.Periodic=>RGB(0x96de69), Focus.Healing=>Mint,
            Focus.Armor=>RGB(0xd8c7a2), Focus.Life=>RGB(0xf58276), Focus.Range=>RGB(0x65d8ac),
            _=>Gold
        };

        void DrawAtlas()
        {
            var m=Progress;
            Hot(mapWindow,()=>{panStart=pointer; panOrigin=atlasCenter; panning=true;});
            for(int i=0;i<positions.Length;i++) positions[i]=NodePosition(i);
            for(int i=0;i<positions.Length;i++)
            {
                var node=Atlas.Nodes[i];
                var p=positions[i];
                if (!In(mapWindow,-500*zoom).Contains(p)) continue;
                foreach(int j in node.Links)
                {
                    if (j>=i) continue;
                    bool active=m.Knows(i) && m.Knows(j);
                    bool themed=node.Stat==Atlas.Nodes[j].Stat;
                    Color ink=themed ? Color.Lerp(Ink,Affinity(node.Stat),.52f) : RGB(0x625546);
                    if (themed && zoom>.45f) Beam(p,positions[j],9,Fade(ink,.16f));
                    Beam(p,positions[j],active ? 4 : themed && zoom>.45f ? 3 : 2,active ? Gold : ink);
                }
                if (i<24 && i%4<2)
                    Beam(atlasCenter+AxisVector(node.Region)*300*zoom,p,3,m.Knows(i) ? Gold :
                        node.Region==Guild.Region(builder) ? Banner(node.Region) : Edge);
            }
            float crest=Mathf.Clamp(61*zoom,10,88);
            for(int r=0;r<6;r++)
            {
                var origin=atlasCenter+AxisVector(r)*300*zoom;
                if (!mapWindow.Contains(origin)) continue;
                bool active=Guild.Origins[r]==builder;
                Disc(origin,crest+7,active ? Gold : Edge);
                Disc(origin,crest+4,Ink);
                Emblem(Guild.Origins[r],Square(origin,crest*2));
                if (zoom>.55f)
                    Text(R(origin.x-89,origin.y+crest+6,178,27),Guild.Classes[(int)Guild.Origins[r]],16,active ? Gold : Muted);
            }
            int tip=-1;
            for(int i=0;i<positions.Length;i++)
            {
                var p=positions[i];
                if (!mapWindow.Contains(p)) continue;
                var node=Atlas.Nodes[i];
                bool major=node.Notable;
                float radius=Mathf.Clamp(zoom*(major ? 25 : 15),major ? 5 : 3,major ? 36 : 24);
                bool known=m.Knows(i), available=m.Available(builder,i);
                Color tint=Affinity(node.Stat);
                if (major && zoom>.32f)
                {
                    Disc(p,radius*2,Fade(tint,.05f));
                    Disc(p,radius*1.6f,Fade(tint,.08f));
                    Ring(p,radius+6,Fade(tint,.65f));
                }
                int id=i;
                bool over=!classOpen && Hot(Square(p,2*radius+4),()=>{inspected=id; travelChoice=null;});
                if (over) tip=i;
                if (known || over || i==inspected || available)
                    Disc(p,radius+Mathf.Min(9,radius*.45f),Fade(known ? Gold : tint,.18f));
                if (major) Gem(p,radius*1.72f,known ? Gold : Copper);
                Disc(p,radius,over ? Cream : known ? Gold : available ? tint : Color.Lerp(Edge,tint,.32f));
                if (radius<6) continue;
                Disc(p,radius-2,known ? RGB(0x774020) : RGB(0x101420));
                if (radius>=12)
                    Text(Square(p,2*radius),known ? "✓" : glyphs[(int)node.Stat],(int)radius,
                        known ? Cream : available ? tint : Fade(tint,.7f),false,0,true);
                else Disc(p,radius*.42f,known ? Gold : tint);
                if (i==inspected || over) Ring(p,radius+4,over ? Cream : Ice);
            }
            if (tip<0 || panning) return;
            var hover=Atlas.Nodes[tip];
            Vector2 pos=positions[tip];
            float x=pos.x>1100 ? pos.x-491 : pos.x+41,y=Mathf.Clamp(pos.y-66,119,522);
            Frame(R(x,y,450,124),Copper,Ink);
            Text(R(x+10,y+9,430,40),hover.Name,24,Gold,true);
            Text(R(x+10,y+46,430,37),m.TravelEffect(tip),18,Cream);
            Text(R(x+10,y+81,430,33),(hover.Notable ? "Notable   ·   " : "")+(m.Knows(tip) ? "Allocated" : m.Available(builder,tip) ? "1 point to reach" : m.Steps(builder,tip)+" points to reach"),17,Banner(hover.Region));
        }

        void ClassPanel()
        {
            Fill(mapWindow,Fade(Ink,.86f));
            Frame(R(267,147,1066,466),Copper,Ink);
            Emblem(builder,R(742,174,116,116));
            Text(R(290,300,1020,39),Guild.Classes[(int)builder]+"    ·    "+Guild.Regions[Guild.Region(builder)],26,Gold,true);
            Text(R(290,345,1020,69),Passives[Array.IndexOf(Guild.Order,builder)],21,Cream);
            for(int i=0;i<2;i++)
            {
                var path=Quests.Path(builder,i);
                int x=294+517*i;
                var c=Progress.Has(path) ? Gold : Edge;
                Frame(R(x,423,495,110),c,Panel);
                Text(R(x+6,429,483,39),Quests.Title(path)+(Progress.Has(path) ? "   ·   Chosen" : ""),22,Gold,true);
                Text(R(x+6,468,483,56),Quests.Lesson(path),17,Cream);
            }
            Text(R(292,548,1016,44),"Choose one specialization at the sunken ledger. It costs no passive points.",19,Muted);
        }

        void Training()
        {
            var m=Progress;
            Fill(Full,RGB(0x080d16));
            DrawAtlas();
            Frame(R(13,9,1574,105),Copper,Ink);
            Text(R(42,16,616,48),CharacterName+"    ·    "+Guild.Classes[(int)builder],27,Cream,true,-1);
            Text(R(43,63,571,38),$"Level {m.Level}    /    {Guild.Regions[Guild.Region(builder)]}    /    {m.Points} passive point{(m.Points==1 ? "" : "s")}",19,Gold,false,-1);
            Button(R(655,35,261,54),classOpen ? "Class   ▴" : "Class   ▾",()=>{classOpen=!classOpen;panning=false;});
            Button(R(939,35,74,54),"−",()=>ZoomAtlas(zoom/1.35f,mapWindow.center));
            Button(R(1023,35,74,54),"+",()=>ZoomAtlas(zoom*1.35f,mapWindow.center));
            Button(R(1108,35,197,54),"Whole tree",()=>{zoom=.195f; atlasCenter=mapWindow.center; classOpen=false;});
            Button(R(1318,35,224,54),"Starting area",()=>{CenterAtlas();classOpen=false;});
            if (classOpen) ClassPanel();
            Fill(R(0,650,1600,250),Ink);
            var n=Atlas.Nodes[inspected];
            Frame(R(25,656,1550,167),Edge,Panel);
            Text(R(63,663,850,50),n.Name+"    /    "+Guild.Regions[n.Region],26,Gold,true,-1);
            Text(R(63,712,850,46),m.TravelEffect(inspected),23,Cream,false,-1);
            bool known=m.Knows(inspected), open=m.Available(builder,inspected);
            Text(R(63,766,850,40),known ? "Allocated" : !open ? $"Follow the connected paths   ·   {m.Steps(builder,inspected)} points to reach" :
                m.Points>0 ? "Costs 1 passive point. This choice is permanent." : "Gain a level to earn another point.",18,Muted,false,-1);
            bool travel=n.Stat==Focus.Travel;
            for(int i=0;i<3;i++)
            {
                var stat=(Aptitude)i;
                var box=R(918+204*i,765,201,44);
                int total=m.Attribute(builder,stat);
                if (travel && open && m.Points>0 && !classOpen)
                    Button(box,stat+"  "+total+" +5",()=>travelChoice=stat,travelChoice==stat,16);
                else Text(box,stat+"  "+total,17,Gold);
            }
            bool ready=!travel || travelChoice.HasValue;
            Button(R(950,680,284,70),known ? "Allocated" : !ready && open ? "Choose a stat" : "Allocate",
                open && ready && m.Points>0 && !classOpen ?
                    ()=>m.Learn(builder,inspected,SaveTrade,travelChoice ?? Aptitude.Command) : null,true,22);
            Button(R(1249,680,218,70),"Done",Back);
            Text(R(0,835,1600,44),"Drag to pan     ·     Scroll to zoom     ·     Select a node to inspect it     ·     Gold paths are learned",19,Muted);
        }

        void CloseRescue()
        {
            var m=Progress;
            if (!m.ClaimRescue(()=>{ Save(); return saved; })) return;
            Show(Page.Campaign);
        }

        Texture2D glowstone,inclusions;
        void Inclusion(int index,Rect box)
        {
            if (!inclusions) inclusions=Resources.Load<Texture2D>("Inclusions");
            GUI.DrawTextureWithTexCoords(box,inclusions,R(index%3/3f,index<3 ? .5f : 0,1f/3,.5f));
        }

        void CrystalReward(int item,float x,string label)
        {
            if (!glowstone) glowstone=Resources.Load<Texture2D>("Glowstone");
            var box=R(x-71,272,142,142);
            if (item==0) GUI.DrawTextureWithTexCoords(box,glowstone,R(0,0,1f/3,1));
            else Inclusion(item,box);
            Text(R(x-160,418,320,58),label,28,Cream,true);
        }

        void Homecoming()
        {
            PrepareCompany();
            GUI.DrawTexture(Full,line>=2 ? tavern : mine,ScaleMode.ScaleAndCrop);
            int volunteer=System.Array.IndexOf(Guild.Order,builder);
            Actor(6,new Vector2(1086,449),1,151,true);
            Actor(volunteer,new Vector2(509,449),1,151,false);
            var who=line==1 ? volunteer : 6;
            Frame(R(85,555,1430,316),Copper,Ink);
            Portrait(who,R(107,580,232,232));
            Text(R(371,583,796,48),line==1 ? CharacterName : "Pell, the miner",30,Gold,true,-1);
            string words=line==0 ?
                "This survey stamp was on the King's shell. Fresh cuts, too.\nSomeone laid a trail of glowstone all the way to the hoist." :
                line==1 ? Guild.Replies[(int)builder] :
                line==2 ? "Back in town, we can crack this stone safely. See the\nseed inside? Whole, the stone powers a tower. Give\nthe seam a tap to free what grew inside." :
                "In town, open the chest or press I for inventory.\nRight-click Seedstone, then click a glowing item to make\nit magic. Twinshard adds a second modifier.";
            Text(R(371,642,799,111),words,24,Cream,false,-1);
            Text(R(371,772,811,48),line==3 ? "+1 Seedstone     +1 Twinshard     +1 builder level     +1 passive point" :
                "Rescue reward    /    Glowstone and one builder level",21,Ice,false,-1,true);
            if (line==2 || line==3)
            {
                Frame(R(600,254,400,253),Copper,Ink);
                if (line==2) CrystalReward(0,800,"Raw glowstone");
                else
                {
                    CrystalReward(1,706,SupplyKind.Ink.Name());
                    CrystalReward(2,894,SupplyKind.Pin.Name());
                }
            }
            StoryCue(1210,794,line==2 ? "Click to crack crystal" : line==3 ? "Click to claim reward" : "Click to continue");
            if (line==3) Text(R(1235,811,236,38),"Esc to leave",17,Muted,false,-1);
        }
    }
}
