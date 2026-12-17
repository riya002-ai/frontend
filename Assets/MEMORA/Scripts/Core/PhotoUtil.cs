using System;
using System.IO;
using UnityEngine;

namespace Memora
{
    public static class PhotoUtil
    {
        /// <summary>Copies a captured file into the app's private storage and returns the new path.</summary>
        public static string CopyIntoApp(string sourcePath, string extension)
        {
            string dst = Path.Combine(Application.persistentDataPath, Guid.NewGuid().ToString("N") + extension);
            File.Copy(sourcePath, dst, true);
            return dst;
        }

        public static Texture2D LoadTexture(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            var tex = new Texture2D(2, 2);
            return tex.LoadImage(File.ReadAllBytes(path)) ? tex : null;
        }
    }
}
