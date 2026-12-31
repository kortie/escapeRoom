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
            (MansionScene.ScenePath, Mansion), (KitchenScene.ScenePath, Kitchen), (NewYearScene.ScenePath, NewYear),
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

        static (string name, Vector3 at, Vector3 look)[] Kitchen => new[]
        {
            ("k01_start", new Vector3(20f, 28.5f, 37.5f), new Vector3(3f, 31f, 39.5f)), ("k02_counter", new Vector3(1f, 28.5f, 30f), new Vector3(22f, 29.5f, 38f)),
            ("k03_scale", new Vector3(3f, 33.6f, 26.4f), new Vector3(3f, 31.2f, 40f)), ("k04_note", new Vector3(7f, 28.5f, 32f), new Vector3(9.4f, 28.4f, 39.2f)),
            ("k05_overlook", new Vector3(10f, 28.5f, 28.4f), new Vector3(34f, 0f, -14f)), ("k06_shelf", new Vector3(-6.4f, 32.7f, 40.4f), new Vector3(-18f, 32.6f, 42.4f)),
            ("k07_spices", new Vector3(-13.15f, 33.9f, 35.4f), new Vector3(-13.15f, 33.3f, 42.4f)), ("k08_shelfout", new Vector3(-13f, 32.7f, 40f), new Vector3(20f, 14f, -20f)),
            ("k09_floor", new Vector3(18f, 1.5f, -13f), new Vector3(36f, 2f, -14f)), ("k10_floorwest", new Vector3(46f, 1.5f, 4f), new Vector3(8f, 4f, -14f)),
            ("k11_robot", new Vector3(39f, 21.5f, -37.5f), new Vector3(39f, 0f, -14.6f)), ("k12_boss", new Vector3(27f, 1.5f, -13.6f), new Vector3(30f, 1.2f, -19f)),
            ("k13_door", new Vector3(40f, 1.5f, -8f), new Vector3(70f, 4f, -6f)), ("k14_garden", new Vector3(61.5f, 1.5f, -6f), new Vector3(80f, 3f, -12f)),
            ("k15_mirrors", new Vector3(62.4f, 14.5f, -25.5f), new Vector3(68.2f, 0f, -6.2f)), ("k16_flower", new Vector3(63f, 1.9f, -15.6f), new Vector3(61f, 2.2f, -12f)),
            ("k17_gardenback", new Vector3(80f, 1.5f, -15f), new Vector3(58f, 8f, 0f)), ("k18_bench", new Vector3(-24f, 23.5f, -5f), new Vector3(-36f, 24f, -1f)),
            ("k19_mix", new Vector3(-34f, 28.1f, -12.4f), new Vector3(-34f, 24.1f, -2.4f)), ("k20_aunt", new Vector3(-29.8f, 23.5f, -2.6f), new Vector3(-29.3f, 23.2f, 1.4f)),
            ("k21_recipe", new Vector3(-40.4f, 24f, -1.75f), new Vector3(-40.4f, 24f, 1.5f)), ("k22_clock", new Vector3(0f, 40f, 10f), new Vector3(0f, 58f, 45f)),
            ("k23_wide", new Vector3(-20f, 50f, -40f), new Vector3(20f, 16f, 20f)), ("k24_benchback", new Vector3(-43f, 23.5f, -9f), new Vector3(-20f, 24f, 4f)),
        };

        static (string name, Vector3 at, Vector3 look)[] NewYear => new[]
        {
            ("n01_start", new Vector3(1.6f, 1.5f, 1f), new Vector3(-2.2f, 1.1f, 5.6f)), ("n02_roomback", new Vector3(-1f, 1.5f, 6.2f), new Vector3(3f, 1.2f, 0.6f)),
            ("n03_dolls", new Vector3(-2.4f, 1.62f, 4.62f), new Vector3(-2.4f, 1.36f, 6.7f)), ("n04_sheep", new Vector3(-0.9f, 1.5f, 2.2f), new Vector3(-2.7f, 0.4f, 3.7f)),
            ("n05_kitchen", new Vector3(4.6f, 1.5f, 1.2f), new Vector3(9.2f, 1f, 5f)), ("n06_stove", new Vector3(7.28f, 1.82f, 4.1f), new Vector3(8.95f, 1.02f, 4.1f)),
            ("n07_kitchennorth", new Vector3(8f, 1.5f, 2f), new Vector3(5.4f, 0.9f, 6.6f)), ("n08_kitchensouth", new Vector3(7.6f, 1.5f, 5.6f), new Vector3(6.2f, 0.7f, 0.3f)),
            ("n09_yardout", new Vector3(1.1f, 1.5f, 7.6f), new Vector3(1.6f, 1.6f, 20f)), ("n10_yardwest", new Vector3(3f, 1.5f, 9f), new Vector3(-7f, 1.1f, 13.6f)),
            ("n11_yardeast", new Vector3(0f, 1.5f, 9.4f), new Vector3(10f, 1f, 13f)), ("n12_bells", new Vector3(-4.4f, 1.86f, 14.35f), new Vector3(-4.4f, 1.98f, 16.6f)),
            ("n13_gate", new Vector3(2.2f, 1.5f, 15.6f), new Vector3(2.4f, 1.5f, 20f)), ("n14_lock", new Vector3(4.42f, 1.36f, 18.76f), new Vector3(4.42f, 1.30f, 19.68f)),
            ("n15_house", new Vector3(3f, 1.5f, 18.6f), new Vector3(0f, 1.7f, 7f)), ("n16_hill", new Vector3(2.2f, 1.5f, 21f), new Vector3(2.6f, 1.9f, 30f)),
            ("n17_fire", new Vector3(-2.7f, 1.42f, 25.35f), new Vector3(-2.7f, 1.16f, 27.6f)), ("n18_bell", new Vector3(3.2f, 1.5f, 24.2f), new Vector3(6.5f, 1.7f, 28f)),
            ("n19_hillback", new Vector3(4f, 1.5f, 32.6f), new Vector3(1f, 1.6f, 20f)), ("n20_moon", new Vector3(-1f, 1.6f, 22f), new Vector3(8f, 8f, 34f)),
            ("n21_recipe", new Vector3(8.77f, 1.58f, 4.1f), new Vector3(9.72f, 1.58f, 4.1f)), ("n22_note", new Vector3(-0.45f, 1.36f, 18.75f), new Vector3(-0.45f, 1.36f, 19.7f)),
            ("n23_board", new Vector3(-4.35f, 1.42f, 26.81f), new Vector3(-4.35f, 1.42f, 27.76f)), ("n24_wide", new Vector3(11f, 5.5f, 8f), new Vector3(-1f, 0.5f, 16f)),
            ("n25_fireworks", new Vector3(-2.7f, 1.42f, 25.1f), new Vector3(-2.7f, 1.12f, 27.6f)), ("n26_ending", new Vector3(-0.6f, 1.5f, 21.4f), new Vector3(1f, 3.2f, 30f)),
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
                    // 불꽃놀이는 하나씩 터진 순간을 골라 멈춰 둔다.
                    if (name is "n25_fireworks" or "n26_ending")
                        foreach (ParticleSystem p in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include))
                            if (p.name is "Shell" or "Flash") { for (Transform up = p.transform; up; up = up.parent) up.gameObject.SetActive(true); p.useAutoRandomSeed = false; p.randomSeed = 7; p.Simulate(p.main.startDelay.constant + 0.35f + 0.2f * (p.transform.GetSiblingIndex() / 2 % 4), true, true); }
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
