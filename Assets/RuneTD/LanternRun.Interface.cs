using System;
using System.Collections.Generic;
using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        static readonly Color Ink = RGB(0x0c101c), Panel = RGB(0x171e2e), Edge = RGB(0x735438),
            Gold = RGB(0xf4c271), Cream = RGB(0xffedc9), Muted = RGB(0xc6d1dc), Ice = RGB(0x63e7f4),
            Mint = RGB(0x88e3b0), Red = RGB(0xff926c), Copper = RGB(0xbb8747);
        static Color RGB(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        static Color Fade(Color c, float alpha) { c.a = alpha; return c; }
        static Rect R(float x, float y, float w, float h) => new Rect(x, y, w, h);
        static Rect Square(Vector2 p, float size) => R(p.x - size / 2, p.y - size / 2, size, size);
        static Rect In(Rect r, float n) => R(r.x+n, r.y+n, r.width-2*n, r.height-2*n);
        static float Scale => Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
        static Vector2 Offset => new Vector2(Screen.width - 1600 * Scale, Screen.height - 900 * Scale) / 2;
        static readonly Rect Full = R(0,0,1600,900);
        GUIStyle style;
        readonly List<(Rect Area, Action Do)> actions = new List<(Rect, Action)>();
        Vector2 pointer;
        int focus = -1;
        bool modal;

        void ResetFocus() { focus = -1; actions.Clear(); }
        void InvokeAction(Action action)
        {
            ResetFocus();
            speaker.PlayOneShot(click);
            action();
        }

        bool ClickAt(Vector2 position)
        {
            pointer = position;
            for (int i = actions.Count - 1; i >= 0; i--)
                if (actions[i].Area.Contains(position))
                {
                    InvokeAction(actions[i].Do);
                    return true;
                }
            return false;
        }

        bool Hot(Rect rect, Action action)
        {
            if (modal || action == null) return false;
            actions.Add((rect, action));
            return focus < 0 ? rect.Contains(pointer) : focus == actions.Count - 1;
        }

        static void Fill(Rect r, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        static void Frame(Rect r, Color trim, Color inner)
        {
            Fill(r, Ink);
            Fill(In(r, 2), trim);
            Fill(In(r, 4), inner);
            Fill(R(r.x+5,r.y+5,r.width-10,2), Fade(Cream,.11f));
            Fill(R(r.x+5,r.yMax-8,r.width-10,3), Fade(Color.black,.3f));
        }

        // Compose in the same 1600 x 900 space as the controls, including any letterboxing.
        static Matrix4x4 Rotated(Vector2 pivot, float angle) =>
            GUI.matrix * Matrix4x4.TRS(pivot, Quaternion.Euler(0,0,angle),Vector3.one)
            * Matrix4x4.Translate(-pivot);

        static void Gem(Vector2 p, float radius, Color color)
        {
            var old = GUI.matrix;
            GUI.matrix = Rotated(p,45);
            Fill(Square(p,radius), Ink);
            Fill(Square(p,radius-3), color);
            GUI.matrix = old;
        }

        static void Beam(Vector2 a, Vector2 b, float width, Color color)
        {
            var old = GUI.matrix;
            GUI.matrix = Rotated(a,Vector2.SignedAngle(Vector2.right,b-a));
            Fill(R(a.x,a.y-width/2,(b-a).magnitude,width),color);
            GUI.matrix = old;
        }

        void Text(Rect r, string value, int size, Color color, bool heading = false, int align = 0, bool bold = false)
        {
            style.font = heading ? serif : sans;
            style.fontSize = size;
            style.fontStyle = heading || bold ? FontStyle.Bold : FontStyle.Normal;
            style.alignment = align < 0 ? TextAnchor.MiddleLeft : align > 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
            var shadow = r;
            shadow.y += heading ? 3 : 1;
            style.normal.textColor = Fade(Color.black,.85f);
            GUI.Label(shadow,value,style);
            style.normal.textColor = color;
            GUI.Label(r,value,style);
        }

        void Button(Rect r, string label, Action action, bool main = false, int size = 21)
        {
            bool over = Hot(r, action);
            bool enabled = action != null;
            Color trim = !enabled ? RGB(0x343c49) : over ? Cream : main ? Gold : Copper;
            Frame(r,trim, !enabled ? Panel : main ? RGB(over ? 0x9b5225 : 0x76371d) : RGB(over ? 0x344758 : 0x242b3c));
            if (main && enabled && r.width>105)
            {
                Gem(new Vector2(r.x+15,r.center.y),10,trim);
                Gem(new Vector2(r.xMax-15,r.center.y),10,trim);
            }
            Text(r,label,size,enabled ? Cream : Muted, main,0,true);
        }

        static void Cell(Texture texture, int id, Rect rect, bool flip = false)
        {
            float x = (id % 2) * .5f, y = id < 2 ? .5f : 0;
            GUI.DrawTextureWithTexCoords(rect, texture, R(flip ? x+.5f : x,y,flip ? -.5f : .5f,.5f));
        }

        void TowerArt(Role role, Vector2 center, float size, bool lit)
        {
            if (role == Role.Watch)
            {
                center.x += (lit ? .015f : -.02f) * size;
                Cell(sheet, lit ? 1 : 0, Square(center,size));
            }
            else Cell(gear,role == Role.Vanguard ? 0 : 1, Square(center,size*.84f));
        }

        void Portrait(Builder who, Rect r)
        {
            Frame(r,Copper,Ink);
            GUI.DrawTextureWithTexCoords(In(r,4), tavern, who == Builder.Mara
                ? R(.155f,.50f,.15f,.266f) : R(.698f,.494f,.15f,.266f));
        }

        static void Bar(Rect r, float fraction, Color color)
        {
            Fill(r,Ink);
            var inside = In(r,2);
            inside.width *= Mathf.Clamp01(fraction);
            Fill(inside,color);
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || Scale <= 0) return;
            style ??= new GUIStyle { clipping = TextClipping.Clip };
            actions.Clear();
            var old = GUI.matrix;
            Fill(R(0,0,Screen.width,Screen.height),Color.black);
            GUI.matrix = Matrix4x4.TRS(Offset,Quaternion.identity,Vector3.one*Scale);
            modal = paused || talents || transfer != null || (page == Page.Field && run.Phase == Phase.Report);
            if (page == Page.Field) Field();
            else Tavern();
            if (modal)
            {
                modal = false;
                Fill(Full,Fade(Ink,.72f));
                if (talents) Training();
                else if (paused) PauseMenu();
                else if (transfer != null) TransferDialog();
                else if (reviewing) ReviewFight();
                else Report();
            }
            if (!saved) Text(R(0,0,1600,26),"Profile unavailable  •  progress may be temporary",18,Red);
            GUI.matrix = old;
        }

        static void Flourish(int x, int y, int width)
        {
            Fill(R(x-width/2,y,width,2),Copper);
            Gem(new Vector2(x,y),16,Gold);
            Gem(new Vector2(x-24,y),9,Copper);
            Gem(new Vector2(x+24,y),9,Copper);
        }

        void Tavern()
        {
            GUI.DrawTexture(Full,tavern,ScaleMode.ScaleAndCrop);
            if (page == Page.Title)
            {
                Text(R(0,31,1600,44),"T H E",27,Gold,true);
                Text(R(0,58,1600,111),"Lantern Run",84,Cream,true);
                Flourish(800,181,420);
                Button(R(555,809,302,69),"New Game",()=>Show(Page.Builders),true,28);
                Button(R(873,809,172,69),"Quit",Quit,false,23);
            }
            else if (page == Page.Builders)
            {
                Text(R(0,43,1600,80),"Choose a Builder",53,Cream,true);
                Text(R(0,125,1600,42),"Your gear carries over. Tower levels reset each run.",21,Gold);
                BuilderChoice(Builder.Mara,77);
                BuilderChoice(Builder.Oren,1043);
                Button(R(1192,809,327,66),"Practice   •   Threat",()=>EnterMine(true));
                Button(R(446,809,150,66),"Back",Back);
                int points = roster.For(builder).Points;
                Button(R(608,809,232,66),points > 0 ? $"Talents  (+{points})" : "Talents",()=>talents=true);
                Button(R(852,809,302,66),"Enter the Mine",()=>Show(Page.Story),true,24);
            }
            else
            {
                Frame(R(140,631,1320,220),Copper,Ink);
                if (line == 0) GUI.DrawTextureWithTexCoords(R(173,666,144,144),tavern,R(.42f,.19f,.16f,.284f));
                else Cell(sheet,0,R(165,655,164,164));
                Text(R(351,654,830,49),line == 0 ? "Innkeeper" : "Pell, the miner",30,Gold,true,-1);
                Text(R(352,708,880,93),line == 0
                    ? "Pell lost his glowstone in the old mine. If the lamps go out,\nour night shift won't find the way home."
                    : "Beetles! Set the Arrow beside the trail while I dig.\nKeep them away from the cart.",26,Cream,false,-1);
                Button(R(1216,676,205,61),line == 0 ? "Next" : "To Battle",Primary,true);
                Button(R(1216,754,205,52),"Skip",Begin);
            }
        }

        void BuilderChoice(Builder who, int x)
        {
            var m = roster.For(who);
            bool active = who == builder;
            bool hot = Hot(R(x,224,480,547),()=>builder=who);
            Frame(R(x,594,480,177), active ? Gold : hot ? Cream : Edge,active ? RGB(0x252536) : Ink);
            if (active) Gem(new Vector2(x+240,594),23,Ice);
            Text(R(x+22,606,440,49),who == Builder.Mara ? "Mara the Mason" : "Oren the Surveyor",30,active ? Gold : Cream,true,-1);
            Text(R(x+23,661,440,36),who == Builder.Mara ? "Block the first breach each wave." : "All towers gain 0.5 m of reach.",22,Cream,false,-1);
            Text(R(x+24,707,430,31),$"LEVEL {m.Level}      {m.xp%50} / 50 XP",17,Muted,false,-1,true);
            if (active) Text(R(x+24,707,430,31),"SELECTED",16,Ice,false,1,true);
            Bar(R(x+22,741,436,10),m.xp%50/50f,Ice);
        }

        void Training()
        {
            Mastery m = roster.For(builder);
            Frame(R(375,170,850,560),Copper,Ink);
            Portrait(builder,R(420,206,115,115));
            Text(R(565,209,600,60),$"{builder}  ·  Level {m.Level}",37,Cream,true,-1);
            Text(R(567,272,610,39),$"Available points  {m.Points}   /   Earn one every 50 builder XP",20,Gold,false,-1);
            Flourish(800,344,740);
            for (int i = 0; i < 2; i++)
            {
                bool power = i == 0;
                int y = 372 + 118*i;
                Cell(gear, power ? 3 : 2, R(425,y,82,82));
                Text(R(529,y,490,40),power ? $"Forge fire   {m.force}" : $"Apprenticeship   {m.insight}",25,Cream,true,-1);
                Text(R(530,y+39,510,43), power ? "+1 damage on every fourth shot per tower." : "+1 tower XP per damage, block or aid.",20,Muted,false,-1);
                Button(R(1029,y+13,152,60),"Train",m.Points > 0 ? ()=>{m.Train(power); Save();} : null);
            }
            Button(R(674,632,252,62),"Done",Back,true);
        }

        void PauseMenu()
        {
            Frame(R(530,198,540,503),Copper,Ink);
            Text(R(530,238,540,70),"Paused",45,Cream,true);
            Button(R(603,352,394,67),"Resume",Back,true);
            Button(R(603,437,394,61),"Restart Run",Restart);
            Button(R(603,514,394,61),"Change Builder",()=>Show(Page.Builders));
            Text(R(530,607,540,48),run.Drill ? "Practice uses temporary gear." : "Leaving resets tower levels. Your gear stays.",19,Muted);
        }
    }
}
