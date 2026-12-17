#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Memora.EditorTools
{
    /// <summary>
    /// Makes sure the shaders the AR cards look up by name are included in phone builds.
    /// Without this, Shader.Find can return null on the phone and the cards are invisible.
    /// </summary>
    [InitializeOnLoad]
    static class MemoraShaders
    {
        static readonly string[] Needed = { "Unlit/Color", "Unlit/Texture", "Sprites/Default" };

        static MemoraShaders() { EditorApplication.delayCall += Run; }

        static void Run()
        {
            var settings = AssetDatabase.LoadAssetAtPath<GraphicsSettings>("ProjectSettings/GraphicsSettings.asset");
            if (settings == null) return;

            var so = new SerializedObject(settings);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            bool changed = false;

            foreach (string name in Needed)
            {
                Shader sh = Shader.Find(name);
                if (sh == null) continue;

                bool present = false;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == sh) { present = true; break; }

                if (!present)
                {
                    list.arraySize++;
                    list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = sh;
                    changed = true;
                    Debug.Log("Memora: added shader to Always Included Shaders: " + name);
                }
            }

            if (changed)
            {
                so.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
            }
        }
    }
}
#endif
