using System;
using System.Collections.Generic;

namespace RuneTD
{
    public enum Origin { Discipline, Gift, Talent, Affix, Rune, Base }

    // Optional attachments use the same trigger handlers and stat operators as bases.
    [Serializable]
    public sealed class Grant
    {
        public string origin, name, family;
        public string[] keywords;
        public Modifier[] modifiers;
        Origin kind;
        TowerBase filter;
        int key;
        public Keyword[] Effects { get; private set; }

        internal void Compile(Dictionary<string,Keyword> rules,Dictionary<string,Blueprint> bases)
        {
            kind=TowerCatalog.Name<Origin>(origin);
            if (!string.IsNullOrEmpty(family)) filter=TowerCatalog.Name<TowerBase>(family);
            switch(kind)
            {
                case Origin.Discipline: key=(int)TowerCatalog.Name<Discipline>(name); break;
                case Origin.Gift: key=(int)TowerCatalog.Name<Gift>(name); break;
                case Origin.Talent: key=(int)TowerCatalog.Name<Knack>(name); break;
                case Origin.Affix: key=(int)TowerCatalog.Name<Stat>(name); break;
                case Origin.Rune: key=(int)TowerCatalog.Name<RuneBase>(name); break;
                case Origin.Base:
                    if (!bases.ContainsKey(name)) throw new ArgumentException("Unknown base "+name);
                    break;
            }
            if (modifiers==null) modifiers=Array.Empty<Modifier>();
            foreach(var mod in modifiers) mod.Compile();
            Effects=Array.ConvertAll(keywords ?? Array.Empty<string>(),id=>rules[id]);
            if (Effects.Length+modifiers.Length==0 || Array.Exists(Effects,k=>k.radius<=0))
                throw new ArgumentException("Empty grant or missing effect radius for "+name);
        }

        public int Copies(TowerItem item,Mastery mastery,int mask,RuneItem type,RuneItem aug,RuneItem mod)
        {
            if (filter!=0 && item.family!=filter) return 0;
            switch(kind)
            {
                case Origin.Discipline: return mastery!=null && mastery.Has((Discipline)key) ? 1 : 0;
                case Origin.Gift: return mastery!=null && mastery.Has((Gift)key) ? 1 : 0;
                case Origin.Talent: return item.tree.Value(mask,(Knack)key);
                case Origin.Affix: return Has(item)+Has(type)+Has(aug)+Has(mod);
                case Origin.Rune: return type?.family==(RuneBase)key || aug?.family==(RuneBase)key ||
                    mod?.family==(RuneBase)key ? 1 : 0;
                default: return item.Name==name ? 1 : 0;
            }
        }

        int Has(Gear item) => item?.Bonus((Stat)key)>0 ? 1 : 0;
    }
}
