using UnityEngine;
using Job = RuneTD.Mastery.Job;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        Contract? mapQuest;
        static string QuestTitle(int q) => q==1 ? "Teeth in the gears" : q==2 ? "The smith’s sample" : "The missing cargo";
        Job State(int q) => q==1 ? Progress.hunt : q==2 ? Progress.salvage :
            Progress.returnedCargo ? Job.Paid : Job.Accepted;
        Contract QuestSite(int q)
        {
            if (q==1) return Contract.Hoist;
            if (q==2) return Contract.Foundry;
            for(int i=1;i<pins.Length;i++) if (!Progress.Cleared((Contract)i)) return (Contract)i;
            return Contract.Vault;
        }

        string QuestDetail(int q)
        {
            if (State(q)==Job.Paid) return "Completed";
            if (State(q)==Job.Ready) return q==1 ? "Return to Pell" : "Return to Bran";
            if (q==1) return $"Iron rats at East Hoist   ·   {Progress.rats} / {Mastery.RatGoal}";
            if (q==2) return "Recover slag at Ash Foundry";
            var goal=QuestSite(0);
            return goal==Contract.Sluice && !Progress.Cleared(Contract.Foundry) ?
                "Lower Sluice or Ash Foundry" : "Reach "+Survey.Names[(int)goal];
        }

        int Tracked => Progress.trackedQuest>=0 && Progress.trackedQuest<=2 &&
            State(Progress.trackedQuest)==Job.Paid && !Progress.returnedCargo ? 0 : Progress.trackedQuest;

        void Track(int q)
        {
            int old=Progress.trackedQuest;
            Progress.trackedQuest=Tracked==q ? -1 : q;
            if (!SaveTrade()) Progress.trackedQuest=old;
        }

        void Tracker()
        {
            int q=Tracked;
            if (q<0 || q>2 || State(q)==Job.Paid) return;
            var rect=R(1155,24,421,105);
            bool hot=Hot(rect,()=>hub=Hub.Jobs);
            Frame(rect,hot ? Cream : Copper,Fade(Ink,.93f));
            Gem(new Vector2(1185,56),12,Gold);
            Text(R(1210,32,354,45),QuestTitle(q),22,Gold,true,-1);
            Text(R(1180,76,388,38),QuestDetail(q),18,Cream,false,-1);
        }

        void Notices()
        {
            Frame(R(243,54,1114,718),Copper,Ink);
            Text(R(250,74,1100,67),"Quest journal",38,Cream,true);
            for(int i=0;i<3;i++)
            {
                int q=i;
                int y=164+194*i;
                var job=State(q);
                bool on=Tracked==q && job!=Job.Paid;
                bool speak=job==Job.Unclaimed || job==Job.Ready;
                Frame(R(285,y,1030,175),on ? Gold : Edge,Panel);
                Monster(Habitat.For(QuestSite(q)),0,R(300,y+30,110,110));
                Text(R(426,y+10,550,50),QuestTitle(q),26,Cream,true,-1);
                Text(R(426,y+65,558,43),QuestDetail(q),20,Ice,false,-1);
                Text(R(426,y+114,550,42),q==1 ? "Pell   ·   1 raw glowstone" : q==2 ? "Bran   ·   50 builder XP" :
                    "Pell   ·   Glowstone Valley",18,Gold,false,-1);
                if (job==Job.Paid) continue;
                if (speak)
                    Button(R(1017,y+55,259,60),q==1 ? "Talk to Pell" : "Talk to Bran",Progress.ticket.Active ? null :
                        ()=>Talk(q==1 ? Merchant.Cutter : Merchant.Smith),true,19);
                else
                {
                    Button(R(1017,y+24,259,57),on ? "Stop tracking" : "Track",()=>Track(q),on,19);
                    Button(R(1017,y+94,259,57),"Show on map",()=>{
                        OpenMap();
                        destination=QuestSite(q);
                        mapQuest=destination;
                    },false,19);
                }
            }
        }
    }
}
