using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        int chapter;
        Texture2D spillwayArt,vaultArt;
        void Contracts()
        {
            Text(R(0,52,1600,92),"Pell’s contracts",53,Cream,true);
            var m=roster.For(builder);
            Text(R(0,147,1600,45),$"{builder}   ·   Level {m.Level}    ·    {m.xp%50}/50 XP    ·    {m.pack.towers.Count} towers in inventory",22,Gold);
            if (chapter==0)
            {
                ContractCard(Contract.Rescue,44,"Glowstone Mine","I   ·   Rescue",
                    "Keep the beetles away from the cart\nwhile Pell recovers the lost glowstone.",
                    "Replay for gear   ·   First level claimed","From the west   ·   Boss on wave 10");
                ContractCard(Contract.Hoist,556,"East Hoist","II   ·   Follow the stamp",
                    "Someone cut the brake line. Guard the\nhoist while Pell gets the cage moving.",
                    "Vanguard after wave 1   ·   Haste by wave 3","From the east   ·   Bosses on 5 and 10");
                ContractCard(Contract.Sluice,1068,"Lower Sluice","III   ·   Break the seal",
                    "The stolen cargo went downriver.\nHold the gate while Pell drains the lock.",
                    "Chime, a spare Arrow and your first Mod","From the west   ·   Bosses on 5 and 10");
                if (m.CanEnter(Contract.Foundry))
                    Button(R(1100,800,404,66),"To the Foundry   ›",()=>chapter=1,true);
            }
            else
            {
                ContractCard(Contract.Foundry,44,"Ash Foundry","IV   ·   Forged orders",
                    "A forged seal sent the carts astray.\nDefend the smith while she casts a key.",
                    "Workbench after wave 1   ·   Rare Arrow by 3","From the east   ·   Bosses on 5 and 10");
                ContractCard(Contract.Spillway,556,"Jade Spillway","V   ·   The sunken ledger",
                    "The smith’s key fits the sluice gate.\nKeep the road clear as Pell dives for proof.",
                    "Every 6 s, a surge speeds up beetles","From the west   ·   Bosses on 5 and 10");
                ContractCard(Contract.Vault,1068,"Sealed Vault","VI   ·   The Collector",
                    "The ledger points to the old vault.\nStop the Collector and reclaim the cargo.",
                    "Eclipses cut ridge range by 1 m","From the east   ·   Bosses on 5 and 10");
                if (m.ExpeditionsUnlocked) Button(R(1100,800,404,66),m.ticket.Active ? "Resume expedition   ›" : "Expeditions   ›",OpenSurveys,true);
                Button(R(95,800,404,66),"‹   Mine contracts",()=>chapter=0);
            }
            Button(R(598,800,404,66),"Back to builders",Back);
        }

        void ContractCard(Contract id,int x,string title,string chapter,string story,string lesson,string approach)
        {
            var record=roster.For(builder).Progress(id);
            bool rescue=id==Contract.Rescue;
            bool unlocked=roster.For(builder).CanEnter(id);
            bool cleared=rescue || (record?.runs ?? 0)>0;
            Frame(R(x,244,488,514),!unlocked || cleared ? Edge : Gold,Ink);
            if (rescue) Cell(sheet,2,R(x+15,259,124,124));
            else if (id==Contract.Spillway || id==Contract.Vault)
            {
                bool jade=id==Contract.Spillway;
                if (!spillwayArt) spillwayArt=Resources.Load<Texture2D>("Spillway");
                if (!vaultArt) vaultArt=Resources.Load<Texture2D>("Vault");
                var icon=R(x+23,265,111,111);
                Frame(icon,cleared ? Edge : Copper,Panel);
                GUI.DrawTextureWithTexCoords(In(icon,5),jade ? spillwayArt : vaultArt,
                    jade ? R(.571f,.79f,.105f,.21f) : R(.431f,.77f,.138f,.23f));
            }
            else Cell(gear,id==Contract.Hoist ? 0 : 3,R(x+21,268,111,111));
            Text(R(x+148,273,320,35),chapter,19,Gold,false,-1,true);
            Text(R(x+146,309,323,55),title,31,Cream,true,-1);
            Flourish(x+244,391,412);
            Text(R(x+10,409,468,80),story,21,Cream);
            Text(R(x+10,503,468,35),approach,19,Muted);
            Text(R(x+10,544,468,35),lesson,19,Ice);
            string progress=(record?.paid ?? 0)>0 ? $"Restart at 1   ·   Rewards resume at {record.paid+1}" :
                "5 builder XP per wave   ·   10 on boss waves";
            Text(R(x+10,590,468,33),rescue ? "10 waves   ·   Unlimited retries" : progress,18,Gold);
            string lockText=id==Contract.Spillway ? "Clear Ash Foundry first" :
                id==Contract.Vault ? "Clear Jade Spillway first" : "Clear East Hoist first";
            Button(R(x+34,650,420,70),!unlocked ? lockText : cleared ? "Replay contract" : "Accept contract",
                !unlocked ? null : rescue ? ()=>Show(Page.Story) : ()=>EnterMine(false,id),true,23);
        }
    }
}
