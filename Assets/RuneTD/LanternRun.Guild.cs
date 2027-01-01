using System;
using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        int inspected;
        static Color Banner(int region) => region==0 ? Gold : region==1 ? Ice : RGB(0xdda0ff);

        void Emblem(Builder who,Rect rect)
        {
            if (who==Builder.Mara || who==Builder.Oren) Portrait(who,rect);
            else
            {
                Frame(rect,Banner(Guild.Region(who)),Ink);
                if (who==Builder.Fletch) Cell(sheet,0,In(rect,4));
                else Cell(gear,who==Builder.Warden ? 0 : who==Builder.Hag ? 3 : 1,In(rect,6));
            }
        }

        void BuilderChoice(Builder who,int index)
        {
            int group=index/2, x=60+500*group, y=404+186*(index%2);
            var m=roster.For(who);
            bool active=builder==who;
            var tint=Banner(group);
            if (index%2==0)
            {
                Fill(R(x,351,480,48),Fade(Ink,.90f));
                Text(R(x,350,480,48),Guild.Regions[group],23,tint,true);
                Gem(new Vector2(x+42,375),12,tint);
                Gem(new Vector2(x+438,375),12,tint);
            }
            Rect card=R(x,y,480,174);
            bool over=Hot(card,()=>builder=who);
            Frame(card,active ? tint : over ? Cream : Edge,active ? RGB(0x263044) : Ink);
            Emblem(who,R(x+17,y+20,96,96));
            Text(R(x+130,y+12,337,44),Guild.Titles[(int)who],24,active ? tint : Cream,true,-1);
            Text(R(x+131,y+57,336,58),Guild.Perks[(int)who],18,Muted,false,-1);
            Text(R(x+21,y+119,340,30),$"Lv {m.Level}   ·   {m.xp%50}/50 XP   ·   {m.pack.towers.Count} towers",16,Muted,false,-1);
            if (active || m.discipline!=Discipline.None)
                Text(R(x+312,y+119,146,30),m.discipline==Discipline.None ? "SELECTED" : Quests.Title(m.discipline),16,tint,false,1,true);
            Bar(R(x+18,y+149,444,10),m.xp%50/50f,tint);
        }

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
            if (m.ClaimRescue()) Save();
            Show(Page.Builders);
            OpenTraining();
        }

        void Homecoming()
        {
            Frame(R(140,600,1320,260),Copper,Ink);
            if (line==0) Cell(sheet,2,R(160,647,170,170));
            else Emblem(builder,R(175,660,142,142));
            Text(R(351,624,850,47),line==0 ? "Pell, the miner" : Guild.Titles[(int)builder],30,Gold,true,-1);
            Text(R(352,683,843,90),line==0 ?
                "This survey stamp was on the King's shell. Fresh cuts, too.\nSomeone laid a trail of glowstone all the way to the hoist." :
                Guild.Replies[(int)builder],25,Cream,false,-1);
            Text(R(352,780,830,48),"Rescue reward    •    One builder level and a passive point",20,Ice,false,-1,true);
            Button(R(1200,658,230,65),line==0 ? "Next" : "Claim reward",Primary,true,21);
            Button(R(1200,738,230,58),"Skip and claim",CloseRescue,false,18);
        }
    }
}
