using UnityEditor;
using UnityEngine;

namespace EscapeRoom.Editor
{
    /// <summary>맵의 그림, 모델, 소리를 모바일에 맞게 가져온다.</summary>
    sealed class MapImport : AssetPostprocessor
    {
        const string Maps = "Assets/_Project/Maps/";

        /// <summary>맵 폴더 바로 아래의 어느 폴더에 있는지 본다.</summary>
        bool In(string sub)
        {
            if (!assetPath.StartsWith(Maps)) return false;
            string[] parts = assetPath.Substring(Maps.Length).Split('/');
            return parts.Length > 2 && parts[1] == sub;
        }

        public override uint GetVersion() => 5;

        void OnPreprocessTexture()
        {
            if (!In("Textures")) return;
            var t = (TextureImporter)assetImporter;
            bool normal = assetPath.EndsWith("_nor.jpg"), mask = assetPath.EndsWith("_mask.png") || assetPath.EndsWith("_spec.png");
            t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.sRGBTexture = !normal && !mask;
            t.mipmapEnabled = !assetPath.Contains("sky_"); // 하늘은 좌우가 만나는 곳에서 밉맵 때문에 줄이 생긴다.
            t.streamingMipmaps = false;
            t.maxTextureSize = 2048;
            t.alphaIsTransparency = !normal && !mask && assetPath.EndsWith(".png");
            t.anisoLevel = assetPath.Contains("herringbone") || assetPath.Contains("rug") || assetPath.Contains("floor_tiles") || assetPath.Contains("oak_wood") || assetPath.Contains("notes_") || assetPath.Contains("hinoki") || assetPath.Contains("snow_") || assetPath.Contains("clue") ? 6 : 2;
            t.wrapMode = assetPath.Contains("night") || assetPath.Contains("sky_") || assetPath.Contains("halo") || assetPath.Contains("ivy") || assetPath.Contains("hedge") || assetPath.Contains("tree_") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            t.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android", overridden = true, maxTextureSize = 2048,
                format = normal || mask ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6, compressionQuality = 50,
            });
        }

        void OnPreprocessModel()
        {
            if (!In("Models")) return;
            var m = (ModelImporter)assetImporter;
            m.importAnimation = m.importCameras = m.importLights = m.importBlendShapes = false;
            m.animationType = ModelImporterAnimationType.None;
            m.isReadable = false;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.CalculateMikk;
            m.generateSecondaryUV = true;
            m.secondaryUVMarginMethod = ModelImporterSecondaryUVMarginMethod.Calculate;
            m.secondaryUVMinLightmapResolution = 24;
            m.meshCompression = ModelImporterMeshCompression.Low;
        }

        void OnPreprocessAudio()
        {
            if (!In("Audio")) return;
            var a = (AudioImporter)assetImporter;
            bool voice = assetPath.Contains("/Voice/"), shot = assetPath.Contains("/Sfx/") && !assetPath.EndsWith("/night.ogg");
            a.forceToMono = voice || shot;
            a.loadInBackground = !voice && !shot;
            AudioImporterSampleSettings s = a.defaultSampleSettings;
            s.loadType = voice || shot ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = voice ? 0.6f : 0.7f;
            s.preloadAudioData = voice || shot;
            a.defaultSampleSettings = s;
        }
    }
}
