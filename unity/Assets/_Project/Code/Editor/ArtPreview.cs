using System;
using System.IO;
using EscapeRoom.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EscapeRoom.Editor
{
    /// <summary>플레이하지 않고 각 맵의 정해진 시점을 그림으로 남긴다. ESCAPEROOM_SHOTS에 저장한다.</summary>
    public static class ArtPreview
    {
        static readonly (string scene, (string name, Vector3 at, Vector3 look)[] views)[] Maps =
        {
            (MansionScene.ScenePath, Mansion),
        };

        static (string name, Vector3 at, Vector3 look)[] Mansion => new[]
        {
            ("a_start", new Vector3(0f, 1.5f, 1.2f), new Vector3(-0.3f, 1.45f, 8.9f)), ("b_west", new Vector3(2.6f, 1.5f, 3.4f), new Vector3(-4f, 1.3f, 5.6f)),
            ("c_east", new Vector3(-2.2f, 1.5f, 6.6f), new Vector3(4f, 1.2f, 3.6f)), ("d_south", new Vector3(0.4f, 1.5f, 7.8f), new Vector3(0.6f, 1.3f, 0f)),
            ("e_clock", new Vector3(-1f, 1.815f, 7.97f), new Vector3(-1f, 1.815f, 9f)), ("f_photo", new Vector3(-3.17f, 1.57f, 5.04f), new Vector3(-4f, 1.57f, 5.04f)),
            ("g_study", new Vector3(2f, 1.5f, 9.6f), new Vector3(-0.6f, 1.2f, 15.5f)), ("h_desk", new Vector3(0.6f, 1.5f, 13.4f), new Vector3(-3.6f, 1.0f, 11.8f)),
            ("i_books", new Vector3(0.4f, 1.3f, 14.6f), new Vector3(0.4f, 1.3f, 16f)), ("j_stand", new Vector3(1.9f, 1.5f, 2.6f), new Vector3(3.4f, 0.7f, 1.2f)),
            ("k_studyeast", new Vector3(-1.6f, 1.5f, 11.2f), new Vector3(3.9f, 1.1f, 13.6f)), ("l_diary", new Vector3(-2.8f, 1.35f, 12f), new Vector3(-2.801f, 0.8f, 12f)),
            ("m_frame", new Vector3(-1.6f, 1.5f, 6.6f), new Vector3(-3.05f, 1.6f, 8.9f)), ("n_studydoor", new Vector3(0.3f, 1.5f, 12.4f), new Vector3(-2.9f, 1.2f, 16f)),
            ("o_shop", new Vector3(-2.9f, 1.5f, 16.9f), new Vector3(2.6f, 1.1f, 20.6f)), ("p_shopwest", new Vector3(1.8f, 1.5f, 18.0f), new Vector3(-4f, 1.1f, 20.6f)),
            ("q_shopsouth", new Vector3(-1.2f, 1.5f, 21.2f), new Vector3(1.6f, 1.2f, 16.2f)), ("r_gears", new Vector3(2.18f, 1.75f, 19.25f), new Vector3(3.93f, 1.75f, 19.25f)),
            ("s_yard", new Vector3(2f, 1.5f, 23.4f), new Vector3(-0.6f, 1.8f, 33f)), ("t_yardback", new Vector3(-1.6f, 1.5f, 33.8f), new Vector3(1.4f, 1.9f, 23f)),
            ("u_chimes", new Vector3(4.3f, 1.95f, 31.35f), new Vector3(4.3f, 1.95f, 33.2f)), ("v_fountain", new Vector3(1.2f, 1.5f, 26.2f), new Vector3(0f, 1.1f, 28.6f)),
            ("w_tower", new Vector3(-1.8f, 1.5f, 35.9f), new Vector3(0.3f, 2.3f, 41f)), ("x_towerback", new Vector3(1.6f, 1.5f, 39.8f), new Vector3(-2.6f, 1.4f, 36.6f)),
            ("y_code", new Vector3(0f, 1.42f, 39.95f), new Vector3(0f, 1.36f, 41f)), ("z_crank", new Vector3(0.37f, 2.41f, 37.38f), new Vector3(0.37f, 2.36f, 41f)),
            ("za_moon", new Vector3(-3f, 2.4f, 26f), new Vector3(-13f, 9.5f, 23.8f)), ("zb_bench", new Vector3(-3.2f, 1.5f, 29.2f), new Vector3(-6f, 0.7f, 29.4f)),
        };

        public static void Run()
        {
            string folder = Environment.GetEnvironmentVariable("ESCAPEROOM_SHOTS");
            Directory.CreateDirectory(folder);
            ShaderUtil.allowAsyncCompilation = false;
            string only = Environment.GetEnvironmentVariable("ESCAPEROOM_MAP");
            foreach ((string scene, (string name, Vector3 at, Vector3 look)[] views) in Maps)
            {
                if (!string.IsNullOrEmpty(only) && Path.GetFileNameWithoutExtension(scene) != only) continue;
                EditorSceneManager.OpenScene(scene);
                // 장면을 열면 참조가 없는 물체가 지워지므로 그 뒤에 만든다.
                var target = new RenderTexture(1560, 960, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                // 문을 열고, 겹쳐 놓인 문양은 하나만 남긴다.
                foreach (FactMover door in UnityEngine.Object.FindObjectsByType<FactMover>(FindObjectsInactive.Exclude))
                {
                    var so = new SerializedObject(door);
                    door.transform.localPosition += so.FindProperty("openOffset").vector3Value;
                    door.transform.localRotation *= Quaternion.Euler(so.FindProperty("openEuler").vector3Value);
                }
                foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
                    if (t.name is "Note0" or "Note1" or "Note2") t.gameObject.SetActive(false);
                // 순한 모드와 엔딩의 색은 게임에서만 켜진다.
                foreach (UnityEngine.Rendering.Volume v in UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Exclude))
                    if (v.name is "Gentle" or "Wake") v.weight = 0f;
                Camera cam = Camera.main;
                cam.targetTexture = target;
                foreach ((string name, Vector3 at, Vector3 look) in views)
                {
                    cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at, name == "l_diary" ? Vector3.left : Vector3.up));
                    cam.Render(); cam.Render(); // 첫 그림은 후처리와 반사가 준비되기 전일 수 있다.
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                    File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
                }
                cam.targetTexture = null;
            }
            RenderTexture.active = null;
            Debug.Log("미리보기를 저장했습니다: " + folder);
        }
    }
}
