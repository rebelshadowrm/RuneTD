using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        const int Rows=6;
        int listPage;
        string pendingDelete,lastRow,draftName="";
        bool chosenClass;
        float lastClick,pickedAt;
        Keyboard typing;

        void BindKeyboard(Keyboard device)
        {
            if (device==typing) return;
            if (typing!=null) typing.onTextInput-=TypeName;
            typing=device;
            if (typing!=null) typing.onTextInput+=TypeName;
        }

        void TypeName(char c)
        {
            if (page!=Page.Creation || draftName.Length>=18 || !Characters.Letter(c)) return;
            draftName+=c;
            focus=-1;
        }

        void SelectClass(int index)
        {
            builder=Guild.Order[index];
            chosenClass=true;
            pickedAt=Time.unscaledTime;
        }

        void PlayCharacter()
        {
            if (roster.Current==null || roster.entries.IndexOf(roster.Current)/Rows!=listPage) return;
            builder=roster.Current.role;
            Save();
            if (saved) Show(PendingStory(Progress,Progress.rescued ? Page.Campaign : Page.Story));
        }

        void CreateCharacter()
        {
            if (chosenClass && roster.Create(draftName,builder,SaveTrade)) Show(Page.Story);
        }

        void NameBar()
        {
            Button(R(66,811,206,62),"‹   Back",Back);
            string error=roster.Problem(draftName);
            Text(R(305,812,237,58),chosenClass ? Guild.Classes[(int)builder] : "Standard",24,Gold,true);
            Frame(R(553,810,475,63),chosenClass ? Copper : Edge,Ink);
            Text(R(570,812,442,58),draftName.Length==0 ? "Type a character name" :
                draftName+(Time.unscaledTime%1<.6f ? "|" : ""),23,draftName.Length==0 ? Muted : Cream,false,-1);
            if (error!=null && draftName.Length!=0) Text(R(410,873,800,26),error,16,Red);
            Button(R(1051,811,459,62),"Create character",chosenClass && error==null ? CreateCharacter : null,true);
        }

        void PickRow(Character c)
        {
            bool play=lastRow==c.id && Time.unscaledTime-lastClick<=.42f;
            roster.selected=lastRow=c.id;
            lastClick=Time.unscaledTime;
            if (play) PlayCharacter();
        }

        void Backdrop()
        {
            PrepareCompany();
            GUI.DrawTexture(Full,room,ScaleMode.ScaleAndCrop);
            foreach (var who in Guild.Order)
            {
                int i=Array.IndexOf(Guild.Order,who);
                Actor(i,Seats[i]+new Vector2(0,109),0,134,i>=3);
            }
            Fill(Full,Fade(Ink,.24f));
        }

        void Standard()
        {
            Backdrop();
            Fill(Full,Fade(Ink,.44f));
            Frame(R(496,174,608,552),Copper,Ink);
            Text(R(510,201,580,57),"Choose a league",36,Cream,true);
            Flourish(800,281,470);
            Inclusion(1,R(729,309,142,142));
            Text(R(513,462,574,61),"Standard",42,Gold,true);
            Text(R(513,532,574,46),"Local campaign   ·   Permanent characters",21,Muted);
            Button(R(539,616,185,67),"Back",Back);
            Button(R(742,616,316,67),"Choose class   ›",Primary,true);
        }

        void CharacterList()
        {
            Backdrop();
            Frame(R(1014,24,560,852),Copper,Ink);
            Text(R(1030,49,530,58),"Characters",40,Cream,true);
            Text(R(1030,109,530,36),"S T A N D A R D",17,Gold);
            Flourish(1294,161,470);
            var current=roster.Current;
            if (pendingDelete!=null && current!=null)
            {
                Emblem(current.role,R(1224,238,140,140));
                Text(R(1035,403,517,50),"Delete "+current.name+"?",27,Red,true);
                Text(R(1035,469,517,110),"All progress, towers and stored items for\nthis character will be lost.",21,Cream);
                Button(R(1060,639,216,64),"Cancel",Back);
                Button(R(1295,639,223,64),"Delete",()=>{
                    if (roster.Delete(pendingDelete,SaveTrade)) Show(Page.List);
                });
                return;
            }
            Button(R(41,793,224,65),"‹   Title",Back);
            if (current==null)
            {
                Inclusion(0,R(1227,296,134,134));
                Text(R(1040,448,506,60),"Your first character",28,Gold,true);
                Text(R(1040,509,506,75),"Choose a class in the tavern\nand give your character a name.",21,Muted);
            }
            for (int i=0;i<Rows && i+Rows*listPage<roster.entries.Count;i++)
            {
                var c=roster.entries[i+Rows*listPage];
                var box=R(1036,185+i*89,516,84);
                bool over=Hot(box,()=>PickRow(c));
                bool on=current==c;
                Frame(box,over ? Cream : on ? Gold : Edge,on ? RGB(0x39271e) : Panel);
                Emblem(c.role,R(box.x+15,box.y+11,62,62));
                Text(R(box.x+97,box.y+5,400,40),c.name,24,on ? Gold : Cream,true,-1);
                Text(R(box.x+97,box.y+43,406,32),$"Level {c.progress.Level}    ·    {Guild.Classes[(int)c.role]}",19,Muted,false,-1);
            }
            if (roster.entries.Count>Rows)
            {
                Button(R(1054,725,74,41),"‹",listPage>0 ? ()=>listPage-- : null);
                Text(R(1131,723,326,45),$"{listPage+1}   /   {(roster.entries.Count+Rows-1)/Rows}",20,Muted);
                Button(R(1460,725,74,41),"›",(listPage+1)*Rows<roster.entries.Count ? ()=>listPage++ : null);
            }
            bool ready=current!=null && roster.entries.IndexOf(current)/Rows==listPage;
            Button(R(1037,789,163,62),"Create",()=>Show(Page.League),current==null,21);
            Button(R(1212,789,148,62),"Delete",ready ? ()=>{lastRow=null; pendingDelete=current.id;} : null,false,21);
            Button(R(1372,789,177,62),"Play",ready ? PlayCharacter : null,true,23);
        }
    }
}
