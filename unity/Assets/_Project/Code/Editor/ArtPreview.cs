using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EscapeRoom.Editor
{
    /// <summary>플레이하지 않고 맵 1의 정해진 시점을 그림으로 남긴다. ESCAPEROOM_SHOTS에 저장한다.</summary>
    public static class ArtPreview
    {
        static readonly (string name, Vector3 at, Vector3 look)[] Views =
        {
            ("a_start", new Vector3(0f, 1.5f, 1.2f), new Vector3(-0.3f, 1.45f, 8.9f)), ("b_west", new Vector3(2.6f, 1.5f, 3.4f), new Vector3(-4f, 1.3f, 5.6f)),
            ("c_east", new Vector3(-2.2f, 1.5f, 6.6f), new Vector3(4f, 1.2f, 3.6f)), ("d_south", new Vector3(0.4f, 1.5f, 7.8f), new Vector3(0.6f, 1.3f, 0f)),
            ("e_clock", new Vector3(-1f, 1.815f, 7.97f), new Vector3(-1f, 1.815f, 9f)), ("f_photo", new Vector3(-3.17f, 1.57f, 5.04f), new Vector3(-4f, 1.57f, 5.04f)),
            ("g_study", new Vector3(2f, 1.5f, 9.6f), new Vector3(-0.6f, 1.2f, 15.5f)), ("h_desk", new Vector3(0.6f, 1.5f, 13.4f), new Vector3(-3.6f, 1.0f, 11.8f)),
            ("i_books", new Vector3(0.4f, 1.3f, 14.6f), new Vector3(0.4f, 1.3f, 16f)), ("j_stand", new Vector3(1.9f, 1.5f, 2.6f), new Vector3(3.4f, 0.7f, 1.2f)),
            ("k_studyeast", new Vector3(-1.6f, 1.5f, 11.2f), new Vector3(3.9f, 1.1f, 13.6f)), ("l_diary", new Vector3(-2.8f, 1.35f, 12f), new Vector3(-2.801f, 0.8f, 12f)),
        };

        public static void Run()
        {
            string folder = Environment.GetEnvironmentVariable("ESCAPEROOM_SHOTS");
            Directory.CreateDirectory(folder);
            EditorSceneManager.OpenScene(MansionScene.ScenePath);
            ShaderUtil.allowAsyncCompilation = false;
            Camera cam = Camera.main;
            var target = new RenderTexture(1560, 960, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            foreach ((string name, Vector3 at, Vector3 look) in Views)
            {
                cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at, name == "l_diary" ? Vector3.left : Vector3.up));
                cam.targetTexture = target;
                cam.Render(); cam.Render(); // 첫 그림은 후처리와 반사가 준비되기 전일 수 있다.
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            }
            cam.targetTexture = null;
            RenderTexture.active = null;
            Debug.Log("미리보기를 저장했습니다: " + folder);
        }
    }
}
