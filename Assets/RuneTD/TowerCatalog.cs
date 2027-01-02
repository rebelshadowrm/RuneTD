using System;
using System.Collections.Generic;

namespace RuneTD
{
    public enum Trigger { Pulse, PrimaryDamage, Hurt }
    public enum Target { Nearest, LowestHealth, HighestHealth, FurthestAlong, All, Attacker, MostMissing }
    public enum Payload { Threat, Damage, Aid }
    public enum Axis { Hit, Interval, Range, Area, Bounces, Chains, Burn, Fourth, Health, Armor, Evasion, Fire, Lightning, Ice, Mystic, ProjectileSpeed, Threat }
    public enum Scaling { Add, Increase, Gain }

    [Serializable]
    public sealed class Modifier
    {
        public string kind, stat, source;
        public int amount;
        public Scaling Mode { get; private set; }
        public Axis To { get; private set; }
        public Axis From { get; private set; }

        internal void Compile()
        {
            Mode=TowerCatalog.Name<Scaling>(kind);
            To=TowerCatalog.Name<Axis>(stat);
            if (Mode==Scaling.Gain) From=TowerCatalog.Name<Axis>(source);
            if (amount< -1000 || amount>1000 || Mode==Scaling.Gain && From==To)
                throw new ArgumentException("Unsafe stat modifier "+stat);
        }
    }

    [Serializable]
    public sealed class Keyword
    {
        public string key, trigger, target, payload;
        public int radius, period, amount, percent, ward, falloff;
        public Trigger When { get; private set; }
        public Target Select { get; private set; }
        public Payload Action { get; private set; }

        internal void Compile()
        {
            When=TowerCatalog.Name<Trigger>(trigger);
            Select=TowerCatalog.Name<Target>(target);
            Action=TowerCatalog.Name<Payload>(payload);
            if (string.IsNullOrEmpty(key) || radius<0 || radius>2000 || amount<0 || amount>1000 ||
                percent<0 || percent>500 || ward<0 || ward>9 ||
                (When==Trigger.Pulse && (period<1 || period>600)) ||
                (Select==Target.Attacker && When!=Trigger.Hurt) ||
                (Action==Payload.Aid && (Select!=Target.MostMissing || When!=Trigger.Pulse || amount==0)) ||
                (Action!=Payload.Aid && Select==Target.MostMissing) ||
                (Action==Payload.Threat && (Select!=Target.All || When!=Trigger.Pulse || falloff<=0)) ||
                (Action==Payload.Damage && amount+percent==0))
                throw new ArgumentException("Invalid keyword "+key);
        }

        public int Threat(float distance) => Math.Max(0,(int)Math.Ceiling((radius-distance)/falloff));
    }

    [Serializable]
    public sealed class Blueprint
    {
        public string key, family, contract, targeting;
        public int command, precision, attunement;
        public int level, attack, interval, range, area, health, bounces, projectileSpeed;
        public int armor, evasion, fire, lightning, ice, mystic, wave;
        public int block, stagger, span;
        public bool counterOnly;
        public string[] passives;
        public Modifier[] modifiers;
        public Target Aim { get; private set; }
        public TowerBase RoleFamily { get; private set; }
        public Contract Mission { get; private set; }
        public Keyword[] Effects { get; private set; }
        public Keyword Pulse { get; private set; }

        internal void Compile(Dictionary<string,Keyword> keywords)
        {
            RoleFamily=TowerCatalog.Name<TowerBase>(family);
            Aim=string.IsNullOrEmpty(targeting) ? Target.FurthestAlong : TowerCatalog.Name<Target>(targeting);
            if (!string.IsNullOrEmpty(contract)) Mission=TowerCatalog.Name<Contract>(contract);
            if (string.IsNullOrEmpty(key) || key.Length>16 || command<0 || precision<0 || attunement<0 || level<1 || level>100 ||
                attack<1 || attack>1000 || interval<2 || interval>600 || range<1 || range>2000 ||
                area<0 || area>2000 || health<1 || health>100000 || bounces<0 || bounces>16 ||
                block<0 || block>90 || stagger<0 || stagger>90 || span<0 || span>80 ||
                counterOnly && (block!=0 || evasion!=0) ||
                armor<0 || armor>1000 || evasion<0 || evasion>10000 || projectileSpeed<0 || projectileSpeed>10000 ||
                (int)Aim>(int)Target.FurthestAlong || wave<0 || wave>MineDefense.LastWave ||
                (wave>0 && (string.IsNullOrEmpty(contract) || level>(int)Mission+1)))
                throw new ArgumentException("Invalid tower "+key);
            foreach(int resist in new[]{fire,lightning,ice,mystic})
                if (resist< -100 || resist>500) throw new ArgumentException("Invalid resistance "+key);
            if (modifiers==null) modifiers=Array.Empty<Modifier>();
            foreach(var mod in modifiers) mod.Compile();
            var effects=new List<Keyword>();
            Pulse=null;
            foreach(var id in passives ?? Array.Empty<string>())
            {
                if (!keywords.TryGetValue(id,out var k) || effects.Contains(k) || k.radius==0)
                    throw new ArgumentException("Invalid passive "+id);
                effects.Add(k);
                if (k.Action==Payload.Threat) Pulse=k;
            }
            Effects=effects.ToArray();
        }
    }

    [Serializable]
    public sealed class TowerCatalog
    {
        public Grant[] grants;
        public static Grant[] Grants { get; private set; }
        public Blueprint[] bases;
        public Keyword[] keywords;
        static Dictionary<string,Blueprint> items;
        static Dictionary<string,Keyword> actions;
        public static IEnumerable<Blueprint> All => items.Values;
        public static Blueprint Get(string key) => items[key];
        public static Keyword Action(string key) => actions[key];
        public static bool Matches(string key,TowerBase family) =>
            items.TryGetValue(key,out var entry) && entry.RoleFamily==family;

        internal static T Name<T>(string s) where T:struct
        {
            if (!Enum.TryParse(s,out T value) || Enum.GetName(typeof(T),value)!=s)
                throw new ArgumentException($"Unknown {typeof(T).Name} '{s}'");
            return value;
        }

        public static void Install(TowerCatalog data)
        {
            var next=new Dictionary<string,Blueprint>();
            var rules=new Dictionary<string,Keyword>();
            foreach(var k in data.keywords) { k.Compile(); rules.Add(k.key,k); }
            foreach(var b in data.bases) { b.Compile(rules); next.Add(b.key,b); }
            foreach(TowerBase family in Enum.GetValues(typeof(TowerBase)))
                if (next[family.ToString()].RoleFamily!=family) throw new ArgumentException("Base mismatch");
            foreach(string variant in new[]{"Repeater","Longbow"})
                if (next[variant].RoleFamily!=TowerBase.Arrow) throw new ArgumentException("Frame mismatch");
            foreach(string id in new[]{"Chain","Splash"})
            {
                var k=rules[id];
                if (k.When!=Trigger.PrimaryDamage || k.Action!=Payload.Damage ||
                    (id=="Splash")!=(k.Select==Target.All) || id=="Chain" && k.radius<=0)
                    throw new ArgumentException("Invalid contact keyword "+id);
            }
            var links=data.grants ?? Array.Empty<Grant>();
            foreach(var link in links) link.Compile(rules,next);
            Grants=links;
            items=next;
            actions=rules;
        }
    }
}
