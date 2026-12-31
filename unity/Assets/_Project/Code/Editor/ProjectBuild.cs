using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EscapeRoom.Content;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace EscapeRoom.Editor
{
    /// <summary>명령줄에서 프로젝트를 설정하고 Android 개발용 APK를 만든다.</summary>
    public static class ProjectBuild
    {
        public static void Setup()
        {
            PlayerSettings.companyName = "EscapeRoom";
            PlayerSettings.productName = "방탈출";
            PlayerSettings.bundleVersion = "0.1.0";
            NamedBuildTarget android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, "com.escaperoom.game"); // 잠정. 스토어 등록 전에 확정한다.
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)29;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.resizeableActivity = true; // 폴더블을 접고 펼 때 화면을 다시 맞춘다.
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.enableFrameTimingStats = true; // 폰에서 GPU 시간을 잰다.
            // ESCAPEROOM_MAP에 맵 이름을 주면 그 맵만 다시 만든다. 조명을 굽는 데 오래 걸리기 때문이다.
            string only = Environment.GetEnvironmentVariable("ESCAPEROOM_MAP");
            foreach ((string name, Action build) in new (string, Action)[] { ("Mansion", MansionScene.Build), ("Kitchen", KitchenScene.Build) })
                if (string.IsNullOrEmpty(only) || only == name) build();
            HomeBuilder.Build();
            AssetDatabase.SaveAssets();
        }

        public static void BuildAndroid()
        {
            List<string> errors = HomeBuilder.Maps.SelectMany(m => MapValidator.Validate(AssetDatabase.LoadAssetAtPath<MapDefinition>(m.map))).ToList();
            if (errors.Count > 0) throw new BuildFailedException(string.Join("\n", errors));

            string output = Environment.GetEnvironmentVariable("ESCAPEROOM_APK") ?? "Builds/escaperoom-dev.apk";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = HomeBuilder.Scenes.ToArray(),
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.Development,
            });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Android 빌드 실패: " + report.summary.result);
            Debug.Log($"APK: {output} ({new FileInfo(output).Length / 1048576f:0.0} MB)");
        }
    }
}
