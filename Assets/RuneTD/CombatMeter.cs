using System;
using System.Collections.Generic;

namespace RuneTD
{
    public enum Delivery { Hit, Bounce, Splash, Chain, Ignite, Burn, Flame, Fateweave, Passive, Count }

    // Small snapshots per participant, independent of mutable gear, slot and tower level.
    [Serializable]
    public sealed class CombatSlice
    {
        public string id;
        public int wave, ticks, interval, direct, delayed, pending, healed, absorbed, granted, received;
        public int[] damage=new int[(int)Delivery.Count];

        public int Total
        {
            get { int result=0; foreach(int n in damage) result+=n; return result; }
        }
        public int Adjusted => Total-received+granted;
        public int Taken => direct+delayed;
        public bool Valid(int before) => !string.IsNullOrEmpty(id) && wave>0 && wave<before &&
            ticks>0 && damage!=null && damage.Length==(int)Delivery.Count && Array.TrueForAll(damage,n=>n>=0) &&
            direct>=0 && delayed>=0 && pending>=0 && healed>=0 && absorbed>=0 &&
            granted>=0 && received>=0 && received<=Total;

        public void Include(CombatSlice s)
        {
            for(int i=0;i<damage.Length;i++) damage[i]+=s.damage[i];
            direct+=s.direct; delayed+=s.delayed; healed+=s.healed; absorbed+=s.absorbed;
            granted+=s.granted; received+=s.received;
            if (interval==0) interval=s.interval;
            else if (interval!=s.interval) interval=-1;
        }
    }

    public sealed partial class Defender
    {
        public CombatSlice Meter=new CombatSlice();
    }

    public sealed partial class MineDefense
    {
        public readonly List<CombatSlice> History=new List<CombatSlice>();
        public bool Attempt => Phase==Phase.Fight || Phase==Phase.Report && Cargo==0;

        void StartMeters()
        {
            foreach (var d in Records)
                if (Line.SlotOf(d.Item.id)>=0)
                    d.Meter=new CombatSlice { id=d.Item.id,wave=Wave,interval=Stats(d.Item).Period };
        }

        void BankMeters()
        {
            foreach (var d in Records)
            {
                var row=d.Meter;
                if (row.id==null) continue;
                row.ticks=Clock;
                History.Add(row);
                d.Meter=new CombatSlice();
            }
        }

        // 0 follows the current or most recently cleared wave. -1 combines this map.
        public CombatSlice Measure(string id,int segment)
        {
            int selected=segment==0 ? (Attempt || Finished ? Wave : Wave-1) : segment;
            var result=new CombatSlice { id=id,wave=selected };
            int previous=0;
            foreach (var row in History)
            {
                if (selected>=0 && row.wave!=selected) continue;
                if (row.wave!=previous) { result.ticks+=row.ticks; previous=row.wave; }
                if (row.id==id) result.Include(row);
            }
            if (Attempt && (selected<0 || selected==Wave))
            {
                result.ticks+=Clock;
                var d=Record(id);
                if (d!=null && d.Meter.id==id)
                {
                    result.Include(d.Meter);
                    result.pending=d.Debt;
                }
            }
            return result;
        }
    }
}
