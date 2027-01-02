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
        bool panning;
        string atlasNote;
        Texture2D disc;
        readonly Vector2[] positions=new Vector2[Atlas.Nodes.Count];
        static readonly Rect mapWindow=R(0,82,1600,568);

        void OpenTraining()
        {
            talents=true;
            panning=false;
            atlasNote=null;
            inspected=Guild.Region(builder)*4;
            travelChoice=null;
            CenterAtlas();
            if (Progress.ExpeditionsUnlocked)
            {
                zoom=.82f;
                atlasCenter=mapWindow.center;
                Mark(Progress.AscKnown(7) ? -8 : -1);
            }
            ResetFocus();
        }

        void CenterAtlas()
        {
            var direction=AxisVector(Guild.Region(builder));
            zoom=Mathf.Abs(direction.y)>.9f ? .48f : .63f;
            atlasCenter=mapWindow.center-direction*255*zoom;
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
            next=Mathf.Clamp(next,.088f,2.1f);
            atlasCenter=pivot+(atlasCenter-pivot)*(next/zoom);
            zoom=next;
            if (next<=.088f) atlasCenter=mapWindow.center;
            ResetFocus();
        }

        void MapInput(UnityEngine.InputSystem.Mouse mouse,float wheel)
        {
            if (mouse.leftButton.wasReleasedThisFrame) panning=false;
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
            Focus.Travel=>RGB(0xbcaa87),
            Focus.Cold=>RGB(0x72ecff),
            Focus.Fire or Focus.FirePierce or Focus.Flame or Focus.FireHit or Focus.Ignite or
                Focus.BurnTime or Focus.Fireburst or Focus.Area=>RGB(0xff8438),
            Focus.Attunement or Focus.Lightning or Focus.StormHit or Focus.StormPierce or
                Focus.Shock or Focus.Chain=>RGB(0x618fff),
            Focus.Mystic or Focus.Periodic or Focus.Cadence=>RGB(0xc584ff),
            Focus.Chime or Focus.Healing=>RGB(0x75ffdf),
            Focus.Life or Focus.Guard or Focus.Armor or Focus.Command=>RGB(0xff515d),
            Focus.Range or Focus.Speed or Focus.Arrows or Focus.Evasion or Focus.Haste or
                Focus.Precision or Focus.Bounce=>RGB(0x7ce35e),
            _=>RGB(0xffba57)
        };

        void Jewel(Vector2 p,float r,Focus f,bool major,bool lit,bool selected,bool open,Focus? accent=null)
        {
            var tint=Affinity(f);
            if (r<5 && !selected)
            {
                Disc(p,r,lit ? Gold : Color.Lerp(Ink,tint,major ? .87f : .58f));
                return;
            }
            if (major || open || selected)
            {
                Disc(p,r*1.84f,Fade(tint,.055f));
                Disc(p,r*1.45f,Fade(tint,.12f));
            }
            if (major) Gem(p,r*1.76f,lit ? Gold : Copper);
            if (selected) Disc(p,r+4,Cream);
            Disc(p,r+1,lit ? Gold : open ? Cream : major ? RGB(0xcb9556) : RGB(0x85745e));
            Disc(p,r*.89f,Ink);
            Disc(p,r*.74f,Color.Lerp(Ink,tint,lit ? .92f : .42f));
            Disc(p,r*.56f,Color.Lerp(Ink,tint,.18f));
            if (r<10) Disc(p,r*.34f,tint);
            else
            {
                float a=r*.38f,thick=Mathf.Max(2,r*.13f);
                var u=Vector2.up*a;
                var v=Vector2.right*a;
                Color c=lit ? Cream : tint;
                switch(f)
                {
                    case Focus.Life: case Focus.Healing: case Focus.Guard:
                        Beam(p-u,p+u,thick,c); Beam(p-v,p+v,thick,c); break;
                    case Focus.Range: case Focus.Evasion: case Focus.Speed: case Focus.Arrows:
                        Beam(p-u-v,p+u+v,thick,c); Beam(p+v,p+u+v,thick,c); Beam(p+u,p+u+v,thick,c); break;
                    case Focus.StormHit: case Focus.Lightning: case Focus.Chain: case Focus.Shock:
                        Beam(p-u*1.3f,p+v*.55f,thick,c); Beam(p+v*.55f,p-v*.55f,thick,c);
                        Beam(p-v*.55f,p+u*1.3f,thick,c); break;
                    case Focus.Armor:
                        Beam(p-u-v,p+u*.72f-v,thick,c); Beam(p-u+v,p+u*.72f+v,thick,c);
                        Beam(p-v+.72f*u,p+u*1.3f,thick,c); Beam(p+v+.72f*u,p+u*1.3f,thick,c); break;
                    case Focus.Travel: case Focus.Command: case Focus.Precision: case Focus.Attunement:
                        Gem(p,a*1.65f,c); break;
                    case Focus.Mystic: case Focus.Periodic: case Focus.Cadence:
                        Disc(p,a,c); Disc(p+.45f*v-.24f*u,a*.78f,Ink); break;
                    default:
                        Disc(p,a*.87f,c); Disc(p-.34f*u+.24f*v,a*.42f,Cream); break;
                }
                if (accent.HasValue) Disc(p+u*1.86f,r*.17f,Affinity(accent.Value));
            }
        }

        // The six full scenes run in company order, top row first. Only the
        // active builder needs a masked copy, shared between both tree states.
        Texture2D vocation;
        Builder illustrated;
        Texture2D Vocation(Builder who)
        {
            if (vocation && illustrated==who) return vocation;
            if (vocation) Destroy(vocation);
            var sheet=Resources.Load<Texture2D>("Vocations");
            int tile=Array.IndexOf(Guild.Order,who);
            int width=sheet.width/3, height=sheet.height/2;
            int size=Math.Min(width,height)-8;
            var pixels=sheet.GetPixels(tile%3*width+(width-size)/2,(1-tile/3)*height+(height-size)/2,size,size);
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float dx=(2*x+1f)/size-1, dy=(2*y+1f)/size-1;
                float d=dx*dx+dy*dy;
                float vignette=Mathf.SmoothStep(1,.38f,Mathf.InverseLerp(.40f,1,d));
                ref var pixel=ref pixels[y*size+x];
                pixel*=vignette;
                pixel.a=Mathf.Clamp01((1-d)*size*.25f);
            }
            vocation=new Texture2D(size,size,TextureFormat.RGBA32,true);
            vocation.wrapMode=TextureWrapMode.Clamp;
            vocation.filterMode=FilterMode.Trilinear;
            vocation.SetPixels(pixels);
            vocation.Apply(true,true);
            Resources.UnloadAsset(sheet);
            illustrated=who;
            return vocation;
        }

        // Leave a clear central silhouette for the builder's hands and tools.
        static readonly Vector2[] trail={new(178,57),new(208,-23),new(164,134),new(193,-103),new(113,192),new(124,-182),new(48,228)};
        Vector2 AscentPosition(int id)
        {
            var pos=trail[id%7];
            if (id<7) pos.x=-pos.x;
            return atlasCenter+pos*zoom;
        }

        void Mark(int id)
        {
            inspected=id;
            travelChoice=null;
            atlasNote=null;
        }

        string NodeName(int id)
        {
            if (id>=0) return Atlas.Nodes[id].Name;
            var path=Quests.Path(builder,(-1-id)/7);
            int rank=(-1-id)%7;
            return rank==0 ? Quests.Title(path) : Quests.Title(path)+"   ·   "+Atlas.Label(Mastery.AscStat(path,rank));
        }

        string NodeDetail(int id)
        {
            if (id>=0) return Progress.TravelEffect(id);
            var path=Quests.Path(builder,(-1-id)/7);
            int rank=(-1-id)%7;
            if (rank==0) return Quests.Lesson(path);
            var f=Mastery.AscStat(path,rank);
            return Atlas.Describe(f,Mastery.AscAmount(f,rank));
        }

        void Medallion(ref int tip)
        {
            var m=Progress;
            float radius=300*zoom;
            var c=atlasCenter;
            if (!In(mapWindow,-radius*1.4f).Contains(c)) return;
            Disc(c,radius*1.06f,Fade(Copper,.1f));
            Disc(c,radius,Copper);
            Disc(c,radius*.984f,Ink);
            Disc(c,radius*.94f,Gold);
            GUI.color=m.ExpeditionsUnlocked ? RGB(0xc3bdc8) : Color.white;
            GUI.DrawTexture(Square(c,radius*1.87f),Vocation(builder));
            GUI.color=Color.white;
            if (zoom>.2f)
            {
                Ring(c,radius,Copper);
                Ring(c,radius*.936f,Gold);
                for(int i=0;i<36;i++)
                {
                    float a=i*Mathf.PI/18;
                    Gem(c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius*.965f,radius*(i%3==0 ? .044f : .025f),i%3==0 ? Gold : Copper);
                }
            }
            var start=c+AxisVector(Guild.Region(builder))*radius;
            Disc(start,40*zoom,Gold);
            Disc(start,36*zoom,Ink);
            Gem(start,44*zoom,Gold);
            Gem(start,27*zoom,Ink);
            Disc(start,9*zoom,Ice);
            if (!m.ExpeditionsUnlocked) return;
            for(int i=0;i<14;i++)
            {
                var p=AscentPosition(i);
                int parent=Mastery.Parent[i%7];
                if (parent<0) continue;
                var from=AscentPosition(i/7*7+parent);
                Beam(p,from,Mathf.Max(2,9*zoom),Fade(Ink,.87f));
                Beam(p,from,Mathf.Max(1,4*zoom),m.AscKnown(i) ? Gold : Copper);
            }
            for(int i=0;i<14;i++)
            {
                var p=AscentPosition(i);
                if (!mapWindow.Contains(p)) continue;
                int id=-i-1;
                bool major=i%7==0 || i%7>=5;
                float r=(major ? 29 : 18)*zoom;
                bool over=Hot(Square(p,2*r+4),()=>Mark(id));
                if (over) tip=id;
                Disc(p,r*1.2f,Ink);
                Jewel(p,r,Mastery.AscStat(Quests.Path(builder,i/7),i%7),major,m.AscKnown(i),over || inspected==id,m.AscOpen(i));
            }
        }

        void DrawAtlas()
        {
            var m=Progress;
            Hot(mapWindow,()=>{panStart=pointer; panOrigin=atlasCenter; panning=true;});
            for(int i=0;i<positions.Length;i++) positions[i]=NodePosition(i);
            for(int i=0;i<positions.Length;i++)
            {
                var node=Atlas.Nodes[i];
                var p=positions[i];
                if (!In(mapWindow,-510*zoom).Contains(p)) continue;
                foreach(int j in node.Links)
                {
                    if (j>=i) continue;
                    bool active=m.Knows(i) && m.Knows(j);
                    Color ink=node.Stat==Atlas.Nodes[j].Stat && node.Stat!=Focus.Travel
                        ? Color.Lerp(RGB(0x493b32),Affinity(node.Stat),.26f) : RGB(0x61533e);
                    Beam(p,positions[j],active ? 3 : Mathf.Clamp(zoom*3,.9f,2.6f),active ? Gold : ink);
                }
                if (i<24 && i%4<2 && node.Region==Guild.Region(builder))
                    Beam(atlasCenter+AxisVector(node.Region)*300*zoom,p,3,m.Knows(i) ? Gold : Copper);
            }
            int tip=int.MinValue;
            Medallion(ref tip);
            for(int i=0;i<positions.Length;i++)
            {
                var p=positions[i];
                if (!mapWindow.Contains(p)) continue;
                int id=i;
                var n=Atlas.Nodes[i];
                float r=Mathf.Clamp(zoom*(n.Notable ? 26 : 16),n.Notable ? 2.8f : 1.6f,n.Notable ? 40 : 27);
                bool over=Hot(Square(p,2*r+Mathf.Min(6,r*.5f)),()=>Mark(id));
                if (over) tip=id;
                Jewel(p,r,n.Stat,n.Notable,m.Knows(i),over || inspected==i,m.Available(builder,i),n.Extra>0 ? n.Secondary : null);
            }
            if (tip==int.MinValue || panning) return;
            Vector2 pos=tip<0 ? AscentPosition(-1-tip) : positions[tip];
            float x=pos.x>880 ? pos.x-698 : pos.x+48,y=Mathf.Clamp(pos.y-66,87,524);
            Frame(R(x,y,650,124),Copper,Ink);
            Text(R(x+10,y+9,630,40),NodeName(tip),24,Gold,true);
            Text(R(x+10,y+46,630,37),NodeDetail(tip),18,Cream);
            Text(R(x+10,y+81,630,33),tip<0 ? "Ascendancy" : m.Knows(tip) ? "Allocated" :
                (Atlas.Nodes[tip].Notable ? "Notable    ·    " : "")+(m.Available(builder,tip) ? "1 point to reach" : m.Steps(builder,tip)+" points to reach"),17,Gold);
        }

        void Training()
        {
            var m=Progress;
            Fill(Full,RGB(0x080d16));
            DrawAtlas();
            Frame(R(0,0,1600,82),Copper,Ink);
            Text(R(36,5,386,42),CharacterName+"    ·    "+Guild.Classes[(int)builder],24,Cream,true,-1);
            Text(R(37,43,390,32),$"Level {m.Level}    ·    {m.Coins} gold",19,Gold,false,-1);
            Text(R(435,4,726,73),Passives[Array.IndexOf(Guild.Order,builder)],20,Cream);
            Text(R(1175,6,380,68),$"{m.Points} passive point{(m.Points==1 ? "" : "s")}"+
                (m.ExpeditionsUnlocked ? $"\n{m.AscentPoints} Ascendancy point{(m.AscentPoints==1 ? "" : "s")}" : ""),22,Gold,false,1);
            Fill(R(0,650,1600,250),Ink);
            bool asc=inspected<0;
            int id=asc ? -1-inspected : inspected;
            bool known=asc ? m.AscKnown(id) : m.Knows(id);
            bool open=asc ? m.AscOpen(id) : m.Available(builder,id);
            int points=asc ? m.AscentPoints : m.Points;
            bool travel=!asc && Atlas.Nodes[id].Stat==Focus.Travel;
            Frame(R(25,656,1550,167),Edge,Panel);
            Text(R(63,663,850,50),NodeName(inspected),26,Gold,true,-1);
            Text(R(63,712,850,46),NodeDetail(inspected),21,Cream,false,-1);
            string status=known ? "Allocated" : asc ? open ? "Ascendancy" :
                m.discipline!=Discipline.None && !m.Has(Quests.Path(builder,id/7)) ? "Requires a different vow" : "Requires the preceding node" :
                open ? Guild.Regions[Atlas.Nodes[id].Region] : $"{m.Steps(builder,id)} points to reach";
            Text(R(63,766,850,40),atlasNote ?? status,18,Muted,false,-1);
            for(int i=0;i<3;i++)
            {
                var stat=(Aptitude)i;
                var box=R(918+204*i,765,201,44);
                int total=m.Attribute(builder,stat);
                if (travel && open && m.Points>0)
                    Button(box,stat+"  "+total+" +5",()=>travelChoice=stat,travelChoice==stat,16);
                else Text(box,stat+"  "+total,17,Gold);
            }
            bool ready=!travel || travelChoice.HasValue;
            void Spend()
            {
                if (asc) atlasNote=m.Ascend(builder,id,SaveTrade);
                else if (known) atlasNote=m.Refund(builder,id,SaveTrade);
                else atlasNote=m.Learn(builder,id,SaveTrade,travelChoice ?? Aptitude.Command) ? null : "Could not allocate";
                travelChoice=null;
            }
            Button(R(950,680,284,70),known ? $"Refund   ·   {Mastery.RefundPrice} gold" : !ready && open ? "Choose a stat" : "Allocate",
                !m.ticket.Active && (known || open && ready && points>0) ? Spend : null,true,22);
            Button(R(1249,680,218,70),"Done",Back);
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
