using System;
using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        const int NoNode=int.MinValue;
        int inspected=NoNode;
        readonly System.Collections.Generic.HashSet<int> refunds=new();
        Rect passiveCard;
        static Color Banner(int region) => region==0 ? Gold : region==1 ? Ice : RGB(0xdda0ff);

        Vector2 atlasCenter,panStart,panOrigin;
        float zoom;
        Aptitude? travelChoice;
        bool panning;
        string atlasNote;
        Texture2D disc;
        readonly Vector2[] positions=new Vector2[Atlas.Nodes.Count];
        static readonly Rect mapWindow=R(0,82,1600,738);

        void OpenTraining()
        {
            talents=true;
            panning=false;
            ClearSelection();
            CenterAtlas();
            if (Progress.ExpeditionsUnlocked)
            {
                zoom=1.05f;
                atlasCenter=mapWindow.center;
            }
            ResetFocus();
        }

        void CenterAtlas()
        {
            var direction=AxisVector(Guild.Region(builder));
            zoom=Mathf.Abs(direction.y)>.9f ? .575f : .69f;
            atlasCenter=mapWindow.center-direction*328*zoom;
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
            if (inspected!=NoNode) ClearSelection();
            next=Mathf.Clamp(next,.104f,2.1f);
            atlasCenter=pivot+(atlasCenter-pivot)*(next/zoom);
            zoom=next;
            if (next<=.104f) atlasCenter=mapWindow.center;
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
            Focus.Elemental or Focus.Fire or Focus.FirePierce or Focus.Flame or Focus.FireHit or Focus.Ignite or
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

        void ClearSelection()
        {
            inspected=NoNode;
            refunds.Clear();
            travelChoice=null;
            atlasNote=null;
            ResetFocus();
        }

        void Mark(int id)
        {
            var m=Progress;
            int index=id<0 ? -1-id : id;
            bool known=id<0 ? m.AscKnown(index) : m.Knows(index);
            if (known && !m.ticket.Active)
            {
                inspected=NoNode;
                travelChoice=null;
                atlasNote=null;
                if (!refunds.Add(id)) refunds.Remove(id);
                ResetFocus();
                return;
            }
            if (refunds.Count>0) return;
            bool open=id<0 ? m.AscOpen(index) && m.AscentPoints>0 : m.Available(builder,id) && m.Points>0;
            bool choose=id!=inspected && open && !m.ticket.Active;
            ClearSelection();
            if (choose) inspected=id;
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
                if (refunds.Contains(id)) Disc(p,r+7,Red);
                Jewel(p,r,Mastery.AscStat(Quests.Path(builder,i/7),i%7),major,m.AscKnown(i),over || inspected==id,m.AscOpen(i));
            }
        }

        // Follow the local line through small passives. Stop at each junction
        // so a fork never bends toward an unrelated branch.
        Vector2 PathControl(int id,int other)
        {
            var p=positions[id];
            var links=Atlas.Nodes[id].Links;
            if (links.Count!=2 || Atlas.Nodes[id].Notable)
                return Vector2.Lerp(p,positions[other],1f/3);
            int neighbor=links[0]==other ? links[1] : links[0];
            return p+(positions[other]-positions[neighbor])/6;
        }

        void DrawLink(int i,int j,bool active)
        {
            var p=positions[i];
            var q=positions[j];
            var a=Atlas.Nodes[i].Stat;
            var b=Atlas.Nodes[j].Stat;
            bool belt=Atlas.OnHighway(i) && Atlas.OnHighway(j);
            bool approach=i>=Atlas.FirstRoad && i<Atlas.FirstRoad+48 ||
                j>=Atlas.FirstRoad && j<Atlas.FirstRoad+48;
            Color ink=active ? Gold : belt ? RGB(0xa58a5a) : approach ? RGB(0x887451) :
                a==b && a!=Focus.Travel ? Color.Lerp(RGB(0x493b32),Affinity(a),.33f) : RGB(0x61533e);
            float width=active ? 3 : Mathf.Clamp(zoom*(belt ? 4.5f : 3),belt ? 1.6f : .95f,2.6f);
            if (zoom<.18f || (!belt && !approach && i<Atlas.FirstLane))
            {
                Beam(p,q,width,ink);
                return;
            }
            Vector2 c=PathControl(i,j),d=PathControl(j,i);
            if (belt)
            {
                // Ease along the ring even at the radial entrances.
                Vector2 mid=(p+q)*.5f-atlasCenter;
                Vector2 bow=mid.normalized*(q-p).sqrMagnitude/(6*mid.magnitude);
                c=Vector2.Lerp(p,q,1f/3)+bow;
                d=Vector2.Lerp(q,p,1f/3)+bow;
            }
            Vector2 previous=p;
            int segments=zoom>.9f ? 12 : 6;
            for(int k=1;k<=segments;k++)
            {
                float t=(float)k/segments,u=1-t;
                Vector2 next=u*u*u*p+3*u*u*t*c+3*u*t*t*d+t*t*t*q;
                Beam(previous,next,width,ink);
                previous=next;
            }
        }

        void DrawAtlas()
        {
            var m=Progress;
            Hot(mapWindow,()=>{
                if (inspected!=NoNode) ClearSelection();
                panStart=pointer; panOrigin=atlasCenter; panning=true;});
            for(int i=0;i<positions.Length;i++) positions[i]=NodePosition(i);
            for(int i=0;i<positions.Length;i++)
            {
                var node=Atlas.Nodes[i];
                var p=positions[i];
                if (!In(mapWindow,-510*zoom).Contains(p)) continue;
                foreach(int j in node.Links)
                {
                    if (j>=i) continue;
                    DrawLink(i,j,m.Knows(i) && m.Knows(j));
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
                if (Atlas.OnHighway(i)) r*=1.22f;
                bool over=Hot(Square(p,2*r+Mathf.Min(6,r*.5f)),()=>Mark(id));
                if (over) tip=id;
                if (refunds.Contains(id)) Disc(p,r+7,Red);
                Jewel(p,r,n.Stat,n.Notable,m.Knows(i),over || inspected==i,m.Available(builder,i),n.Extra>0 ? n.Secondary : null);
            }
            if (inspected!=NoNode) NodeCard(inspected,true);
            else if (tip!=NoNode && !panning && mapWindow.Contains(pointer)) NodeCard(tip,false);
        }

        void NodeCard(int key,bool choosing)
        {
            var m=Progress;
            bool asc=key<0;
            int id=asc ? -1-key : key;
            bool travel=!asc && Atlas.Nodes[id].Stat==Focus.Travel;
            bool known=asc ? m.AscKnown(id) : m.Knows(id);
            bool open=asc ? m.AscOpen(id) : m.Available(builder,id);
            Vector2 pos=asc ? AscentPosition(id) : positions[id];
            float height=choosing ? (travel ? 245 : 162) : 117;
            float x=pos.x>800 ? pos.x-697 : pos.x+47;
            float y=Mathf.Clamp(pos.y-59,mapWindow.y+5,mapWindow.yMax-height-5);
            var card=R(x,y,650,height);
            Frame(card,Copper,Ink);
            Text(R(x+10,y+6,630,38),NodeName(key),24,Gold,true);
            Text(R(x+10,y+43,630,37),NodeDetail(key),18,Cream);
            if (!choosing)
            {
                string state=refunds.Contains(key) ? "Pending refund" : m.ticket.Active ? "Contract in progress" :
                    known ? "Allocated" : !open ? "Unconnected" : asc ? "Ascendancy" : Atlas.Nodes[id].Notable ? "Notable" : "";
                if (state.Length>0) Text(R(x+10,y+79,630,30),state,16,Muted);
                return;
            }

            passiveCard=card;
            Hot(card,()=>{});
            if (travel)
            {
                for(int i=0;i<3;i++)
                {
                    var stat=(Aptitude)i;
                    int total=m.Attribute(builder,stat);
                    Button(R(x+13+i*210,y+86,204,44),$"{stat}  {total} → {total+5}",()=>travelChoice=stat,travelChoice==stat,16);
                }
                string benefit=travelChoice switch
                {
                    Aptitude.Command=>"Every 5 Command increases tower health by 1%.",
                    Aptitude.Precision=>"Every 10 Precision increases tower range by 1%.",
                    Aptitude.Attunement=>"Every 10 Attunement grants towers +1% elemental resistance.",
                    _=>""
                };
                Text(R(x+10,y+131,630,32),benefit,16,Mint);
            }
            void Spend()
            {
                atlasNote=asc ? m.Ascend(builder,id,SaveTrade) :
                    m.Learn(builder,id,SaveTrade,travelChoice ?? Aptitude.Command) ? null : "Could not allocate";
                if (atlasNote==null) ClearSelection();
            }
            Button(R(x+13,card.yMax-70,303,55),"Cancel",ClearSelection);
            Button(R(x+334,card.yMax-70,303,55),"Allocate",!travel || travelChoice.HasValue ? Spend : null,true);
        }

        void Training()
        {
            var m=Progress;
            Fill(Full,RGB(0x080d16));
            DrawAtlas();
            Frame(R(0,0,1600,82),Copper,Ink);
            Text(R(36,5,386,42),CharacterName+"    ·    "+Guild.Classes[(int)builder],24,Cream,true,-1);
            Text(R(37,43,390,32),$"Level {m.Level}    ·    {m.Coins} gold",19,Gold,false,-1);
            if (refunds.Count>0)
            {
                int cost=refunds.Count*Mastery.RefundPrice;
                Text(R(408,6,615,68),$"Refund {refunds.Count} point{(refunds.Count==1 ? "" : "s")}    ·    {cost} gold",
                    23,cost>m.Coins ? Red : Gold);
                Button(R(1040,13,238,55),"Cancel",ClearSelection);
                Button(R(1294,13,270,55),"Apply",cost>m.Coins ? null : ()=>{
                    atlasNote=m.RefundSelection(builder,refunds,SaveTrade);
                    if (atlasNote==null) ClearSelection();
                },true);
            }
            else
            {
                Text(R(435,4,726,73),Passives[Array.IndexOf(Guild.Order,builder)],20,Cream);
                Text(R(1175,6,380,68),$"{m.Points} passive point{(m.Points==1 ? "" : "s")}"+
                    (m.ExpeditionsUnlocked ? $"\n{m.AscentPoints} Ascendancy point{(m.AscentPoints==1 ? "" : "s")}" : ""),22,Gold,false,1);
            }
            if (atlasNote!=null)
            {
                Frame(R(470,88,660,45),Copper,Ink);
                Text(R(475,90,650,41),atlasNote,18,Cream);
            }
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
