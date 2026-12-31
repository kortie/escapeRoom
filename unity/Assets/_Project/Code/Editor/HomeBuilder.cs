using System.Collections.Generic;
using System.Linq;
using EscapeRoom.Content;
using EscapeRoom.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace EscapeRoom.Editor
{
    /// <summary>앱의 첫 화면과 맵 목록을 만든다. 맵을 늘릴 때는 Maps에 한 줄만 더한다.</summary>
    static class HomeBuilder
    {
        public const string ScenePath = "Assets/_Project/Shared/Home/Home.unity", CatalogPath = "Assets/_Project/Shared/Home/Maps.asset";
        const string Pictures = "Assets/_Project/Shared/Home/";

        /// <summary>출시할 맵. 화면에 이 순서로 나온다. pack이 있는 맵은 출시본에서 따로 내려받는다.</summary>
        public static readonly (string map, string scene, string pack, int megabytes)[] Maps =
        {
            (MansionScene.MapPath, MansionScene.ScenePath, "", 0),
            (KitchenScene.MapPath, KitchenScene.ScenePath, "KitchenPack", 50),
            (NewYearScene.MapPath, NewYearScene.ScenePath, "NewYearPack", 56),
        };

        public static IEnumerable<string> Scenes => new[] { ScenePath }.Concat(Maps.Select(m => m.scene));

        [MenuItem("Escape Room/첫 화면 다시 만들기")]
        public static void Build()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<MapCatalog>(CatalogPath);
            if (!catalog)
            {
                catalog = ScriptableObject.CreateInstance<MapCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.maps = Maps.Select(m =>
            {
                var map = AssetDatabase.LoadAssetAtPath<MapDefinition>(m.map);
                return new MapCard
                {
                    id = map.id, title = map.title, summary = map.summary, spookiness = map.spookiness,
                    scene = System.IO.Path.GetFileNameWithoutExtension(m.scene), picture = AssetDatabase.LoadAssetAtPath<Texture2D>(Pictures + map.id + ".jpg"),
                    pack = m.pack, packMegabytes = m.megabytes,
                };
            }).ToList();
            EditorUtility.SetDirty(catalog);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var eye = new GameObject("Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = Color.black;
            eye.cullingMask = 0;
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var canvas = new GameObject("Home", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(HomeScreen));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            SceneKit.Set(canvas.GetComponent<HomeScreen>(), ("font", SceneKit.Font), ("catalog", catalog), ("uiInput", events.GetComponent<InputSystemUIInputModule>()), ("credits", AssetDatabase.LoadAssetAtPath<TextAsset>(Pictures + "credits.txt")));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = Scenes.Select(s => new EditorBuildSettingsScene(s, true)).ToArray();
            AssetDatabase.SaveAssets();
        }
    }
}
