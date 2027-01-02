using UnityEngine;
using Job = RuneTD.Mastery.Job;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        static readonly string[] stalls={"Pell   ·   Glowstone","Bran   ·   Towers","Lysa   ·   Runes","Pip   ·   Gambler"};
        Merchant merchant;
        int chosenLot, quotedLevel;
        readonly Gear[] lots=new Gear[12];

        int Avatar(int sprite,Merchant who) => Guild.Order.Length>sprite && Guild.Order[sprite]==builder ?
            who==Merchant.Smith ? 1 : 2 : sprite;

        void Trader(Merchant who,int sprite,int x,int y,bool alert=false)
        {
            bool locked=Progress.ticket.Active;
            var reach=R(x-112,y-158,224,200);
            bool hot=Hot(reach,locked ? null : ()=>Talk(who));
            if (alert && !locked) hot|=Hot(R(x-24,y-201,48,54),()=>Talk(who));
            Actor(Avatar(sprite,who),new Vector2(x,y-5),1,139,x>800,hot);
            var color=locked ? Muted : hot ? Cream : alert ? Gold : Ice;
            var plate=R(x-112,y,224,42);
            Frame(plate,hot ? Cream : alert ? Gold : Edge,hot ? RGB(0x70371a) : Fade(Ink,.94f));
            Text(plate,stalls[(int)who],18,color,true);
            if (alert && !locked) Text(R(x-24,y-201,48,54),"!",39,Gold,true);
        }

        void Talk(Merchant who)
        {
            if (Progress.ticket.Active) return;
            Visit(View.Vendor);
            merchant=who;
            leftFront=true;
            RefreshLots();
        }

        void RefreshLots()
        {
            chosenLot=-1;
            quotedLevel=Progress.Level;
            if (merchant!=Merchant.Cutter)
                for(int i=0;i<12;i++) lots[i]=Progress.Offer(roster.selected,i);
        }

        void Deal()
        {
            if (centerpiece!=null)
            {
                tradeNote=Progress.Sell(builder,centerpiece,SaveTrade);
                if (tradeNote==null) centerpiece=null;
            }
            else if (chosenLot>=0)
            {
                tradeNote=Progress.Buy(roster.selected,chosenLot,SaveTrade);
                if (tradeNote==null)
                {
                    tradeNote="Received "+ItemName(lots[chosenLot])+".";
                    chosenLot=-1;
                }
            }
        }

        void Shop()
        {
            var m=Progress;
            if (quotedLevel!=m.Level) RefreshLots();
            bool pell=merchant==Merchant.Cutter;
            bool smith=merchant==Merchant.Smith;
            bool mystery=merchant==Merchant.Gambler;
            int avatar=pell ? 6 : smith ? 0 : mystery ? 3 : 4;
            Actor(Avatar(avatar,merchant),new Vector2(117,240),1,116,false);
            var job=pell ? m.hunt : m.salvage;
            string speech=pell ? job==Job.Ready ? "The gears are turning again!" : "Two shards in every stone.\nOne for each side of the seam." :
                smith ? "Bring me a slag sample\nfrom the Ash Foundry." :
                mystery ? "One sealed lot of each kind.\nYou keep what’s inside." :
                "Fresh inscriptions. I’ll buy\nyour old gear, too.";
            if (smith && job==Job.Paid) speech="The new steel holds.\nCome see what I’ve forged.";
            Text(R(184,126,336,74),speech,18,Cream,false,-1);
            Text(R(184,200,315,38),pell ? "Raw glowstone   ×"+m.crystals : m.Coins+" gold",21,Gold,true,-1);
            if ((pell || smith) && job!=Job.Paid)
            {
                int q=pell ? 1 : 2;
                string label=job==Job.Ready ? "Claim reward" : job==Job.Accepted ? QuestDetail(q) : "Accept   ·   "+QuestTitle(q);
                Button(R(58,253,452,55),label,job==Job.Accepted ? null : ()=>{
                    tradeNote=Progress.TakeJob(pell,SaveTrade) ? null : "Quest could not be saved.";
                },true,18);
            }
            if (pell)
            {
                if (job!=Job.Paid) Text(R(52,322,465,38),"15 Iron rats at East Hoist   ·   1 glowstone",17,Gold);
                Flourish(284,392,390);
                Inclusion(1,R(155,430,96,96));
                Inclusion(2,R(319,430,96,96));
                Text(R(53,540,464,42),"Seedstone    +    Twinshard",22,Ice,true);
                Button(R(65,650,440,66),"Crack glowstone",m.crystals<=0 ? null : ()=>{
                    tradeNote=Progress.Crack(SaveTrade) ? "Seedstone and Twinshard recovered." : "Check bag space and save access.";
                },true);
                return;
            }
            int start=smith ? 0 : mystery ? 10 : 5;
            for(int i=0;i<(mystery ? 2 : 5);i++)
            {
                int slot=start+i;
                int y=324+62*i;
                var item=lots[slot];
                var rect=R(57,y,454,57);
                bool gone=m.Sold(slot);
                bool hot=Hot(rect,gone ? null : ()=>{ centerpiece=null; chosenLot=slot; tradeNote=null; });
                Frame(rect,hot ? Cream : chosenLot==slot && centerpiece==null ? Gold : Edge,Ink);
                if (mystery) Text(R(61,y,55,56),"?",28,Gold,true);
                else if (item is TowerItem t) Art(t,new Vector2(90,y+28),49);
                else Cell(gear,3,R(65,y+5,46,46));
                string name=mystery ? slot==10 ? "Sealed tower" : "Sealed rune" : ItemName(item);
                Text(R(127,y,249,56),name,19,gone ? Muted : mystery ? Cream : GradeColor(item),true,-1);
                Text(R(378,y,113,56),gone ? "Sold" : Mastery.Cost(slot,item)+" gold",18,gone ? Muted : Gold,false,1);
                if (!mystery && !gone) Hover(rect,item,run.Pack);
            }
            bool selling=centerpiece!=null;
            string action=selling ? "Sell "+ItemName(centerpiece)+"   ·   "+Mastery.Resale(centerpiece)+" gold" :
                chosenLot<0 ? "Buy" : (mystery ? "Gamble" : "Buy")+"   ·   "+Mastery.Cost(chosenLot,lots[chosenLot])+" gold";
            Button(R(58,666,452,66),action,selling || chosenLot>=0 ? Deal : null,true,20);
        }
    }
}
