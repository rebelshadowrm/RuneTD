using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        void Contracts()
        {
            Text(R(0,52,1600,92),"Pell’s contracts",53,Cream,true);
            var m=roster.For(builder);
            Text(R(0,147,1600,45),$"{builder}   ·   Level {m.Level}    ·    {m.xp%50}/50 XP    ·    {m.pack.towers.Count} towers in inventory",22,Gold);
            ContractCard(Contract.Rescue,228,"Glowstone Mine","I   ·   Rescue",
                "Keep the beetles away from the cart\nwhile Pell recovers the lost glowstone.",
                "Replay for gear   ·   First level claimed","From the west   ·   Boss on wave 10");
            ContractCard(Contract.Hoist,814,"East Hoist","II   ·   Follow the stamp",
                "Someone cut the brake line. Guard the\nhoist while Pell gets the cage moving.",
                "Vanguard after wave 1   ·   Haste by wave 3","From the east   ·   Bosses on 5 and 10");
            Button(R(598,800,404,66),"Back to builders",Back);
        }

        void ContractCard(Contract id,int x,string title,string chapter,string story,string lesson,string approach)
        {
            var record=roster.For(builder).Progress(id);
            bool rescue=id==Contract.Rescue;
            bool cleared=rescue || (record?.runs ?? 0)>0;
            Frame(R(x,244,558,514),cleared ? Edge : Gold,Ink);
            if (rescue) Cell(sheet,2,R(x+15,259,124,124));
            else Cell(gear,0,R(x+21,268,111,111));
            Text(R(x+148,273,375,35),chapter,19,Gold,false,-1,true);
            Text(R(x+146,309,381,55),title,31,Cream,true,-1);
            Flourish(x+279,391,474);
            Text(R(x+25,409,508,80),story,22,Cream);
            Text(R(x+23,503,512,35),approach,19,Muted);
            Text(R(x+23,544,512,35),lesson,19,Ice);
            string progress=(record?.paid ?? 0)>0 ? $"Restart at 1   ·   Rewards resume at {record.paid+1}" :
                "5 builder XP per wave   ·   10 on boss waves";
            Text(R(x+23,590,512,33),rescue ? "10 waves   ·   Unlimited retries" : progress,18,Gold);
            Button(R(x+59,650,440,70),cleared ? "Replay contract" : "Accept contract",
                rescue ? ()=>Show(Page.Story) : ()=>EnterMine(false,id),true,23);
        }
    }
}
