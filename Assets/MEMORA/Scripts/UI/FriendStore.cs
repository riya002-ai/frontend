using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Memora
{
    [Serializable]
    public class Friend
    {
        public string id;
        public string owner;     // email of the account that added the friend (empty = guest)
        public string name;
        public string contact;   // email or phone, optional
    }

    [Serializable]
    class FriendList { public List<Friend> items = new List<Friend>(); }

    /// <summary>A simple friends list stored on this phone (friends.json). Sharing itself uses the phone's share sheet.</summary>
    public static class FriendStore
    {
        static FriendList list;
        static string FilePath => Path.Combine(Application.persistentDataPath, "friends.json");

        static void Load()
        {
            if (list != null) return;
            try { list = File.Exists(FilePath) ? JsonUtility.FromJson<FriendList>(File.ReadAllText(FilePath)) : null; }
            catch (Exception e) { Debug.LogWarning("Friends load failed: " + e.Message); }
            if (list == null || list.items == null) list = new FriendList();
        }

        static void Save() { File.WriteAllText(FilePath, JsonUtility.ToJson(list, true)); }

        public static List<Friend> All
        {
            get
            {
                Load();
                string me = MemoraAccounts.CurrentEmail ?? "";
                return list.items.Where(f => (f.owner ?? "") == me).OrderBy(f => f.name).ToList();
            }
        }

        /// <summary>Adds a friend. Returns an error message, or null on success.</summary>
        public static string Add(string name, string contact)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0) return "Please enter your friend's name.";
            Load();
            string me = MemoraAccounts.CurrentEmail ?? "";
            if (list.items.Any(f => (f.owner ?? "") == me && string.Equals(f.name, name, StringComparison.OrdinalIgnoreCase)))
                return "You already have a friend with this name.";
            list.items.Add(new Friend { id = Guid.NewGuid().ToString("N"), owner = me, name = name, contact = (contact ?? "").Trim() });
            Save();
            return null;
        }

        public static void Remove(string id)
        {
            Load();
            list.items.RemoveAll(f => f.id == id);
            Save();
        }
    }
}
