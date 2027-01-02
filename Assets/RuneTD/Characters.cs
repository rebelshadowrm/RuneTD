using System;
using System.Collections.Generic;

namespace RuneTD
{
    [Serializable]
    public sealed class Character
    {
        public string id, name;
        public Builder role;
        public Mastery progress;
    }

    [Serializable]
    public sealed class Characters
    {
        public const int Version=16;
        public int version=Version;
        public List<Character> entries=new List<Character>();
        public string selected="";
        public Character Current => entries.Find(c=>c.id==selected);

        public static Characters Import(Roster old)
        {
            var book=new Characters();
            foreach (var role in Guild.Order)
            {
                var m=old.For(role);
                if (m.pack.towers.Count==0 && m.pack.runes.Count==0 && m.xp==0 && m.clears==0 &&
                    m.paidThrough==0 && m.general.towers.Count+m.general.runes.Count+m.sorted.towers.Count+
                    m.sorted.runes.Count==0 && m.crystals==0 && !Array.Exists(m.stock,x=>x>0) &&
                    !Array.Exists(m.vault,x=>x>0) && m.contracts.Count==0 && !m.ticket.Active) continue;
                book.entries.Add(new Character {id=Guid.NewGuid().ToString("N"), role=role,
                    name=role.ToString(), progress=m});
            }
            if (book.entries.Count>0) book.selected=book.entries[0].id;
            return book;
        }

        public static bool Letter(char c) => char.IsLetterOrDigit(c) || " _-'".Contains(c.ToString());
        static bool ValidName(string name) => !string.IsNullOrWhiteSpace(name) && name.Length<=18 &&
            name.Trim()==name && Array.TrueForAll(name.ToCharArray(),Letter) && Array.Exists(name.ToCharArray(),char.IsLetter);
        public string Problem(string name)
        {
            if (!ValidName(name.Trim())) return "Use up to 18 characters with at least one letter.";
            return entries.Exists(c=>string.Equals(c.name,name.Trim(),StringComparison.OrdinalIgnoreCase))
                ? "That name is already in use." : null;
        }

        public bool Create(string name,Builder role,Func<bool> persist)
        {
            if (Problem(name)!=null || Guild.Region(role)<0 || !Enum.IsDefined(typeof(Builder),role)) return false;
            var previous=selected;
            var c=new Character { id=Guid.NewGuid().ToString("N"), name=name.Trim(), role=role, progress=new Mastery() };
            entries.Insert(0,c);
            selected=c.id;
            if (persist()) return true;
            entries.RemoveAt(0);
            selected=previous;
            return false;
        }

        public bool Delete(string id,Func<bool> persist)
        {
            var c=Current;
            if (c==null || c.id!=id) return false;
            int index=entries.IndexOf(c);
            entries.RemoveAt(index);
            selected=entries.Count==0 ? "" : entries[Math.Min(index,entries.Count-1)].id;
            if (persist()) return true;
            entries.Insert(index,c);
            selected=c.id;
            return false;
        }

        public bool IsValid()
        {
            if (version!=Version || entries==null) return false;
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var ids=new HashSet<string>();
            foreach(var c in entries)
                if (c==null || !Guid.TryParseExact(c.id,"N",out _) || !ids.Add(c.id) ||
                    !ValidName(c.name) || !names.Add(c.name) || !Enum.IsDefined(typeof(Builder),c.role) ||
                    !Roster.ValidMastery(c.role,c.progress)) return false;
            return entries.Count==0 ? selected=="" : ids.Contains(selected);
        }
    }
}
