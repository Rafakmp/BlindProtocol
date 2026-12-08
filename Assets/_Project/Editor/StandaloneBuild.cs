using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BlindProtocol.Editor
{
    public static class StandaloneBuild
    {
        private const string Scene = "Assets/Scenes/SampleScene.unity";
        private const string MaterialPath = "Assets/_Project/Resources/BlindProtocol/GreyboxLit.mat";

        [MenuItem("Blind Protocol/Build Windows Test Player")]
        public static void BuildWindows()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int outputIndex = Array.IndexOf(arguments, "-buildOutput");
            string output = outputIndex >= 0 && outputIndex + 1 < arguments.Length
                ? arguments[outputIndex + 1] : "Builds/Windows/BlindProtocol.exe";
            output = Path.GetFullPath(output);
            Directory.CreateDirectory(Path.GetDirectoryName(output));

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene) == null)
                throw new BuildFailedException("The playable SampleScene is missing.");
            EnsureGreyboxMaterial();
            EnsureMissionAssets();
            if (Resources.Load<TMPro.TMP_Settings>("TMP Settings") == null || TMPro.TMP_Settings.defaultFontAsset == null)
                throw new BuildFailedException("TextMeshPro settings/default font must be present for readable runtime UI.");

            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            AssetDatabase.SaveAssets();

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            BuildSummary summary = report.summary;
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(output), "BUILD_RESULT.json"),
                JsonUtility.ToJson(new BuildReceipt
                {
                    result = summary.result.ToString(),
                    unityVersion = Application.unityVersion,
                    builtUtc = DateTime.UtcNow.ToString("O"),
                    executable = Path.GetFileName(output),
                    scene = Scene,
                    bytes = summary.totalSize,
                    errors = summary.totalErrors,
                    warnings = summary.totalWarnings,
                    durationSeconds = summary.totalTime.TotalSeconds
                }, true));
            foreach (BuildStepMessage message in report.steps.SelectMany(step => step.messages)
                         .Where(message => message.type == LogType.Error || message.type == LogType.Exception))
                Debug.LogError(message.content);
            if (summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Windows build failed: " + summary.result);
            Debug.Log("[Blind Protocol] Windows test build ready: " + output);
        }

        private static void EnsureGreyboxMaterial()
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) != null) return;
            string parent = "Assets/_Project";
            foreach (string folder in new[] { "Resources", "BlindProtocol" })
            {
                if (!AssetDatabase.IsValidFolder(parent + "/" + folder)) AssetDatabase.CreateFolder(parent, folder);
                parent += "/" + folder;
            }
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new BuildFailedException("URP Lit shader is missing.");
            Material material = new(shader) { name = "GreyboxLit", color = Color.white };
            material.SetFloat("_Smoothness", .22f);
            AssetDatabase.CreateAsset(material, MaterialPath);
        }

        private static void EnsureMissionAssets()
        {
            const string root = "Assets/_Project/Resources/BlindProtocol/";
            var laboratory = AssetDatabase.LoadAssetAtPath<BlindProtocol.Core.LaboratoryContent>(root + "Laboratory.asset");
            if (laboratory == null)
            {
                laboratory = ScriptableObject.CreateInstance<BlindProtocol.Core.LaboratoryContent>();
                laboratory.InitializeDefault();
                AssetDatabase.CreateAsset(laboratory, root + "Laboratory.asset");
            }
            laboratory.CreateLayout();
            var mission = AssetDatabase.LoadAssetAtPath<BlindProtocol.Core.MissionConfiguration>(root + "Mission.asset");
            if (mission == null)
            {
                mission = ScriptableObject.CreateInstance<BlindProtocol.Core.MissionConfiguration>();
                AssetDatabase.CreateAsset(mission, root + "Mission.asset");
            }
            foreach (BlindProtocol.Core.MissionDifficulty difficulty in Enum.GetValues(typeof(BlindProtocol.Core.MissionDifficulty))) mission.GetProfile(difficulty);
            mission.CreateRecipes();
        }

        [Serializable]
        private sealed class BuildReceipt
        {
            public string result, unityVersion, builtUtc, executable, scene;
            public ulong bytes;
            public int errors, warnings;
            public double durationSeconds;
        }
    }
}
