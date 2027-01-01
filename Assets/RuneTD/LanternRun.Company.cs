using System;
using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        // Coordinates in the 1672 x 941 painting. The same silhouettes highlight
        // the people and resolve clicks where sleeves and shoulders overlap.
        static readonly int[][] Outlines={
            new[]{0,445,13,399,40,366,70,362,90,325,91,274,110,254,153,224,183,220,218,248,238,279,235,332,251,362,280,473,267,526,231,538,229,574,173,589,0,542},
            new[]{251,364,271,314,323,300,337,290,349,222,387,190,427,192,465,216,476,270,498,295,497,324,526,300,544,304,582,348,549,445,555,533,529,579,294,579,279,470},
            new[]{549,452,566,389,587,366,630,349,631,326,589,309,578,272,599,231,636,208,683,211,715,244,710,319,751,331,747,347,801,361,825,399,844,554,836,580,569,578},
            new[]{837,338,889,245,908,225,972,239,1020,296,1051,351,1037,377,1071,399,1095,538,1071,579,861,579,844,514,831,396,850,371},
            new[]{1091,560,1106,443,1099,391,1124,375,1112,343,1175,282,1192,249,1247,213,1287,221,1358,304,1345,381,1377,382,1396,482,1382,579,1100,580},
            new[]{1392,462,1408,392,1438,356,1492,337,1488,310,1461,284,1463,249,1480,222,1522,211,1553,228,1574,295,1560,335,1611,350,1672,385,1672,580,1425,580}
        };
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

        Texture2D company;
        readonly Texture2D[] portraits=new Texture2D[6], highlights=new Texture2D[6];
        readonly Rect[] places=new Rect[6];

        static bool Inside(int[] vertices,float x,float y)
        {
            bool inside=false;
            for(int i=0,j=vertices.Length-2;i<vertices.Length;j=i,i+=2)
            {
                int a=vertices[i+1],b=vertices[j+1];
                if ((a>y)!=(b>y) && x<vertices[i]+(vertices[j]-vertices[i])*(y-a)/(b-a)) inside=!inside;
            }
            return inside;
        }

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
                var v=Outlines[n];
                int left=1672,right=0,top=941,bottom=0;
                for(int i=0;i<v.Length;i+=2)
                {
                    left=Math.Min(left,v[i]); right=Math.Max(right,v[i]);
                    top=Math.Min(top,v[i+1]); bottom=Math.Max(bottom,v[i+1]);
                }
                int w=right-left,h=bottom-top;
                places[n]=R(left*1600f/1672,top*900f/941,w*1600f/1672,h*900f/941);
                var art=new Color32[w*h];
                for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                    if (Inside(v,left+x,top+y)) art[(h-y-1)*w+x]=Sample(left+x,top+y);
                highlights[n]=SpritePixels(w,h,art);
            }
        }

        void OnDestroy()
        {
            foreach(var image in portraits) if (image) Destroy(image);
            foreach(var image in highlights) if (image) Destroy(image);
        }

        void Emblem(Builder who,Rect rect)
        {
            PrepareCompany();
            int n=Array.IndexOf(Guild.Order,who);
            GUI.DrawTexture(rect,portraits[n]);
            Ring(rect.center,rect.width/2,Banner(n/2));
        }

        static Vector2 Seal(int i) => new Vector2(550+100*i,752);

        void CompanyChoice()
        {
            PrepareCompany();
            GUI.DrawTexture(Full,company);
            Fill(Full,Fade(Ink,.51f));
            int chosen=Array.IndexOf(Guild.Order,builder), preview=chosen;
            for(int i=0;i<6;i++)
            {
                int n=i;
                if (Hot(Square(Seal(i),86),()=>builder=Guild.Order[n])) preview=i;
                if (!modal && focus<0 && Inside(Outlines[i],pointer.x*1672/1600,pointer.y*941/900)) preview=i;
            }
            var color=Banner(preview/2);
            GUI.DrawTexture(places[preview],highlights[preview]);
            var path=Outlines[preview];
            Vector2 Vertex(int i) => new Vector2(path[i]*1600f/1672,path[i+1]*900f/941);
            for(int i=0;i<path.Length;i+=2)
                Beam(Vertex(i),Vertex((i+2)%path.Length),2,Fade(color,.82f));
            Fill(R(0,0,1600,115),Fade(Ink,.58f));
            Text(R(0,14,1600,76),"Choose a Builder",49,Cream,true);
            Flourish(800,100,372);
            Frame(R(278,559,1044,137),Copper,Ink);
            var who=Guild.Order[preview];
            Text(R(307,569,530,44),Guild.Titles[(int)who],29,color,true,-1);
            Text(R(838,576,454,35),Guild.Regions[preview/2]+"    /    "+Themes[preview],18,Gold,false,1);
            Text(R(303,612,994,71),Passives[preview],21,Cream);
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
    }
}
