using UnityEngine;

namespace NeonCoast
{
    /// <summary>
    /// Simple PlayerPrefs persistence for Neon Coast.
    /// Keys are prefixed NC_ so they never clash with other apps.
    /// </summary>
    public static class SaveSystem
    {
        public static int Cash;
        public static int MissionsCompleted;
        public static int CurrentMission;
        public static int TotalEarned;
        public static float BestGetawayTime; // seconds, 0 = none yet

        const string KCash = "NC_Cash";
        const string KMissions = "NC_Missions";
        const string KCurrent = "NC_Current";
        const string KEarned = "NC_Earned";
        const string KBest = "NC_BestGetaway";

        public static void Load()
        {
            Cash = PlayerPrefs.GetInt(KCash, 250);
            MissionsCompleted = PlayerPrefs.GetInt(KMissions, 0);
            CurrentMission = PlayerPrefs.GetInt(KCurrent, 0);
            TotalEarned = PlayerPrefs.GetInt(KEarned, 0);
            BestGetawayTime = PlayerPrefs.GetFloat(KBest, 0f);
        }

        public static void Save()
        {
            PlayerPrefs.SetInt(KCash, Cash);
            PlayerPrefs.SetInt(KMissions, MissionsCompleted);
            PlayerPrefs.SetInt(KCurrent, CurrentMission);
            PlayerPrefs.SetInt(KEarned, TotalEarned);
            PlayerPrefs.SetFloat(KBest, BestGetawayTime);
            PlayerPrefs.Save();
        }

        public static void Reset()
        {
            Cash = 250;
            MissionsCompleted = 0;
            CurrentMission = 0;
            TotalEarned = 0;
            BestGetawayTime = 0f;
            Save();
        }
    }
}
