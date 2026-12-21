// Shipped editor helper (Editor-only assembly): switches the kit's materials and demo scenes between the Built-in
// Render Pipeline (default) and URP by importing Pipelines/F03_URP_Materials.unitypackage or
// Pipelines/F03_BuiltIn_Materials.unitypackage (same GUIDs, so prefabs and scenes keep their references).
// When a URP project still has the Built-in (Standard) materials it asks once per project; never in batch mode.
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AtlasKits.ResearchFacilityLab.EditorTools
{
    [InitializeOnLoad]
    static class AtlasKitPipelines
    {
        const string ID = "F03";
        const string MenuRoot = "Tools/Atlas Kits/ResearchFacilityLab/";

        static AtlasKitPipelines()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += AskOnce;
        }

        static string Pkg(string which)
        {
            foreach (var g in AssetDatabase.FindAssets(ID + "_" + which + "_Materials"))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (p.EndsWith(".unitypackage")) return p;
            }
            return null;
        }

        static bool UrpActive()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            return rp != null && rp.GetType().Name.Contains("Universal");
        }

        static bool KitUsesStandard()
        {
            var pkg = Pkg("URP"); if (pkg == null) return false;
            string kit = Path.GetDirectoryName(Path.GetDirectoryName(pkg)).Replace("\\", "/");
            foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { kit + "/Materials" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
                if (m != null && m.shader != null) return m.shader.name == "Standard";
            }
            return false;
        }

        static void AskOnce()
        {
            string key = "AtlasKits." + ID + ".urpAsked." + Application.dataPath;
            if (EditorPrefs.GetBool(key, false) || !UrpActive() || !KitUsesStandard()) return;
            EditorPrefs.SetBool(key, true);
            if (EditorUtility.DisplayDialog("Atlas Kits " + ID,
                "This project uses URP, the kit materials are Built-in (Standard) and render pink in URP.\n\n" +
                "Import the URP materials and demo scenes now (Pipelines/" + ID + "_URP_Materials.unitypackage)?\n" +
                "Later: menu " + MenuRoot + "Use URP Materials.", "Import URP materials", "Later"))
                UseUrp();
        }

        [MenuItem(MenuRoot + "Use URP Materials")]
        static void UseUrp() { var p = Pkg("URP"); if (p != null) AssetDatabase.ImportPackage(p, false); else Debug.LogWarning(ID + "_URP_Materials.unitypackage not found"); }

        [MenuItem(MenuRoot + "Use Built-in Materials")]
        static void UseBuiltIn() { var p = Pkg("BuiltIn"); if (p != null) AssetDatabase.ImportPackage(p, false); else Debug.LogWarning(ID + "_BuiltIn_Materials.unitypackage not found"); }
    }
}
