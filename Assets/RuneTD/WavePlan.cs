using System;
using System.Collections.Generic;

namespace RuneTD
{
    public enum SpawnRole { Ground, Shooter, Visitor, Leader, Elite }

    // All ten rows are fixed before the first deployment. A retry only rewinds
    // the cursor. Template rows protect scripted lessons and old checkpoints.
    public sealed class WavePlan
    {
        readonly SpawnRole[][] rows=new SpawnRole[MineDefense.LastWave][];
        readonly int[] budgets=new int[MineDefense.LastWave];
        public bool Seeded { get; }
        public int Budget(int wave) => budgets[wave-1];
        public int Count(int wave) => rows[wave-1].Length;
        public SpawnRole At(int wave,int index) => rows[wave-1][index];
        public static int Cost(SpawnRole role) => role==SpawnRole.Leader ? 10 :
            role==SpawnRole.Elite ? 4 : role==SpawnRole.Ground ? 1 : 2;
        public static int EliteLimit(int level) => Math.Min(3,level/20);

        public WavePlan(Contract site,int seed,int level,bool migration=false)
        {
            Seeded=seed!=0;
            int elites=EliteLimit(level);
            for(int wave=rows.Length;wave>=1;wave--)
            {
                bool mine=site==Contract.Rescue;
                bool boss=wave==rows.Length || !mine && wave==5;
                int size=4+wave;
                var row=new List<SpawnRole>();
                int budget=0;
                for(int i=0;i<size;i++)
                {
                    bool ranged=mine ? wave>=7 && i%5==2 : i%(site==Contract.Sluice ? 3 : 4)==2;
                    var kind=boss && i==size-1 ? SpawnRole.Leader :
                        migration && i%4==2 ? SpawnRole.Visitor : ranged ? SpawnRole.Shooter : SpawnRole.Ground;
                    row.Add(kind);
                    budget+=Cost(kind);
                }
                budgets[wave-1]=budget;
                if (seed!=0 && wave>=3)
                {
                    // Price against the original encounter. Reserve the boss,
                    // then spend the rest on local shooters and cheap melee.
                    var rng=new Random(unchecked(seed*397 ^ wave*7919 ^ (int)site*113));
                    row.Clear();
                    int left=budget-(boss ? Cost(SpawnRole.Leader) : 0);
                    if (elites>0 && (wave%5==0 || level>=60 && wave==8) && left>=Cost(SpawnRole.Elite)+4)
                    {
                        row.Add(SpawnRole.Elite);
                        left-=Cost(SpawnRole.Elite);
                        elites--;
                    }
                    int shooters=mine && wave<7 && !migration ? 0 : Math.Max(1,(left+rng.Next(3))/5);
                    for(int j=0;j<shooters && left>=3;j++)
                    {
                        var role=migration && j%2==0 ? SpawnRole.Visitor : SpawnRole.Shooter;
                        row.Add(role);
                        left-=Cost(role);
                    }
                    for(int j=0;j<left;j++) row.Add(SpawnRole.Ground);
                    for(int j=row.Count-1;j>0;j--)
                    {
                        int k=rng.Next(j+1);
                        var temp=row[j];
                        row[j]=row[k];
                        row[k]=temp;
                    }
                    if (boss) row.Add(SpawnRole.Leader);
                }
                rows[wave-1]=row.ToArray();
            }
        }
    }
}
