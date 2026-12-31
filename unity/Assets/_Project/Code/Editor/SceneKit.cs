using System;
using System.Collections;
using System.Linq;
using EscapeRoom.App;
using EscapeRoom.Audio;
using EscapeRoom.Content;
using EscapeRoom.Core;
using EscapeRoom.Gameplay;
using EscapeRoom.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace EscapeRoom.Editor
{
    /// <summary>모든 맵의 씬을 만들 때 쓰는 도우미.</summary>
    static class SceneKit
    {
        const string FontPath = "Assets/_Project/Shared/Fonts/NotoSansKR-Medium.otf";
        static Font font;
        public static Font Font => font ? font : font = AssetDatabase.LoadAssetAtPath<Font>(FontPath) ?? throw new InvalidOperationException("글꼴이 없습니다: " + FontPath);

        /// <summary>맵 데이터를 불러오거나 새로 만든다.</summary>
        public static MapDefinition Map(string path)
        {
            var map = AssetDatabase.LoadAssetAtPath<MapDefinition>(path);
            if (map) return map;
            map = ScriptableObject.CreateInstance<MapDefinition>();
            AssetDatabase.CreateAsset(map, path);
            return map;
        }

        public static Transform Group(string name, Transform parent)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        public static Transform View(Transform parent, Vector3 position, Vector3 euler)
        {
            Transform t = Group("View", parent);
            t.localPosition = position;
            t.localRotation = Quaternion.Euler(euler);
            return t;
        }

        public static void Pickup(string name, Transform parent, Vector3 position, string item, string required, string text, Action<Transform> shape, Vector3 tapSize, float range = 2f)
        {
            Transform root = Group(name, parent);
            root.localPosition = position;
            Transform visual = Group("Visual", root);
            shape(visual);
            foreach (Collider c in visual.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
            visual.gameObject.AddComponent<BoxCollider>().size = tapSize; // 작은 물건도 손가락으로 누르기 쉽게
            Set(root.gameObject.AddComponent<PickupItem>(), ("itemId", item), ("requiredFact", required), ("visual", visual.gameObject), ("pickupText", text), ("range", range));
        }

        /// <summary>보이지 않는 충돌체. 겉모습은 MansionArt가 같은 자리에 얹는다.</summary>
        public static GameObject Solid(string name, Transform parent, Vector3 position, Vector3 size)
        {
            GameObject o = Group(name, parent).gameObject;
            o.transform.localPosition = position;
            o.AddComponent<BoxCollider>().size = size;
            return o;
        }

        public static void Label(string name, Transform parent, Vector3 position, Quaternion rotation, string text, float height, Color color, float width = 0.6f, float boxHeight = 0.3f)
        {
            const float scale = 0.001f;
            var o = new GameObject(name, typeof(Canvas), typeof(Text));
            var rect = (RectTransform)o.transform;
            rect.SetParent(parent, false);
            rect.localPosition = position;
            rect.localRotation = rotation;
            rect.localScale = Vector3.one * scale;
            rect.sizeDelta = new Vector2(width, boxHeight) / scale;
            o.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var label = o.GetComponent<Text>();
            label.font = Font;
            label.fontSize = Mathf.RoundToInt(height / scale);
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.color = color;
            label.text = text;
            label.raycastTarget = false;
        }

        /// <summary>private [SerializeField] 필드를 채운다. 배열과 구조체는 (이름, 값) 묶음으로 준다.</summary>
        public static void Set(UnityEngine.Object target, params (string name, object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach ((string name, object value) in values)
                Assign(so.FindProperty(name) ?? throw new ArgumentException($"{target.GetType().Name}.{name} 필드가 없습니다."), value);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Assign(SerializedProperty p, object value)
        {
            switch (value)
            {
                case null: p.objectReferenceValue = null; break;
                case string s: p.stringValue = s; break;
                case int i: p.intValue = i; break;
                case float f: p.floatValue = f; break;
                case bool b: p.boolValue = b; break;
                case Vector3 v: p.vector3Value = v; break;
                case Bounds b: p.boundsValue = b; break;
                case UnityEngine.Object o: p.objectReferenceValue = o; break;
                case (string, object)[] fields:
                    foreach ((string name, object inner) in fields)
                        Assign(p.FindPropertyRelative(name) ?? throw new ArgumentException($"{p.propertyPath}.{name} 필드가 없습니다."), inner);
                    break;
                case IEnumerable list:
                    object[] all = list.Cast<object>().ToArray();
                    p.arraySize = all.Length;
                    for (int i = 0; i < all.Length; i++) Assign(p.GetArrayElementAtIndex(i), all[i]);
                    break;
                default: throw new ArgumentException("지원하지 않는 값: " + p.propertyPath);
            }
        }

        /// <summary>구조체 배열의 원소 하나.</summary>
        public static (string, object)[] Row(params (string, object)[] fields) => fields;

        /// <summary>x나 z 방향으로 뻗은 벽의 충돌체. holes는 (시작, 끝, 높이) 문 자리다.</summary>
        public static void WallSolid(string name, Transform parent, bool alongX, float at, float from, float to, float height, params (float a, float b, float top)[] holes)
        {
            void Piece(float s0, float s1, float y0, float y1)
            {
                if (s1 - s0 < 0.01f || y1 - y0 < 0.01f) return;
                Vector3 c = new Vector3((s0 + s1) / 2f, (y0 + y1) / 2f, at), size = new Vector3(s1 - s0, y1 - y0, 0.2f);
                Solid(name, parent, alongX ? c : new Vector3(c.z, c.y, c.x), alongX ? size : new Vector3(size.z, size.y, size.x));
            }
            float s = from;
            foreach ((float a, float b, float top) in holes.OrderBy(h => h.a)) { Piece(s, a, 0f, height); Piece(a, b, top, height); s = b; }
            Piece(s, to, 0f, height);
        }

        /// <summary>x 방향 벽에 달린 여닫이문. 경첩은 왼쪽이고 +Z 쪽으로 열린다.</summary>
        public static FactMover Door(string name, Transform parent, float x, float z, float width, string fact, Vector3 openEuler)
        {
            Transform hinge = Group(name, parent);
            hinge.localPosition = new Vector3(x, 0f, z);
            float side = Mathf.Sign(width), w = Mathf.Abs(width);
            Solid("Leaf", hinge, new Vector3(side * w / 2f, 1.1f, 0f), new Vector3(w - 0.02f, 2.2f, 0.08f));
            var blocker = hinge.gameObject.AddComponent<NavMeshObstacle>();
            blocker.shape = NavMeshObstacleShape.Box;
            blocker.center = new Vector3(side * w / 2f, 1.1f, 0f);
            blocker.size = new Vector3(w, 2.2f, 0.3f);
            blocker.carving = true;
            blocker.carveOnlyStationary = false;
            var mover = hinge.gameObject.AddComponent<FactMover>();
            Set(mover, ("fact", fact), ("openEuler", openEuler), ("blocker", blocker));
            return mover;
        }

        /// <summary>플레이어, 조작, 화면, 소리, 한 판. 모든 맵이 같은 것을 쓴다.</summary>
        public static Camera Systems(Transform world, MapDefinition map, Vector3 spawnAt, float spawnYaw, Bounds walkable)
        {
            Transform spawn = new GameObject("Spawn").transform;
            spawn.SetPositionAndRotation(spawnAt, Quaternion.Euler(0f, spawnYaw, 0f));

            var body = new GameObject("Player", typeof(NavMeshAgent), typeof(FirstPersonPlayer));
            var agent = body.GetComponent<NavMeshAgent>();
            agent.radius = 0.28f;
            agent.height = 1.7f;
            agent.enabled = false; // 이동 영역을 만든 뒤 켠다.
            Transform head = Group("Head", body.transform);
            head.localPosition = new Vector3(0f, 1.5f, 0f);
            var cameraObject = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            cameraObject.transform.SetParent(body.transform, false);
            cameraObject.transform.localPosition = head.localPosition;
            var camera = cameraObject.GetComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60f;
            camera.fieldOfView = 60f;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = Color.black;
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            cameraData.dithering = true; // 어두운 벽의 색 띠를 없앤다.
            var player = body.GetComponent<FirstPersonPlayer>();
            Set(player, ("head", head), ("view", camera));

            var control = new GameObject("Interaction").AddComponent<InteractionController>();
            Set(control, ("player", player));
            var navigation = new GameObject("Navigation").AddComponent<RuntimeNavMesh>();
            Set(navigation, ("root", world), ("bounds", walkable));

            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var canvasObject = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(Hud));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            // 20:9 폰부터 펼친 폴더블(4:3)까지 이 크기를 항상 확보한다.
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var hud = canvasObject.GetComponent<Hud>();
            Set(hud, ("font", Font));

            var sound = new GameObject("Sound").AddComponent<AudioDirector>();
            Set(new GameObject("GameSession").AddComponent<GameSession>(), ("map", map), ("player", player), ("control", control),
                ("navigation", navigation), ("hud", hud), ("sound", sound), ("uiInput", events.GetComponent<InputSystemUIInputModule>()), ("spawn", spawn));
            return camera;
        }
    }
}
