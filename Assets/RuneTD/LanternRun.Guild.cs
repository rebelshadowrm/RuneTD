using System;
using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        int inspected;
        static Color Banner(int region) => region==0 ? Gold : region==1 ? Ice : RGB(0xdda0ff);

        void OpenTraining()
        {
            talents=true;
            inspected=Guild.Region(builder)*4;
            ResetFocus();
        }

        static Vector2 NodePosition(int node)
        {
            int column=node/4, side=node%4;
            float x=346+454*column+(side==0 ? -150 : side==3 ? 150 : 0);
            return new Vector2(x,side==1 ? 295 : side==2 ? 519 : 407);
        }

        void Training()
        {
            var m=roster.For(builder);
            int start=Guild.Region(builder);
            Frame(R(48,41,1504,816),Copper,Ink);
            Emblem(builder,R(89,72,98,98));
            Text(R(212,73,770,57),$"{Guild.Titles[(int)builder]}    ·    Level {m.Level}",34,Cream,true,-1);
            Text(R(214,127,1200,44),m.discipline!=Discipline.None ?
                Quests.Title(m.discipline)+"    ·    "+Quests.Lesson(m.discipline) :
                $"Start in {Guild.Regions[start]}   ·   Learn a marked gift or follow a connected path.",19,Muted,false,-1);
            Text(R(1035,82,458,77),$"{m.Points} passive point{(m.Points==1 ? "" : "s")}",30,Gold,true,1);
            Flourish(800,189,1404);
            for (int i=0;i<3;i++)
                Text(R(126+454*i,206,440,40),Guild.Regions[i]+(start==i ? "   ·   Start" : ""),22,Banner(i),true);
            for (int i=0;i<Grid.Names.Length;i++)
                for (int j=0;j<i;j++)
                    if (Grid.Linked(i,j))
                    {
                        Beam(NodePosition(i),NodePosition(j),7,Panel);
                        Beam(NodePosition(i),NodePosition(j),3,m.Has((Gift)i) && m.Has((Gift)j) ? Gold : Edge);
                    }
            for(int i=0;i<Grid.Names.Length;i++)
            {
                int node=i;
                Vector2 p=NodePosition(i);
                bool over=Hot(R(p.x-75,p.y-42,150,119),()=>inspected=node);
                bool learned=m.Has((Gift)i), available=Grid.Open(builder,m.passives,i);
                Color trim=learned ? Gold : available ? Banner(i/4) : RGB(0x57647a);
                if (inspected==node || over) Ring(p,47,over ? Cream : Ice);
                Gem(p,58,trim);
                Gem(p,48,learned ? RGB(0x844b20) : Panel);
                if (learned) Gem(p,22,Gold);
                else Text(Square(p,53),available ? "+" : "·",28,trim,true);
                Fill(R(p.x-76,p.y+47,152,32),Ink);
                Text(R(p.x-76,p.y+47,152,32),Grid.Names[i],18,learned || available ? Cream : Muted,false,0,true);
            }
            Frame(R(94,623,1412,185),Edge,Panel);
            Text(R(130,640,810,55),Grid.Names[inspected],29,Gold,true,-1);
            Text(R(130,698,810,40),Grid.Effects[inspected],22,Cream,false,-1);
            bool known=m.Has((Gift)inspected), open=Grid.Open(builder,m.passives,inspected);
            Text(R(130,746,810,37),known ? "Learned for this builder" : !open ? "Learn a connected gift to reach this one." :
                m.Points>0 ? "Costs 1 point. This choice is permanent." : "Gain a builder level to earn another point.",18,Muted,false,-1);
            Button(R(950,680,284,70),known ? "Learned" : "Learn gift",
                open && m.Points>0 ? ()=>{ if (m.Learn(builder,inspected)) Save(); } : null,true,22);
            Button(R(1249,680,218,70),"Done",Back);
        }

        void CloseRescue()
        {
            var m=roster.For(builder);
            if (!m.ClaimRescue(()=>{ Save(); return saved; })) return;
            Show(Page.Builders);
            OpenTraining();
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
            Text(R(371,583,796,48),line==1 ? Guild.Titles[(int)builder] : "Pell, the miner",30,Gold,true,-1);
            string words=line==0 ?
                "This survey stamp was on the King's shell. Fresh cuts, too.\nSomeone laid a trail of glowstone all the way to the hoist." :
                line==1 ? Guild.Replies[(int)builder] :
                line==2 ? "Back in town, we can crack this stone safely. See the\nseed inside? Whole, the stone powers a tower. Give\nthe seam a tap to free what grew inside." :
                "At the contract board, press I for your town stash.\nRight-click Seedstone, then click a glowing item to make\nit magic. Twinshard adds a second modifier.";
            Text(R(371,642,799,111),words,24,Cream,false,-1);
            Text(R(371,772,811,48),line==3 ? "+1 Seedstone     +1 Twinshard     +1 builder level     +1 passive point" :
                "Rescue reward    /    Glowstone and one builder level",21,Ice,false,-1,true);
            if (line==2 || line==3)
            {
                Frame(R(600,254,400,253),Copper,Ink);
                if (line==2)
                {
                    CrystalReward(0,800,"Raw glowstone");
                    Hot(R(625,262,350,231),Primary);
                }
                else
                {
                    CrystalReward(1,706,SupplyKind.Ink.Name());
                    CrystalReward(2,894,SupplyKind.Pin.Name());
                }
            }
            Button(R(1200,658,260,65),line==2 ? "Crack crystal" : line==3 ? "Claim reward" : "Next",Primary,true,21);
            Button(R(1200,738,260,58),line==3 ? "Leave for now" : "Skip and claim",line==3 ? (System.Action)Back : CloseRescue,false,18);
        }
    }
}
