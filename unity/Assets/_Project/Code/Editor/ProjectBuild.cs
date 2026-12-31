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
        /// <summary>설정과 첫 화면만 다시 만든다. 맵은 건드리지 않는다.</summary>
        public static void Configure()
        {
            ApplySettings();
            HomeBuilder.Build();
            AssetDatabase.SaveAssets();
        }

        static void ApplySettings()
        {
            PlayerSettings.companyName = "juanstudio";
            PlayerSettings.productName = "방탈출";
            PlayerSettings.bundleVersion = "1.1";
            NamedBuildTarget android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, "com.juanstudio.escapeRoom");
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
            PlayerSettings.Android.bundleVersionCode = 2;
            SetIcon(android);
            SetSplash();
        }

        static void SetIcon(NamedBuildTarget android)
        {
            Texture2D Load(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Shared/Home/" + name + ".png");
            Texture2D back = Load("icon_back"), front = Load("icon_front"), whole = Load("icon");
            foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(android))
            {
                PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(android, kind);
                foreach (PlatformIcon icon in icons)
                    if (icon.minLayerCount >= 2) icon.SetTextures(back, front); else icon.SetTexture(whole);
                PlayerSettings.SetPlatformIcons(android, kind, icons);
            }
        }

        /// <summary>제작자 로고를 2초 보여 준다.</summary>
        static void SetSplash()
        {
            const string path = "Assets/_Project/Shared/Home/splash.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            PlayerSettings.SplashScreen.show = true;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static;
            PlayerSettings.SplashScreen.backgroundColor = new Color(0.063f, 0.071f, 0.102f);
            PlayerSettings.SplashScreen.overlayOpacity = 0f;
            PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(2f, AssetDatabase.LoadAssetAtPath<Sprite>(path)) };
        }

        public static void Setup()
        {
            ApplySettings();
            // ESCAPEROOM_MAP에 맵 이름을 주면 그 맵만 다시 만든다. 조명을 굽는 데 오래 걸리기 때문이다.
            string only = Environment.GetEnvironmentVariable("ESCAPEROOM_MAP");
            foreach ((string name, Action build) in new (string, Action)[] { ("Mansion", MansionScene.Build), ("Kitchen", KitchenScene.Build), ("NewYear", NewYearScene.Build) })
                if (string.IsNullOrEmpty(only) || only == name) build();
            HomeBuilder.Build();
            AssetDatabase.SaveAssets();
        }

        public static void BuildAndroid()
        {
            CheckMaps();
            string output = Environment.GetEnvironmentVariable("ESCAPEROOM_APK") ?? "Builds/escaperoom-dev.apk";
            EditorUserBuildSettings.buildAppBundle = false;
            Run(new BuildPlayerOptions { scenes = HomeBuilder.Scenes.ToArray(), locationPathName = output, target = BuildTarget.Android, options = BuildOptions.Development });
        }

        /// <summary>스토어에 올릴 AAB. pack이 있는 맵은 씬 대신 에셋 팩으로 넣어 필요할 때 내려받는다.
        /// 서명 키는 ESCAPEROOM_KEYSTORE, ESCAPEROOM_KEYSTORE_PASS, ESCAPEROOM_KEY, ESCAPEROOM_KEY_PASS로 준다. 없으면 시험용 키로 서명한다.</summary>
        public static void BuildRelease()
        {
            CheckMaps();
            string output = Environment.GetEnvironmentVariable("ESCAPEROOM_AAB") ?? "Builds/escaperoom.aab";
            string manifest = BuildPacks();
            string keystore = Environment.GetEnvironmentVariable("ESCAPEROOM_KEYSTORE");
            PlayerSettings.Android.useCustomKeystore = !string.IsNullOrEmpty(keystore);
            if (PlayerSettings.Android.useCustomKeystore)
            {
                PlayerSettings.Android.keystoreName = keystore;
                PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("ESCAPEROOM_KEYSTORE_PASS");
                PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("ESCAPEROOM_KEY");
                PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("ESCAPEROOM_KEY_PASS");
            }
            if (int.TryParse(Environment.GetEnvironmentVariable("ESCAPEROOM_VERSION_CODE"), out int code)) PlayerSettings.Android.bundleVersionCode = code;
            EditorUserBuildSettings.buildAppBundle = true;
            try
            {
                Run(new BuildPlayerOptions
                {
                    scenes = new[] { HomeBuilder.ScenePath }.Concat(HomeBuilder.Maps.Where(m => m.pack == "").Select(m => m.scene)).ToArray(),
                    locationPathName = output,
                    target = BuildTarget.Android,
                    assetBundleManifestPath = manifest, // 팩에만 있는 맵이 쓰는 코드를 지우지 않게 한다.
                });
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = false;
                AssetDatabase.DeleteAsset(Packs);
            }
        }

        const string Packs = "Assets/_Project/Packs";

        static string BuildPacks()
        {
            const string bundles = "Builds/MapBundles";
            Directory.CreateDirectory(bundles);
            var maps = HomeBuilder.Maps.Where(m => m.pack != "").ToArray();
            if (!BuildPipeline.BuildAssetBundles(bundles, maps.Select(m => new AssetBundleBuild { assetBundleName = m.pack.ToLowerInvariant() + ".bundle", assetNames = new[] { m.scene } }).ToArray(),
                BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode, BuildTarget.Android)) throw new BuildFailedException("맵 묶음을 만들지 못했습니다.");
            foreach (var m in maps)
            {
                string folder = $"{Packs}/{m.pack}.androidpack";
                string assets = folder + "/src/main/assets";
                string bundle = $"{assets}/{Path.GetFileNameWithoutExtension(m.scene)}.bundle";
                if (Directory.Exists(assets)) Directory.Delete(assets, true);
                Directory.CreateDirectory(assets);
                File.Copy($"{bundles}/{m.pack.ToLowerInvariant()}.bundle", bundle, true);
                File.WriteAllText(folder + "/build.gradle", "apply plugin: 'com.android.asset-pack'\n\nassetPack {\n    packName = \"" + m.pack + "\"\n    dynamicDelivery {\n        deliveryType = \"on-demand\"\n    }\n}\n");
                Debug.Log($"맵 팩: {m.pack} ({new FileInfo(bundle).Length / 1048576f:0.0} MB)");
            }
            AssetDatabase.Refresh();
            return $"{bundles}/{Path.GetFileName(bundles)}.manifest";
        }

        static void CheckMaps()
        {
            List<string> errors = HomeBuilder.Maps.SelectMany(m => MapValidator.Validate(AssetDatabase.LoadAssetAtPath<MapDefinition>(m.map))).ToList();
            if (errors.Count > 0) throw new BuildFailedException(string.Join("\n", errors));
        }

        static void Run(BuildPlayerOptions options)
        {
            string output = options.locationPathName;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Android 빌드 실패: " + report.summary.result);
            Debug.Log($"빌드: {output} ({new FileInfo(output).Length / 1048576f:0.0} MB)");
        }
    }
}
