using System;
using System.Collections.Generic;

namespace RuneTD
{
    public enum Builder { Mara, Oren, Warden, Fletch, Hag, Cantor }
    public enum Role { Watch, Vanguard, Chime }
    public enum Rune { None, Ember, Lens }
    public enum Phase { Plan, Fight, Report }

    [Serializable]
    public sealed partial class Mastery
    {
        public Inventory pack = new Inventory();
        public int xp, clears, paidThrough;
        public int force;
        public int insight;
        public int Level => 1 + xp / 50;
        public int Earned => Level-1+Math.Min(Level/5,20)+(returnedCargo ? 1 : 0);
        public int Points => Earned - force - insight - Spent;

        public void Train(bool power)
        {
            if (Points <= 0) return;
            if (power) force++;
            else insight++;
        }
    }

    [Serializable]
    public sealed class Roster
    {
        public const int Version=13;
        public int version=Version;
        public Mastery mara=new Mastery(), oren=new Mastery(), warden=new Mastery(),
            fletch=new Mastery(), hag=new Mastery(), cantor=new Mastery();

        public Mastery For(Builder builder)
        {
            switch (builder)
            {
                case Builder.Mara: return mara;
                case Builder.Oren: return oren;
                case Builder.Warden: return warden;
                case Builder.Fletch: return fletch;
                case Builder.Hag: return hag;
                case Builder.Cantor: return cantor;
                default: throw new ArgumentOutOfRangeException(nameof(builder));
            }
        }

        public bool IsValid()
        {
            if (version!=Version) return false;
            foreach (var who in Guild.Order)
            {
                var m=For(who);
                if (!ValidMastery(who,m)) return false;
            }
            return true;
        }

        public static bool ValidMastery(Builder who,Mastery m)
        {
            return !(m==null || m.xp<0 || m.xp>int.MaxValue-50 || m.clears<0 || (m.rescued && m.clears==0) ||
                    m.paidThrough<0 || m.paidThrough>=MineDefense.LastWave || m.force<0 || m.insight<0 ||
                    (long)m.force+m.insight+m.Spent>m.Earned || !m.ValidPath(who) || !m.ValidContracts() || !m.ValidStock() || !m.ValidQuests(who) || !m.ValidSurveys() ||
                    m.pack==null || !m.pack.IsValid() || !m.ValidStorage() || m.ticket==null || !m.ticket.Valid(m));
        }
    }

    public sealed class Tower
    {
        public readonly Role Role;
        public int Site;
        public Rune Rune;
        public int Damage, Guarded, Aid, Kills, XP, Armor, Shots;
        public int Level => 1 + XP / 60;
        public int Power { get; private set; } = 1;
        public int MaxArmor => 5 + Power;

        public Tower(int site, Role role) { Site = site; Role = role; }

        public void Prepare()
        {
            Power = Level;
            Armor = MaxArmor;
            Shots = 0;
        }

        public void Credit(int damage, int guard, int aid, int insight)
        {
            Damage += damage;
            Guarded += guard;
            Aid += aid;
            int gain = damage + guard + aid + 2 * (Role == Role.Watch ? damage : Role == Role.Vanguard ? guard : aid);
            XP += gain + insight * (damage + guard + aid);
        }
    }

    public sealed class Beetle
    {
        public int Step, PreviousStep, Hp;
        public readonly int MaxHp;
        public readonly bool Side;
        public bool Stopped;
        public Tower Mark;
        public int Bonus;
        public Beetle(int hp, bool side)
        {
            MaxHp = Hp = hp;
            Side = side;
            PreviousStep = Step = side ? 7 : 0;
        }
    }

    public readonly struct Wave
    {
        public readonly int[] Main, Side;
        public readonly int Hp, SideHp;
        public int Warning => Side[0] - 5;
        public int Count => Main.Length + Side.Length;
        public Wave(int hp, int sideHp, int[] main, int[] side)
        {
            Hp = hp;
            SideHp = sideHp;
            Main = main;
            Side = side;
        }
    }

    public sealed class Expedition
    {
        public const int Capacity = 5;
        public static readonly Wave[] Waves = {
            new Wave(8, 8, new[] {0,3,9,10,11}, new[] {23,25}),
            new Wave(13, 10, new[] {0,2,4,5,7,8,10,12,14,15}, new[] {12,15,21,22}),
            new Wave(21, 15, new[] {0,1,3,4,6,7,9,10,11,14,15,16,18,19}, new[] {10,13,17,22,23,25})
        };
        public static readonly string[] Sites = {"Shelf", "Bend", "Cart", "Gate", "Ridge"};
        static readonly int[] First = {0,5,8,2,6}, Last = {5,8,11,6,10};

        public readonly Builder Builder;
        public readonly Mastery Mastery;
        public readonly List<Tower> Towers = new List<Tower>(Capacity);
        public readonly List<Beetle> Enemies = new List<Beetle>();
        public Tower Lit { get; private set; }
        public Phase Phase { get; private set; }
        public int Index { get; private set; }
        public Wave Wave => Waves[Index];
        public int Second { get; private set; }
        public int Cargo { get; private set; }
        public int MainLeaks, SideLeaks, Kills, Reward, Transfers;
        public bool Brace { get; private set; }
        public bool Final => Cargo == 0 || Index == Waves.Length - 1;
        public bool Ready => Towers.Count >= 2;
        public event Action<Tower, int, int> Shot;
        public event Action<bool> Breach;
        public event Action<Tower> Block;

        public Expedition(Builder builder, Mastery mastery)
        {
            Builder = builder;
            Mastery = mastery;
            Towers.Add(Lit = new Tower(2, Role.Watch));
            ResetWave();
        }

        void ResetWave()
        {
            Cargo = 3;
            Brace = Builder == Builder.Mara;
            Second = MainLeaks = SideLeaks = Kills = Reward = Transfers = 0;
            Phase = Phase.Plan;
            foreach (Tower t in Towers) t.Prepare();
        }

        public Tower At(int site) => Towers.Find(t => t.Site == site);

        public bool Place(int site, Role role)
        {
            if (Phase != Phase.Plan || site < 0 || site >= Capacity || At(site) != null) return false;
            if (Index == 0)
            {
                if (site > 1 || role != Role.Watch) return false;
                if (Ready) Towers[0].Site = site;
                else Towers.Insert(0, Lit = new Tower(site, role));
            }
            else Towers.Add(new Tower(site, role));
            return true;
        }

        public void Socket(Tower tower, Rune rune)
        {
            if (Index == 0 || Phase != Phase.Plan || !Towers.Contains(tower)) return;
            if (tower.Rune == rune) rune = Rune.None;
            foreach (Tower t in Towers)
                if (t.Rune == rune) t.Rune = Rune.None;
            tower.Rune = rune;
        }

        public void Focus(Tower tower)
        {
            if (Phase == Phase.Report || !Towers.Contains(tower) || Lit == tower) return;
            Lit = tower;
            if (Phase == Phase.Fight) Transfers++;
        }

        public bool Covers(int site, int step, Rune rune)
        {
            int reach = (Builder == Builder.Oren ? 1 : 0) + (rune == Rune.Lens ? 1 : 0);
            return step >= First[site] - reach && step <= Last[site] + reach;
        }

        public void Start()
        {
            if (Phase != Phase.Plan || !Ready) return;
            foreach (Tower t in Towers) t.Prepare();
            Phase = Phase.Fight;
        }

        public void Advance()
        {
            if (Phase != Phase.Report || Final) return;
            Index++;
            ResetWave();
        }

        Beetle Leading(Tower tower)
        {
            Beetle leader = null;
            foreach (var enemy in Enemies)
                if (enemy.Hp > 0 && Covers(tower.Site, enemy.Step, tower.Rune)
                    && (leader == null || enemy.Step > leader.Step)) leader = enemy;
            return leader;
        }

        void Fire(Tower tower)
        {
            if (tower.Role == Role.Chime)
            {
                foreach (var ally in Towers)
                {
                    if (ally.Role != Role.Vanguard || ally.Armor == ally.MaxArmor) continue;
                    ally.Armor++;
                    tower.Credit(0, 0, 1, Mastery.insight);
                    break;
                }
            }
            Beetle target = Leading(tower);
            if (target == null) return;
            tower.Shots++;
            int power = (tower.Role == Role.Watch ? tower.Power : 1) + (tower.Rune == Rune.Ember ? 1 : 0);
            if (tower.Shots % 4 == 0) power += Mastery.force;
            if (tower == Lit) power *= 2;
            int direct = Math.Min(target.Hp, power);
            int assist = target.Mark != null && target.Mark != tower ? Math.Min(target.Hp - direct, target.Bonus) : 0;
            if (assist > 0)
            {
                target.Mark.Credit(0, 0, assist, Mastery.insight);
                target.Mark = null;
            }
            target.Hp -= direct + assist;
            tower.Credit(direct + assist, 0, 0, Mastery.insight);
            Shot?.Invoke(tower, target.Step, direct + assist);
            if (target.Hp == 0)
            {
                tower.Kills++;
                Kills++;
            }
            else if (tower.Role == Role.Chime)
            {
                target.Mark = tower;
                target.Bonus = tower.Power * (tower == Lit ? 2 : 1);
            }
            else if (tower.Role == Role.Vanguard && tower.Armor > 0 && !target.Stopped)
            {
                tower.Armor--;
                target.Stopped = true;
                tower.Credit(0, 1, 0, Mastery.insight);
                Block?.Invoke(tower);
            }
        }

        public void Tick()
        {
            if (Phase != Phase.Fight) return;
            foreach (int s in Wave.Main)
                if (s == Second) Enemies.Add(new Beetle(Wave.Hp, false));
            foreach (int s in Wave.Side)
                if (s == Second) Enemies.Add(new Beetle(Wave.SideHp, true));

            // A mark can be consumed immediately. Keep the two original shots in brief order.
            foreach (var t in Towers) if (t.Role == Role.Chime) Fire(t);
            foreach (var t in Towers) if (t.Role == Role.Vanguard) Fire(t);
            foreach (var t in Towers) if (t.Role == Role.Watch) Fire(t);
            foreach (var enemy in Enemies)
            {
                if (enemy.Hp <= 0) continue;
                enemy.PreviousStep = enemy.Step;
                if (enemy.Stopped) { enemy.Stopped = false; continue; }
                if (++enemy.Step < 12) continue;
                if (enemy.Side) SideLeaks++; else MainLeaks++;
                if (!Brace) Cargo--;
                Breach?.Invoke(Brace);
                Brace = false;
                if (Cargo == 0) break;
            }
            Enemies.RemoveAll(e => e.Hp <= 0 || e.Step >= 12);
            Second++;
            if (Cargo > 0 && Kills + MainLeaks + SideLeaks < Wave.Count) return;
            Phase = Phase.Report;
            Reward = 10 + Kills * 2 + Cargo * 10;
            Mastery.xp += Reward;
        }
    }
}
