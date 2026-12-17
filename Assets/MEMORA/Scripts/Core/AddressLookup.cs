using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;

namespace Memora
{
    /// <summary>Turns GPS coordinates into a readable address using OpenStreetMap Nominatim (the only online service used).</summary>
    public static class AddressLookup
    {
        [Serializable] class Reply { public string display_name; }

        public static IEnumerator Fetch(double lat, double lon, Action<string> done)
        {
            string url = "https://nominatim.openstreetmap.org/reverse?format=jsonv2&lat=" +
                         lat.ToString(CultureInfo.InvariantCulture) + "&lon=" + lon.ToString(CultureInfo.InvariantCulture);
            using (var req = UnityWebRequest.Get(url))
            {
                req.SetRequestHeader("User-Agent", "MEMORA/0.1 (student project)"); // Nominatim requires an identifying header
                req.timeout = 10;
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success) { done(null); yield break; }
                string name = null;
                try { name = JsonUtility.FromJson<Reply>(req.downloadHandler.text).display_name; } catch (Exception) { }
                done(name);
            }
        }
    }
}
