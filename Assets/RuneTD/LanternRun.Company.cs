using System;
using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        static readonly Vector2[] Faces={
            new Vector2(170,294),new Vector2(408,266),new Vector2(654,278),
            new Vector2(944,303),new Vector2(1262,318),new Vector2(1518,280)
        };
        static readonly string[] Themes={
            "Fortification   ·   Breach defense","Vitality   ·   Endurance","Reach   ·   Positioning",
            "Opening strike   ·   Burst","Over time   ·   Ailments","Restoration   ·   Sustain"
        };
        static readonly string[] Passives={
            "Brace protects the cart from the first ordinary breach each wave.",
            "Every tower gains 10 maximum health.",
            "Every tower gains 0.5 m of attack range.",
            "Each tower’s first shot every wave deals 4 extra damage.",
            "Fateweave repeats hits, healing and wards for 2 s.\nHalf of incoming damage is taken later in two ticks.",
            "Every 3 s, each surviving tower recovers 2 health."
        };

        Texture2D company,room,volunteers,doorstep,pell;
        readonly Texture2D[] portraits=new Texture2D[6];

        static Texture2D SpritePixels(int width,int height,Color32[] colors)
        {
            var image=new Texture2D(width,height,TextureFormat.RGBA32,false);
            image.wrapMode=TextureWrapMode.Clamp;
            image.SetPixels32(colors);
            image.Apply(false,true);
            return image;
        }

        void PrepareCompany()
        {
            if (company) return;
            room=Resources.Load<Texture2D>("CommonRoom");
            volunteers=Resources.Load<Texture2D>("Volunteers");
            doorstep=Resources.Load<Texture2D>("Doorstep");
            pell=Resources.Load<Texture2D>("Pell");
            company=Resources.Load<Texture2D>("Company");
            var pixels=company.GetPixels32();
            Color32 Sample(int x,int y)
            {
                int u=Mathf.Clamp(x*company.width/1672,0,company.width-1);
                int v=Mathf.Clamp(y*company.height/941,0,company.height-1);
                return pixels[(company.height-v-1)*company.width+u];
            }
            for(int n=0;n<6;n++)
            {
                var icon=new Color32[148*148];
                for(int y=0;y<148;y++)
                for(int x=0;x<148;x++)
                {
                    int dx=x-74,dy=y-74;
                    if (dx*dx+dy*dy<=73*73)
                        icon[(147-y)*148+x]=Sample((int)Faces[n].x+dx,(int)Faces[n].y+dy);
                }
                portraits[n]=SpritePixels(148,148,icon);
            }
        }

        void OnDestroy()
        {
            BindKeyboard(null);
            if (disc) Destroy(disc);
            foreach(var image in portraits) if (image) Destroy(image);
        }

        void Emblem(Builder who,Rect rect)
        {
            PrepareCompany();
            int n=Array.IndexOf(Guild.Order,who);
            GUI.DrawTexture(rect,portraits[n]);
            Ring(rect.center,rect.width/2,Banner(n/2));
        }

        static Vector2 Seal(int i) => new Vector2(550+100*i,752);

        float sceneTime;
        void FinishOpening() => Begin();

        const float DoorTime=1.45f, ArrivalEnd=3.05f, WalkEnd=1.95f;
        static readonly Vector2[] Seats={
            new Vector2(335,381),new Vector2(450,632),new Vector2(654,408),
            new Vector2(1224,469),new Vector2(1215,643),new Vector2(1356,326)
        };
        static readonly Vector2 MinerSpot=new Vector2(816,574);
        // Tight frame bounds in the 1659 x 948 sheet. Align soles, not tile centres.
        static readonly int[] SpriteLeft={44,277,522,734,958,1190,1412};
        static readonly int[] SpriteRight={244,499,702,935,1165,1387,1617};
        static readonly int[] SpriteTop={3,240,491,717};
        static readonly int[] SpriteBottom={231,479,710,939};

        static int Stride(float seconds)
        {
            int step=(int)(seconds*10)%4;
            return step==0 ? 2 : step==2 ? 3 : 1;
        }

        void Actor(int index,Vector2 feet,int pose,float height,bool left,bool highlight=false)
        {
            float x=SpriteLeft[index], y=SpriteTop[pose];
            float w=SpriteRight[index]-x, h=SpriteBottom[pose]-y;
            var uv=R((left ? x+w : x)/1659,1-(y+h)/948,(left ? -w : w)/1659,h/948);
            float width=w*height/238;
            if (pose!=1) height*=.93f;
            var box=R(feet.x-width/2,feet.y-height,width,height);
            if (pose!=0)
                for(int i=0;i<3;i++) Fill(R(feet.x-width*.32f+i*5,feet.y-8-i*2,width*.64f-i*10,10+i*4),Fade(Ink,.24f));
            if (highlight)
            {
                // Alpha silhouette against the busy tables.
                var old=GUI.color;
                GUI.color=new Color(3,2,1,.72f);
                GUI.DrawTextureWithTexCoords(In(box,-5),volunteers,uv);
                GUI.color=old;
            }
            GUI.DrawTextureWithTexCoords(box,volunteers,uv);
        }

        void Portrait(int index,Rect box)
        {
            Frame(box,Copper,Ink);
            if (index==6) GUI.DrawTexture(In(box,5),pell);
            else
            {
                Vector2 face=Faces[index];
                GUI.DrawTextureWithTexCoords(In(box,5),company,
                    R((face.x-112)/1672,1-(face.y+135)/941,224f/1672,224f/941));
            }
        }

        void DrawRoom(int active,bool answering)
        {
            GUI.DrawTexture(R(0,-109,1600,900),room);
            Fill(R(0,791,1600,109),Ink);
            Fill(Full,Fade(Ink,.18f));
            for(int i=0;i<6;i++)
            {
                // Leave the stool behind when its occupant stands.
                if (i!=1 && i!=3 && i!=4)
                {
                    float x=Seats[i].x+(i<3 ? -17 : 17),y=Seats[i].y;
                    for(int j=-1;j<=1;j++)
                    {
                        float leg=x+24*j;
                        Fill(R(leg-6,y-54,13,55),Ink);
                        Fill(R(leg-4,y-51,7,49),RGB(0x783928));
                        Fill(R(leg-4,y-49,2,43),Copper);
                    }
                    Frame(R(x-39,y-56,78,19),Edge,RGB(0x893c25));
                    Fill(R(x-35,y-53,70,3),Copper);
                }
                if (!answering || i!=active)
                {
                    bool lit=!answering && i==active;
                    if (lit && chosenClass && Guild.Order[i]==builder)
                    {
                        float t=Mathf.SmoothStep(0,1,(Time.unscaledTime-pickedAt)*4);
                        Actor(i,Seats[i]+new Vector2(i<3 ? 42 : -42,34)*t,1,134+45*t,i>=3,true);
                    }
                    else Actor(i,Seats[i],0,134,i>=3,lit);
                    if (!answering)
                    {
                        var mark=Seats[i]+new Vector2(0,-141);
                        Gem(mark,lit ? 24 : 16,lit ? Cream : Gold);
                        Gem(mark,lit ? 13 : 8,Banner(i/2));
                    }
                }
            }
            bool fromRight=active>=3;
            if (answering)
            {
                float progress=Mathf.Clamp01((sceneTime-.35f)/(WalkEnd-.35f));
                Vector2 end=MinerSpot+new Vector2(fromRight ? 130 : -130,-8);
                // Step away from tables into the aisle before turning toward Pell.
                Vector2 start=Seats[active];
                Vector2 aisle=new Vector2(fromRight ? 1060 : 569,active==0 ? 421 : end.y);
                if (active==0) aisle=new Vector2(414,486);
                if (active==5) aisle=new Vector2(1035,341);
                Vector2 point=progress<.5f ? Vector2.Lerp(start,aisle,progress*2) :
                    Vector2.Lerp(aisle,end,progress*2-1);
                int pose=sceneTime<.12f ? 0 : progress<=0 || progress>=1 ? 1 : Stride(sceneTime-.35f);
                Actor(active,point,pose,142,fromRight);
            }
            Actor(6,MinerSpot,1,145,!fromRight);
        }

        void CompanyChoice()
        {
            PrepareCompany();
            int chosen=chosenClass ? Array.IndexOf(Guild.Order,builder) : -1, preview=chosen;
            for(int i=0;i<6;i++)
            {
                int n=i;
                Action pick=()=>SelectClass(n);
                bool over=Hot(R(Seats[i].x-59,Seats[i].y-150,118,151),pick);
                if (Hot(Square(Seal(i),86),pick) || over) preview=i;
            }
            DrawRoom(preview,false);
            if (preview>=0)
            {
                var color=Banner(preview/2);
                var who=Guild.Order[preview];
                Frame(R(286,12,1028,157),Copper,Ink);
                Portrait(preview,R(296,21,139,139));
                Text(R(458,26,340,44),Guild.Classes[(int)who],30,color,true,-1);
                Text(R(795,32,492,35),Guild.Regions[preview/2]+"    /    "+Themes[preview],18,Gold,false,1);
                Fill(R(459,78,822,1),Edge);
                Text(R(458,83,832,72),Passives[preview],21,Cream,false,-1);
            }
            else
            {
                Frame(R(484,39,632,83),Copper,Ink);
                Text(R(484,39,632,83),"Choose a class",38,Cream,true);
            }
            Frame(R(501,601,610,67),Edge,Ink);
            Text(R(516,604,580,58),"“I need a builder! Who’ll come down the mine?”",22,Cream,true);
            Fill(R(0,692,1600,208),Fade(Ink,.91f));
            Fill(R(0,692,1600,2),Copper);
            NameBar();
            for(int i=0;i<6;i++)
            {
                float size=i==preview ? 84 : 72;
                GUI.color=i==preview || i==chosen ? Color.white : new Color(.67f,.67f,.72f);
                Emblem(Guild.Order[i],Square(Seal(i),size));
                GUI.color=Color.white;
                if (i==chosen)
                {
                    Ring(Seal(i),size/2+4,Cream);
                    Gem(Seal(i)+Vector2.down*(size/2+4),14,Gold);
                }
            }
        }

        void Arrival()
        {
            PrepareCompany();
            GUI.DrawTexture(Full,doorstep);
            float open=Mathf.SmoothStep(0,1,(sceneTime-DoorTime)/.7f);
            float plank=37*(1-open);
            for(int side=0;side<2;side++)
            {
                float x=side==0 ? 656 : 952-4*plank;
                for(int i=0;i<4;i++)
                {
                    float u=x+i*plank;
                    Fill(R(u,298,plank,328),Ink);
                    Fill(R(u,302,plank*.93f,320),RGB(i%2==0 ? 0x57312b : 0x46252a));
                    Fill(R(u,302,plank*.10f,320),RGB(0x985333));
                }
                for(int i=0;i<2;i++)
                {
                    Fill(R(x,346+i*212,4*plank,21),Panel);
                    Fill(R(x,347+i*212,4*plank,3),Edge);
                    for(int j=0;j<4;j++) Fill(R(x+(j+.4f)*plank,354+i*212,plank*.15f,6),Copper);
                }
                Gem(new Vector2(x+(side==0 ? 3.4f : .6f)*plank,464),plank*.52f,Gold);
            }
            float approach=Mathf.Clamp01(sceneTime/DoorTime);
            float through=Mathf.Clamp01((sceneTime-2)/.85f);
            Actor(6,new Vector2(195+502*approach+115*through,801-118*approach-88*through),
                approach<1 || through>0 && through<1 ? Stride(sceneTime) : 1,244-48*approach-57*through,false);
            if (sceneTime>2.48f) Fill(Full,Fade(Ink,Mathf.Clamp01((sceneTime-2.48f)*2)));
            Button(R(1300,805,219,61),"Skip entrance",Primary);
        }

        static readonly string[] Answers={
            "I laid the arch over that shaft. I’ll come.\nWhich part gave way?",
            "My watch can spare me till dawn.\nI’ll hold the passage for you.",
            "I’ve got the old survey here. I’ll come along.\nShow me where you lost the cart.",
            "I’m in. I saw beetle tracks by the pit this morning.\nHow many followed you out?",
            "I’ll come, little lamp. There’s a thread of light\ntrailing from your coat. It leads straight back there.",
            "I’ll go with you. Nobody should have to find\ntheir way home in the dark."
        };

        void Answer()
        {
            PrepareCompany();
            int n=Array.IndexOf(Guild.Order,builder);
            if (line==2)
            {
                GUI.DrawTexture(Full,mine,ScaleMode.ScaleAndCrop);
                Actor(6,new Vector2(1090,410),1,146,true);
                Actor(n,new Vector2(942,385),1,140,true);
                Cell(sheet,3,R(166,433,96,96),true);
                Cell(sheet,3,R(260,374,96,96),true);
            }
            else DrawRoom(n,true);
            bool walking=sceneTime<WalkEnd;
            if (!walking)
            {
                bool speaking=line==0;
                Frame(R(98,595,1404,285),Copper,Ink);
                Portrait(speaking ? n : 6,R(speaking ? 1228 : 118,614,245,245));
                float x=speaking ? 144 : 403;
                Text(R(x,620,800,49),speaking ? CharacterName : "Pell, the miner",32,Gold,true,-1);
                string words=speaking ? Answers[n] : line==1 ?
                    "The cart’s by the old shaft. Beetles everywhere.\nIf I can’t get that glowstone out tonight, the night shift\nwill have to climb back up without lamps." :
                    "There they are! Take my Arrow tower. The crystal inside\nturns it toward the beetles and fires on its own.\nSet it on the trail or the ridge while I dig.";
                Text(R(x,678,1028,108),words,25,Cream,false,-1);
                Button(R(x,796,269,60),line==0 ? "Next" : line==1 ? "To the mine" : "Take the Arrow",Primary,true);
            }
            else Button(R(1216,674,205,61),"Skip walk",Primary,true);
            Button(R(walking ? 1216 : line==0 ? 433 : 692,walking ? 754 : 796,205,walking ? 52 : 60),"Skip story",FinishOpening);
        }
    }
}
