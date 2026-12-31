using UnityEditor;
using UnityEngine;

namespace EscapeRoom.Editor
{
    /// <summary>맵 1의 그림, 모델, 소리를 모바일에 맞게 가져온다.</summary>
    sealed class MansionImport : AssetPostprocessor
    {
        const string Folder = MansionScene.Folder;

        bool In(string sub) => assetPath.StartsWith(Folder + "/" + sub + "/");
        public override uint GetVersion() => 2;

        void OnPreprocessTexture()
        {
            if (!In("Textures")) return;
            var t = (TextureImporter)assetImporter;
            bool normal = assetPath.EndsWith("_nor.jpg"), mask = assetPath.EndsWith("_mask.png") || assetPath.EndsWith("_spec.png");
            t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.sRGBTexture = !normal && !mask;
            t.mipmapEnabled = true;
            t.streamingMipmaps = false;
            t.maxTextureSize = 2048;
            t.anisoLevel = assetPath.Contains("herringbone") || assetPath.Contains("rug") ? 6 : 2;
            t.wrapMode = assetPath.Contains("night") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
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
            if (!assetPath.StartsWith(Folder + "/Audio/")) return;
            var a = (AudioImporter)assetImporter;
            bool voice = assetPath.Contains("/Voice/");
            a.forceToMono = voice;
            a.loadInBackground = !voice;
            AudioImporterSampleSettings s = a.defaultSampleSettings;
            s.loadType = voice ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = voice ? 0.6f : 0.7f;
            s.preloadAudioData = voice;
            a.defaultSampleSettings = s;
        }
    }
}
