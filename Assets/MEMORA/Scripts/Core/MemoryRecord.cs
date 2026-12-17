using System;
using System.Collections.Generic;
using System.Globalization;

namespace Memora
{
    /// <summary>One saved memory (a photo or a video plus its details).</summary>
    [Serializable]
    public class MemoryRecord
    {
        public string id;
        public string owner;        // email of the account that saved it (empty = guest)
        public string createdIso;   // UTC time, ISO 8601
        public string kind;         // "photo" or "video"
        public string mediaPath;    // file inside the app's private storage
        public string description;
        public bool hasLocation;
        public double latitude;
        public double longitude;
        public string address;

        public DateTime CreatedLocal =>
            DateTime.Parse(createdIso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ToLocalTime();
    }

    [Serializable]
    public class MemoryList
    {
        public List<MemoryRecord> items = new List<MemoryRecord>();
    }
}
