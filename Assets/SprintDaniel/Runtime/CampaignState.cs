using System.Collections.Generic;
using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    /// <summary>Run state is independent of the original game's PlayerPrefs.</summary>
    public static class CampaignState
    {
        const string TrialKey = "SprintDaniel.Ascent.Trial";
        const string ClockKey = "SprintDaniel.Ascent.Time";
        const string CheckpointKey = "SprintDaniel.LastLevel";
        public static readonly string[] Scenes = { "SD_Entrada", "SD_Cripta", "SD_Santuario" };
        public static int CrystalMask { get; private set; }
        public static int Deaths, DefeatedEnemies, Relics;
        static readonly HashSet<string> recoveredRelics=new HashSet<string>();
        static string RelicId(int level,Vector2Int cell) { return level+":"+cell.x+":"+cell.y; }
        public static bool HasRelic(int level,Vector2Int cell) { return recoveredRelics.Contains(RelicId(level,cell)); }
        public static bool CollectRelic(int level,Vector2Int cell)
        { if(!recoveredRelics.Add(RelicId(level,cell))) return false; Relics++; return true; }
        public static float Seconds;
        public static int CompletedTrials;
        // Distribute three skipped drops evenly over twenty eligible rewards.
        static int potionCredit=50;
        public static bool GrantPotion()
        {
            potionCredit+=85;
            if(potionCredit<100) return false;
            potionCredit-=100;
            return true;
        }
        public static readonly int[] AscentSeconds = { 240, 570, 900 };
        static int checkpointLevel = -1;
        public static void EnterLevel(int level)
        {
            if (level == checkpointLevel) return;
            checkpointLevel = level;
            CompletedTrials = 0;
        }
        public static bool BossCheckpoint;
        public static bool SuppressCheckpointWrites;
        public static int CrystalCount
        {
            get { return ((CrystalMask & 1) != 0 ? 1 : 0) + ((CrystalMask & 2) != 0 ? 1 : 0) + ((CrystalMask & 4) != 0 ? 1 : 0); }
        }
        public static bool AllCrystals { get { return (CrystalMask & 7) == 7; } }
        public static bool HasCrystal(int index) { return (CrystalMask & (1 << index)) != 0; }
        public static void Collect(int index) { CrystalMask |= 1 << index; }
        public static int SavedLevel { get { return Mathf.Clamp(PlayerPrefs.GetInt(CheckpointKey, 0), 0, 2); } }
        public static bool HasCheckpoint { get { return PlayerPrefs.HasKey(CheckpointKey); } }
        public static void NewRun()
        {
            CrystalMask = 0; Deaths = 0; DefeatedEnemies = 0; Relics=0; Seconds = 0; BossCheckpoint = false;
            potionCredit=50; recoveredRelics.Clear(); checkpointLevel=-1; CompletedTrials=0;
            SaveLevel(0);
        }
        public static void ContinueRun()
        {
            CrystalMask = SavedLevel == 2 ? 3 : 0;
            Deaths = 0; DefeatedEnemies = 0; Relics=0; Seconds=PlayerPrefs.GetFloat(ClockKey,0);
            potionCredit=50; recoveredRelics.Clear();
            checkpointLevel=SavedLevel;
            CompletedTrials=Mathf.Clamp(PlayerPrefs.GetInt(TrialKey,0),0,LevelDesign.TrialCount);
            if(CompletedTrials>0) CrystalMask=SavedLevel==2?7:SavedLevel==1?3:0;
            BossCheckpoint=SavedLevel==2 && CompletedTrials==LevelDesign.TrialCount;
        }
        public static void SaveLevel(int level)
        {
            if (SuppressCheckpointWrites) return;
            PlayerPrefs.SetInt(CheckpointKey, level);
            PlayerPrefs.SetInt(TrialKey,level==checkpointLevel?CompletedTrials:0);
            PlayerPrefs.SetFloat(ClockKey,Seconds);
            PlayerPrefs.Save();
        }
        public static void PrepareRetry(int level)
        {
            Deaths++;
            if (CompletedTrials > 0) return;
            if (level == 0) CrystalMask = 0;
            if (level == 1) CrystalMask = 0;
            if (level == 2 && !BossCheckpoint) CrystalMask = 3;
        }
    }
}
