using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;

namespace Memora
{
    [Serializable]
    public class Account
    {
        public string email;
        public string name;
        public string salt;   // random, base64
        public string hash;   // PBKDF2 of the password, base64 (the password itself is never stored)
    }

    [Serializable]
    class AccountList { public List<Account> items = new List<Account>(); }

    /// <summary>
    /// Local accounts stored on this phone only (accounts.json). There is no server, so an account
    /// exists only on the phone where it was created. For real cloud accounts, replace this class
    /// with a backend such as Firebase Authentication.
    /// </summary>
    public static class MemoraAccounts
    {
        const string SessionKey = "memora.session";
        const int Iterations = 20000;
        static AccountList list;
        static string FilePath => Path.Combine(Application.persistentDataPath, "accounts.json");

        static void Load()
        {
            if (list != null) return;
            try { list = File.Exists(FilePath) ? JsonUtility.FromJson<AccountList>(File.ReadAllText(FilePath)) : null; }
            catch (Exception e) { Debug.LogWarning("Accounts load failed: " + e.Message); }
            if (list == null || list.items == null) list = new AccountList();
        }

        static void Save() { File.WriteAllText(FilePath, JsonUtility.ToJson(list, true)); }

        /// <summary>The signed-in account, or null when using the app as a guest.</summary>
        public static Account Current
        {
            get
            {
                string email = PlayerPrefs.GetString(SessionKey, "");
                if (email.Length == 0) return null;
                Load();
                return list.items.FirstOrDefault(a => a.email == email);
            }
        }

        public static string CurrentEmail { get { var a = Current; return a == null ? null : a.email; } }

        /// <summary>Creates an account and signs in. Returns an error message, or null on success.</summary>
        public static string Register(string name, string email, string password)
        {
            name = (name ?? "").Trim();
            email = Normalize(email);
            if (name.Length == 0) return "Please enter your name.";
            if (!LooksLikeEmail(email)) return "Enter a valid email address.";
            if ((password ?? "").Length < 8) return "Use at least 8 characters for your password.";
            Load();
            if (list.items.Any(a => a.email == email)) return "An account with this email already exists. Try signing in.";
            byte[] salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            string saltB64 = Convert.ToBase64String(salt);
            list.items.Add(new Account { email = email, name = name, salt = saltB64, hash = Hash(password, saltB64) });
            Save();
            StartSession(email);
            return null;
        }

        /// <summary>Signs in. Returns an error message, or null on success.</summary>
        public static string SignIn(string email, string password)
        {
            email = Normalize(email);
            if (!LooksLikeEmail(email) || string.IsNullOrEmpty(password)) return "Enter your email and password.";
            Load();
            var acc = list.items.FirstOrDefault(a => a.email == email);
            if (acc == null || !SameText(acc.hash, Hash(password, acc.salt))) return "Incorrect email or password.";
            StartSession(email);
            return null;
        }

        public static void SignOut() { PlayerPrefs.DeleteKey(SessionKey); PlayerPrefs.Save(); }

        static void StartSession(string email) { PlayerPrefs.SetString(SessionKey, email); PlayerPrefs.Save(); }
        static string Normalize(string email) { return (email ?? "").Trim().ToLowerInvariant(); }

        static bool LooksLikeEmail(string e)
        {
            int at = e.IndexOf('@');
            return at > 0 && e.IndexOf('.', at) > at + 1 && !e.EndsWith(".") && !e.Contains(" ");
        }

        static string Hash(string password, string saltB64)
        {
            using (var kdf = new Rfc2898DeriveBytes(password, Convert.FromBase64String(saltB64), Iterations, HashAlgorithmName.SHA256))
                return Convert.ToBase64String(kdf.GetBytes(32));
        }

        static bool SameText(string a, string b)   // constant-time comparison
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }
}
