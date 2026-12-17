using UnityEngine;

namespace Memora
{
    public static class MemoraSettings
    {
        public static bool RemindersOn
        {
            get { return PlayerPrefs.GetInt("reminders", 1) == 1; }
            set { PlayerPrefs.SetInt("reminders", value ? 1 : 0); PlayerPrefs.Save(); }
        }
    }
}
