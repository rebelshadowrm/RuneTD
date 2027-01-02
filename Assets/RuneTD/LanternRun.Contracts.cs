using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Job = RuneTD.Mastery.Job;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        enum Hub { Square, Map, Jobs, Options, Console }
        Hub hub;
        Texture2D squareArt,valley;
        Contract destination;
        string command="";
        static readonly Vector2[] pins={
            new(148,459), new(381,509), new(545,709), new(596,319), new(788,487), new(992,530)
        };
        static readonly string[] objectives={
            "Protect the cart while Pell\nrecovers the lost glowstone.",
            "Guard the hoist while Pell\nrepairs the brake line.",
            "Hold the gate while Pell\ndrains the lock.",
            "Guard the smith while she\ncasts a sluice key.",
            "Use the key at the drained lock.\nCover Pell as he dives for proof.",
            "Face the Collector and\nreclaim the missing cargo."
        };
        static readonly string[] conditions={
            "Physical hits • Boss on wave 10","Vanguard after wave 1 • Fire from wave 3",
            "Chime, Arrow and a Mod rune","Crafting supplies and a rare Arrow",
            "Surges speed up enemies","Eclipses reduce ridge range"
        };

        void OpenMap()
        {
            hub=Hub.Map;
            destination=Contract.Rescue;
            for (int i=1;i<pins.Length;i++)
                if (Progress.CanEnter((Contract)i) && !Progress.Cleared((Contract)i)) { destination=(Contract)i; break; }
            ResetFocus();
        }

        void Landmark(int x,int y,int w,int h,string name,Action visit,bool highlight=false)
        {
            bool hot=Hot(R(x-w/2,y-h,w,h+48),visit);
            Frame(R(x-w/2,y,w,48),hot ? Cream : highlight ? Gold : Copper,hot ? RGB(0x70371a) : Fade(Ink,.94f));
            Text(R(x-w/2,y,w,48),name,20,visit==null ? Muted : highlight ? Gold : Cream,true);
        }

        void Contracts()
        {
            if (!squareArt) squareArt=Resources.Load<Texture2D>("Square");
            GUI.DrawTexture(Full,squareArt);
            var m=Progress;
            PrepareCompany();
            Actor(Array.IndexOf(Guild.Order,builder),new Vector2(796,660),1,174,false);
            if (hub!=Hub.Square)
            {
                Fill(Full,Fade(Ink,.74f));
                if (hub==Hub.Map) World();
                if (hub==Hub.Jobs) Notices();
                if (hub==Hub.Options)
                {
                    Frame(R(546,184,508,529),Copper,Ink);
                    Text(R(556,212,488,66),"Settings",37,Cream,true);
                    Button(R(596,310,408,62),speaker.mute ? "Sound effects   ·   Off" : "Sound effects   ·   On",()=>speaker.mute=!speaker.mute);
                    Button(R(596,393,408,62),"Exit to character select",()=>Show(Page.List));
                    Button(R(596,476,408,62),"Exit to desktop",Quit);
                    Button(R(596,594,408,62),"Back to town",Back,true);
                }
                if (hub==Hub.Console)
                {
                    Frame(R(60,70,1480,150),Edge,Ink);
                    Text(R(90,85,1350,45),"Commands     /     threat     ·     map     ·     town",19,Gold,false,-1);
                    Text(R(90,144,1350,45),"> "+command+"_",23,Cream,false,-1);
                }
                return;
            }
            Frame(R(578,24,444,74),Copper,Fade(Ink,.9f));
            Text(R(578,24,444,74),"Lantern Square",35,Cream,true);
            Landmark(220,589,263,198,m.ticket.Active ? "Stash locked" : "Stash",
                m.ticket.Active ? null : ()=>Visit(),m.crystals>0);
            bool ready=m.hunt==Job.Ready || m.salvage==Job.Ready;
            Landmark(561,548,237,263,ready ? "Turn in quest" : "Quest board",()=>hub=Hub.Jobs,ready);
            Landmark(1058,649,264,247,"World map   [ M ]",OpenMap,true);
            if (m.ExpeditionsUnlocked) Landmark(1390,548,257,347,m.ticket.Active ? "Resume contract" : "Contracts",OpenSurveys,true);
            if (m.crystals>0 && !m.ticket.Active)
                Landmark(236,710,268,40,"Crack glowstone   ×"+m.crystals,()=>Progress.Crack(SaveTrade),true);
        }

        enum Desk { Stash, Inventory, Character, Passives, Journal, Map, Settings }
        Desk? CurrentDesk => talents ? Desk.Passives : page==Page.Town ?
            view==View.Stash ? Desk.Stash : view==View.Sheet ? Desk.Character : Desk.Inventory :
            hub==Hub.Map ? Desk.Map : hub==Hub.Jobs ? Desk.Journal : hub==Hub.Options ? Desk.Settings : (Desk?)null;

        void Navigate(Desk next)
        {
            bool close=CurrentDesk==next;
            Show(Page.Campaign);
            if (close) return;
            switch(next)
            {
                case Desk.Stash: Visit(); break;
                case Desk.Inventory: Visit(View.Bag); break;
                case Desk.Character: Visit(View.Sheet); break;
                case Desk.Passives: OpenTraining(); break;
                case Desk.Journal: hub=Hub.Jobs; break;
                case Desk.Map: OpenMap(); break;
                case Desk.Settings: hub=Hub.Options; break;
            }
        }

        void Dock()
        {
            if (page!=Page.Town && page!=Page.Campaign || hub==Hub.Console) return;
            Fill(R(0,820,1600,80),Fade(Ink,.96f));
            Fill(R(0,820,1600,2),Copper);
            for(int i=0;i<7;i++)
            {
                var desk=(Desk)i;
                bool on=CurrentDesk==desk;
                bool locked=Progress.ticket.Active && i<3;
                string label=desk==Desk.Passives && Progress.Points>0 ? "Passives   +"+Progress.Points : desk.ToString();
                var rect=R(23+223*i,832,217,56);
                Button(rect,label,locked ? null : ()=>Navigate(desk),on,19);
                if (on) Fill(R(rect.x+10,rect.yMax-5,rect.width-20,2),Gold);
            }
        }

        void Notices()
        {
            var m=Progress;
            Frame(R(243,74,1114,746),Copper,Ink);
            Text(R(250,97,1100,67),"Guild notices",38,Cream,true);
            Text(R(250,175,1100,49),m.ExpeditionsUnlocked ? "The cargo is safe. The arch is open for contracts." :
                m.HasLedger ? "The ledger names the Collector. Recover the cargo at the Sealed Vault." :
                m.CanEnter(Contract.Spillway) ? "Meet Pell at Jade Spillway to recover the ledger." :
                m.Cleared(Contract.Hoist) ? "Drain the Lower Sluice and forge a key at Ash Foundry, in either order." :
                "Follow the cart stamp to East Hoist, then investigate both leads.",22,Gold);
            for(int i=0;i<2;i++)
            {
                bool iron=i==0;
                int y=249+215*i;
                var job=iron ? m.hunt : m.salvage;
                Frame(R(295,y,1010,194),job==Job.Ready ? Gold : Edge,Panel);
                Monster(Habitat.For(iron ? Contract.Hoist : Contract.Foundry),0,R(314,y+44,110,110));
                Text(R(448,y+15,548,50),iron ? "Teeth in the gears" : "The smith’s sample",26,Cream,true,-1);
                Text(R(448,y+72,560,43),iron ? $"Kill Iron rats at East Hoist   ·   {m.rats} / {Mastery.RatGoal}" :
                    job>=Job.Ready ? "Slag sample recovered" : "Clear Ash Foundry to recover a slag sample.",20,Ice,false,-1);
                Text(R(448,y+124,548,42),iron ? "Reward   ·   1 raw glowstone" : "Reward   ·   50 builder XP",19,Gold,false,-1);
                Button(R(1024,y+64,245,65),job==Job.Paid ? "Completed" : job==Job.Accepted ? "In progress" :
                    job==Job.Ready ? "Claim reward" : "Accept quest",
                    m.ticket.Active || job==Job.Paid || job==Job.Accepted ? null : ()=>m.TakeJob(iron,SaveTrade),true,19);
            }
            Button(R(345,713,395,64),"Back to town",Back);
            Button(R(860,713,395,64),"World map",OpenMap,true);
        }

        void World()
        {
            var m=Progress;
            if (!valley) valley=Resources.Load<Texture2D>("Valley");
            Frame(R(30,103,1046,700),Copper,Ink);
            GUI.DrawTexture(R(33,106,1040,694),valley);
            Frame(R(35,30,344,58),Gold,Panel);
            Text(R(35,30,344,58),"Act I    ·    Glowstone Valley",20,Gold,true);
            Button(R(392,30,207,58),"Act II",null);
            Button(R(612,30,207,58),"Act III",null);
            Button(R(1260,30,303,58),"Back to town",Back);
            void Road(int a,int b)
            {
                Vector2 p=pins[a],q=pins[b];
                for(float d=14;d<Vector2.Distance(p,q)-12;d+=17)
                {
                    var pt=p+(q-p).normalized*d;
                    Disc(pt,5,Ink);
                    Disc(pt,3,m.Cleared((Contract)a) ? Gold : Muted);
                }
            }
            Road(0,1); Road(1,2); Road(1,3); Road(2,4); Road(3,4); Road(4,5);
            var preview=destination;
            for(int i=0;i<pins.Length;i++)
            {
                var id=(Contract)i;
                var p=pins[i];
                float x=Mathf.Clamp(p.x-99,41,866);
                bool hot=Hot(R(x,p.y-112,198,172),()=>destination=id);
                if (hot) preview=id;
                Color c=hot || destination==id ? Cream : m.Cleared(id) ? Mint : m.CanEnter(id) ? Gold : Muted;
                Disc(p,16,Ink);
                Gem(p,hot || destination==id ? 21 : 16,c);
                Frame(R(x,p.y+19,198,42),c,destination==id ? RGB(0x733818) : Ink);
                Text(R(x,p.y+19,198,42),Survey.Names[i],18,c,true);
            }
            var pool=Habitat.For(preview);
            bool locked=!m.CanEnter(preview) || m.ticket.Active;
            Frame(R(1090,103,476,700),Copper,Ink);
            Text(R(1100,129,454,61),Survey.Names[(int)preview],33,Cream,true);
            Text(R(1100,192,454,40),locked ? "Locked" : m.Cleared(preview) ? "Cleared" : "Open",20,locked ? Muted : Mint);
            Text(R(1100,245,454,88),objectives[(int)preview],22,Cream);
            Monster(pool,0,R(1201,343,116,116));
            Monster(pool,1,R(1332,343,116,116));
            Text(R(1095,471,466,45),pool.Summary,17,Mint);
            Text(R(1095,520,466,41),conditions[(int)preview],18,Gold);
            Text(R(1095,568,466,43),preview==Contract.Hoist && m.hunt==Job.Accepted ? $"Iron rats   {m.rats} / {Mastery.RatGoal}" :
                preview==Contract.Foundry && m.salvage==Job.Accepted ? "Quest   ·   Retrieve slag sample" :
                preview==Contract.Rescue ? "10 waves   ·   Unlimited retries" : "10 waves   ·   Bosses on 5 and 10",18,Ice);
            string gate=m.ticket.Active ? "Finish the active contract first" : preview==Contract.Vault ? "Clear Jade Spillway" : preview==Contract.Spillway ? "Clear the Sluice and Foundry" : "Clear East Hoist";
            int paid=m.Progress(preview)?.paid ?? 0;
            Text(R(1100,621,455,43),locked ? gate : paid>0 ? $"Restart at 1   ·   Rewards resume at {paid+1}" :
                preview!=destination ? "Click the landmark to select" : "Ready to travel",18,Muted);
            Button(R(1124,695,407,70),locked ? "Locked" : m.Cleared(preview) ? "Revisit" : "Travel",
                locked || preview!=destination ? null : ()=>{if(destination==Contract.Rescue) Show(Page.Story); else EnterMine(false,destination);},true,23);
        }

        void ExecuteCommand()
        {
            string value=command.Trim().ToLowerInvariant();
            command="";
            ResetFocus();
            if (value=="threat" && !Progress.ticket.Active) EnterMine(true);
            else if (value=="map") OpenMap();
            else if (value=="town") hub=Hub.Square;
        }

        bool TownKeys(Keyboard kb)
        {
            if (page!=Page.Campaign && page!=Page.Town) return false;
            if (hub==Hub.Console)
            {
                if (kb.enterKey.wasPressedThisFrame) ExecuteCommand();
                else if (kb.backspaceKey.wasPressedThisFrame && command.Length>0) command=command.Substring(0,command.Length-1);
                else if (kb.backquoteKey.wasPressedThisFrame) Back();
                return true;
            }
            if (kb.iKey.wasPressedThisFrame) Navigate(Desk.Inventory);
            else if (kb.cKey.wasPressedThisFrame) Navigate(Desk.Character);
            else if (kb.mKey.wasPressedThisFrame) Navigate(Desk.Map);
            else if (kb.pKey.wasPressedThisFrame) Navigate(Desk.Passives);
            else if (kb.qKey.wasPressedThisFrame) Navigate(Desk.Journal);
            else if (kb.backquoteKey.wasPressedThisFrame) { Show(Page.Campaign); hub=Hub.Console; command=""; }
            else return false;
            ResetFocus();
            return true;
        }
    }
}
