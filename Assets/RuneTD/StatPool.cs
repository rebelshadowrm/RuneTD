using System;
using System.Collections.Generic;

namespace RuneTD
{
    // Flat sources share a single pool. Gain conversions read a frozen, increased
    // source so a converted stat can never feed another conversion in this pass.
    public sealed class StatPool
    {
        readonly int[] flat=new int[(int)Axis.Threat+1];
        int[] increased;
        List<Modifier> gains;
        readonly List<string> trace;

        public StatPool(List<string> trace=null) { this.trace=trace; }
        static string Label(Axis axis)
        {
            switch(axis)
            {
                case Axis.ProjectileSpeed: return "Projectile speed";
                case Axis.Fire: case Axis.Ice: case Axis.Lightning: case Axis.Mystic: return axis+" resist";
                case Axis.Fourth: return "Every fourth shot";
                default: return axis.ToString();
            }
        }

        static string Format(Axis axis,int value)
        {
            switch(axis)
            {
                case Axis.Area: case Axis.Range: return $"{value/50f:+0.##;-0.##} m";
                case Axis.ProjectileSpeed: return $"{value/50f:+0.##;-0.##} m/s";
                case Axis.Interval: return $"{value/10f:+0.#;-0.#} s";
                case Axis.Fire: case Axis.Ice: case Axis.Lightning: case Axis.Mystic:
                case Axis.Evasion: case Axis.Threat: return $"{value:+0;-0}%";
                default: return $"{value:+0;-0}";
            }
        }

        public void Add(Axis axis,int value,string source)
        {
            if (value==0) return;
            flat[(int)axis]+=value;
            trace?.Add($"{source}    {Label(axis)} {Format(axis,value)}");
        }

        public void Apply(Modifier[] mods,string owner)
        {
            if (mods==null) return;
            foreach(var mod in mods)
            {
                if (mod.Mode==Scaling.Add) Add(mod.To,mod.amount,owner);
                else if (mod.Mode==Scaling.Increase)
                {
                    if (increased==null) increased=new int[flat.Length];
                    increased[(int)mod.To]+=mod.amount;
                    trace?.Add($"{owner}    {Label(mod.To)} {mod.amount:+0;-0}%");
                }
                else
                {
                    if (gains==null) gains=new List<Modifier>();
                    gains.Add(mod);
                    trace?.Add($"{owner}    {mod.amount}% of {Label(mod.From)} as {Label(mod.To)}");
                }
            }
        }

        int Scaled(Axis stat)
        {
            int i=(int)stat;
            return increased==null ? flat[i] : (int)((long)flat[i]*Math.Max(0,100+increased[i])/100);
        }

        public int this[Axis stat]
        {
            get
            {
                int value=Scaled(stat);
                if (gains!=null)
                    foreach(var gain in gains)
                        if (gain.To==stat) value+=Scaled(gain.From)*gain.amount/100;
                return value;
            }
        }

        void GearStats(Gear gear,string owner)
        {
            if (gear==null) return;
            foreach(var roll in gear.rolls)
            {
                // The historical Armor affix grants maximum HP. Keep old item values.
                switch(roll.stat)
                {
                    case Stat.Impact: Add(Axis.Hit,roll.value,owner); break;
                    case Stat.Reach: Add(Axis.Range,roll.value,owner); break;
                    case Stat.Speed: Add(Axis.Interval,-roll.value,owner); break;
                    case Stat.Volley: Add(Axis.Fourth,roll.value,owner); break;
                    case Stat.Blast: Add(Axis.Area,roll.value,owner); break;
                    case Stat.Cinders: Add(Axis.Burn,roll.value,owner); break;
                    case Stat.Armor: Add(Axis.Health,roll.value,owner); break;
                    case Stat.Arc: Add(Axis.Chains,roll.value,owner); break;
                    case Stat.FireWard: Add(Axis.Fire,roll.value,owner); break;
                }
            }
            if (gear is RuneItem rune) Apply(rune.Rule.Modifiers,owner);
        }

        public void Collect(TowerItem item,int level,Mastery m,int mask,RuneItem type,RuneItem aug,RuneItem mod,
            bool survey,int rangeAdjustment,bool warden)
        {
            var b=item.Base;
            Add(Axis.Hit,b.attack,"Base");
            Add(Axis.Health,b.health,"Base");
            Add(Axis.Interval,b.interval,"Base");
            Add(Axis.Range,b.range,"Base");
            Add(Axis.Area,b.area,"Base");
            Add(Axis.Bounces,b.bounces,"Base");
            Add(Axis.ProjectileSpeed,b.projectileSpeed,"Base");
            Add(Axis.Armor,b.armor,"Base");
            Add(Axis.Evasion,b.evasion,"Base");
            Add(Axis.Fire,b.fire,"Base");
            Add(Axis.Lightning,b.lightning,"Base");
            Add(Axis.Ice,b.ice,"Base");
            Add(Axis.Mystic,b.mystic,"Base");
            Add(Axis.Threat,100,"Base");
            Apply(b.modifiers,"Base passive");
            Add(Axis.Hit,level-1,"Level");
            Add(Axis.Range,rangeAdjustment,"Map");
            GearStats(item,"Tower");
            GearStats(type,"Type");
            GearStats(aug,"Augment");
            GearStats(mod,"Mod");
            var rule=type?.Rule;
            switch(rule?.On(item.family))
            {
                case Operation.Splash: Add(Axis.Area,rule.Radius,"Type"); break;
                case Operation.Arc:
                    Add(Axis.Chains,rule.Amount,"Type");
                    Add(Axis.Range,rule.Reach,"Type");
                    Add(Axis.Interval,-rule.Faster,"Type");
                    break;
            }
            if (mask!=0)
            {
                var tree=item.tree;
                Add(Axis.Hit,2*tree.Value(mask,Knack.Punch)+5*tree.Value(mask,Knack.Volley),"Tree");
                Add(Axis.Interval,-tree.Value(mask,Knack.Spring)-2*tree.Value(mask,Knack.Overdrive),"Tree");
                Add(Axis.Range,25*tree.Value(mask,Knack.Sights),"Tree");
                Add(Axis.Burn,tree.Value(mask,Knack.Flint)+3*tree.Value(mask,Knack.Furnace),"Tree");
                Add(Axis.Bounces,tree.Value(mask,Knack.Skip),"Tree");
                Add(Axis.Chains,tree.Value(mask,Knack.Spark),"Tree");
                Add(Axis.Health,tree.Life(mask),"Tree");
            }
            foreach(var link in TowerCatalog.Grants)
                for(int n=link.Copies(item,m,mask,type,aug,mod);n>0;n--) Apply(link.modifiers,link.name);
            if (survey) Add(Axis.Range,25,"Oren");
            if (warden) Add(Axis.Health,10,"Warden");
            if (m==null) return;
            Add(Axis.Hit,m.Bonus(Gift.Powder)+m.Bonus(Gift.Bastion)+(type!=null ? m.Bonus(Gift.Inscription,2) : 0),"Builder");
            Add(Axis.Range,m.Bonus(Gift.Reach,12)+(m.Has(Discipline.Watch) ? 30 : 0),"Builder");
            Add(Axis.Interval,-m.Bonus(Gift.Draw),"Builder");
            Add(Axis.Fourth,m.Fourth+(m.Has(Discipline.Crossfire) ? 8 : 0),"Builder");
            if (this[Axis.Burn]>0 || rule?.On(item.family)==Operation.Burn) Add(Axis.Burn,m.Bonus(Gift.Kindle),"Builder");
            if (m.Has(Discipline.Fork) && item.family==TowerBase.Arrow) Add(Axis.Bounces,1,"Fork");
            Add(Axis.Health,m.Bonus(Gift.Hearth,6)+(m.Has(Discipline.Stonework) ? 16 : 0),"Builder");
            if (item.family==TowerBase.Vanguard)
                Add(Axis.Health,m.Bonus(Gift.Bastion,10)+(m.Has(Discipline.Rally) ? 30 : 0),"Builder");
            Add(Axis.Armor,m.Bonus(Gift.Plate)+(m.Has(Discipline.Bulwark) ? 3 : 0),"Builder");
        }
    }
}
