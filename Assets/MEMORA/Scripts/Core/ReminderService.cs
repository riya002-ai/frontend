using System;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#endif

namespace Memora
{
    /// <summary>
    /// Shows a notification when the phone is within 150 m of a saved memory.
    /// NOTE: this simple version only works while the app is open. True background reminders
    /// (app closed) need a native Android geofence plugin, which the original build had.
    /// </summary>
    public static class ReminderService
    {
        const double RadiusMeters = 150;
        const string Channel = "memora_reminders";

        public static void Init()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // Android 13+ asks the user before notifications are allowed
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS"))
                UnityEngine.Android.Permission.RequestUserPermission("android.permission.POST_NOTIFICATIONS");
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel
            {
                Id = Channel, Name = "Memory reminders", Importance = Importance.Default,
                Description = "Tells you when you are near a saved memory"
            });
#endif
        }

        public static void Check(double lat, double lon)
        {
            foreach (var m in MemoryStore.All)
            {
                if (!m.hasLocation) continue;
                if (MemoraLocation.DistanceMeters(lat, lon, m.latitude, m.longitude) > RadiusMeters) continue;
                string key = "notified_" + m.id;
                long last = long.Parse(PlayerPrefs.GetString(key, "0"));
                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                if (now - last < 6 * 3600) continue;           // at most once every 6 hours per memory
                PlayerPrefs.SetString(key, now.ToString());
                Notify("You are near a saved memory", string.IsNullOrEmpty(m.description) ? "Open MEMORA to relive it." : m.description);
            }
        }

        public static void Test() { Notify("MEMORA reminder", "This is a test reminder."); }

        static void Notify(string title, string text)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidNotificationCenter.SendNotification(
                new AndroidNotification { Title = title, Text = text, FireTime = DateTime.Now.AddSeconds(1) }, Channel);
#else
            Debug.Log("[Reminder] " + title + ": " + text);
#endif
        }
    }
}
