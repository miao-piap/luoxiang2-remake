using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using Luo2.UI;

namespace Luo2.Editor
{
    /// <summary>
    /// First-batch audit fix: cheat panel and smoke verifier must not ship in
    /// release builds. The scene is baked in the editor (where both are
    /// needed), so strip them from the build scene unless this is a
    /// Development build or LUO2_TEST_BUILD is defined. Both types are also
    /// wholly #if'd out of release players, so this strip is what keeps the
    /// baked scene free of missing-script components there.
    /// </summary>
    public sealed class ReleaseStripProcessor : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null) return; // editor play mode: keep everything
            bool development = (report.summary.options & BuildOptions.Development) != 0;
            string defines = PlayerSettings.GetScriptingDefineSymbols(
                NamedBuildTarget.FromBuildTargetGroup(
                    BuildPipeline.GetBuildTargetGroup(report.summary.platform))) ?? "";
            bool testBuild = Array.Exists(
                defines.Split(';'), d => d.Trim() == "LUO2_TEST_BUILD");
            if (development || testBuild) return;

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var cheat in root.GetComponentsInChildren<TestCheatPanelView>(true))
                {
                    Debug.Log($"[ReleaseStrip] Removing cheat panel {cheat.gameObject.name} from release build.");
                    UnityEngine.Object.DestroyImmediate(cheat.gameObject);
                }
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                {
                    if (child != null && child.name == "TestCheatRoot")
                    {
                        Debug.Log("[ReleaseStrip] Removing baked TestCheatRoot from release build.");
                        UnityEngine.Object.DestroyImmediate(child.gameObject);
                    }
                }
                foreach (var verifier in root.GetComponentsInChildren<AutoSmokeVerifier>(true))
                {
                    Debug.Log($"[ReleaseStrip] Removing smoke verifier from {verifier.gameObject.name} in release build.");
                    UnityEngine.Object.DestroyImmediate(verifier);
                }
            }
        }
    }
}
