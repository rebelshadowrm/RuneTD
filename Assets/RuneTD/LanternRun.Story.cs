using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        static Page PendingStory(Mastery m,Page fallback) => m.AwaitingPell ? Page.Homecoming :
            m.NeedsTraining ? Page.Ledger : m.NeedsEnding ? Page.Ending : fallback;

        static string StoryLabel(Mastery m) => m.AwaitingPell ? "Speak to Pell" :
            m.NeedsTraining ? "Read the ledger" : m.NeedsEnding ? "Return the cargo" :
            m.rescued ? "Lantern Square" : "Answer Pell";

        void Ledger()
        {
            Frame(R(165,69,1270,766),Copper,Ink);
            Emblem(builder,R(226,118,135,135));
            Text(R(409,104,969,65),"The sunken ledger",41,Gold,true,-1);
            Text(R(411,177,960,90),"Pell found your survey stamp beside every missing cart. The Collector\nforged the orders and hid the glowstone beneath the old counting house.",24,Cream,false,-1);
            Flourish(800,292,1115);
            Text(R(224,342,1128,75),"The counting house",32,Ice,true);
            Text(R(236,430,1100,68),"Return the cargo to awaken your Ascendancy.",24,Cream);
            Button(R(279,588,447,71),"To Lantern Square",()=>{
                Progress.readLedger=true;
                Save();
                if (!saved) { Progress.readLedger=false; return; }
                Show(Page.Campaign);
            },true,22);
            Button(R(1114,727,266,63),"Back",Back);
        }

        void StoryCue(float x,float y,string prompt)
        {
            Gem(new Vector2(x+8,y),12,Gold);
            Text(R(x+25,y-20,268,40),prompt,19,Gold,false,-1);
        }

        void FinishStory()
        {
            if (line==0) { line=1; return; }
            var m=Progress;
            if (!m.ReturnCargo()) return;
            Save();
            if (!saved) { m.returnedCargo=false; return; }
            Show(Page.Campaign);
        }

        void Ending()
        {
            Frame(R(116,524,1368,340),Copper,Ink);
            if (line==0) Cell(sheet,2,R(144,596,193,193));
            else Emblem(builder,R(168,622,150,150));
            Text(R(358,553,860,60),line==0 ? "Pell, the miner" : "The night shift returns",32,Gold,true,-1);
            Text(R(358,629,859,113),line==0 ?
                "Every last cart, right here in his vault. He fed the beetles\nglowstone dust to keep us off the roads. We can light the\nlamps again tonight." :
                "The crew is home. Trails of dust still draw swarms to the old\ncrossings. Pell has marked the worst stretches on your map.\nGo back when you're ready.",24,Cream,false,-1);
            Text(R(358,767,810,55),"Act I    ·    +1 passive point    ·    +2 Ascendancy points    ·    Contracts",20,Ice,false,-1,true);
            StoryCue(1200,779,line==0 ? "Click to continue" : "Click to claim reward");
            Text(R(1225,796,236,38),"Esc to leave",17,Muted,false,-1);
        }
    }
}
