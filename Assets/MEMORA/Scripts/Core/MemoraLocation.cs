using System;
using System.Collections;
using UnityEngine;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

namespace Memora
{
    /// <summary>Asks for location permission and keeps the latest GPS position.</summary>
    public class MemoraLocation : MonoBehaviour
    {
        public bool HasFix { get; private set; }
        public double Lat { get; private set; }
        public double Lon { get; private set; }

        public void Begin() { StartCoroutine(Run()); }

        IEnumerator Run()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
            {
                Permission.RequestUserPermission(Permission.FineLocation);
                float waited = 0f;
                while (!Permission.HasUserAuthorizedPermission(Permission.FineLocation) && waited < 20f)
                {
                    waited += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
#endif
            if (!Input.location.isEnabledByUser) yield break;
            Input.location.Start(5f, 5f);
            int wait = 20;
            while (Input.location.status == LocationServiceStatus.Initializing && wait-- > 0)
                yield return new WaitForSeconds(1f);
            while (true)
            {
                if (Input.location.status == LocationServiceStatus.Running)
                {
                    var d = Input.location.lastData;
                    Lat = d.latitude; Lon = d.longitude; HasFix = true;
                }
                yield return new WaitForSeconds(5f);
            }
        }

        /// <summary>Distance between two GPS points in metres (haversine).</summary>
        public static double DistanceMeters(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371000.0;
            double dLat = (lat2 - lat1) * Math.PI / 180.0, dLon = (lon2 - lon1) * Math.PI / 180.0;
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0) *
                       Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }
    }
}
