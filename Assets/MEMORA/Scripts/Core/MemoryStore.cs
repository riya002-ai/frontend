using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Memora
{
    /// <summary>Saves and loads memories as memory.json in the app's private storage. No server, no account.</summary>
    public static class MemoryStore
    {
        static MemoryList list;
        static string FilePath => Path.Combine(Application.persistentDataPath, "memory.json");

        static void Load()
        {
            if (list != null) return;
            try { list = File.Exists(FilePath) ? JsonUtility.FromJson<MemoryList>(File.ReadAllText(FilePath)) : null; }
            catch (Exception e) { Debug.LogWarning("MemoryStore load failed: " + e.Message); }
            if (list == null || list.items == null) list = new MemoryList();
        }

        static void Save() { File.WriteAllText(FilePath, JsonUtility.ToJson(list, true)); }

        /// <summary>The current account's memories (or the guest's), newest first.</summary>
        public static List<MemoryRecord> All
        {
            get
            {
                Load();
                string me = MemoraAccounts.CurrentEmail ?? "";
                return list.items.Where(m => (m.owner ?? "") == me).OrderByDescending(m => m.createdIso).ToList();
            }
        }

        public static void Add(MemoryRecord m) { Load(); list.items.Add(m); Save(); }

        public static void Delete(string id)
        {
            Load();
            var m = list.items.FirstOrDefault(x => x.id == id);
            if (m == null) return;
            try { if (File.Exists(m.mediaPath)) File.Delete(m.mediaPath); } catch (Exception) { }
            list.items.Remove(m);
            Save();
        }
    }
}
