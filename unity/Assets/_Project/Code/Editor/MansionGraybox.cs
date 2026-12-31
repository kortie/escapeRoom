using System;
using System.Collections.Generic;
using EscapeRoom.App;
using EscapeRoom.Content;
using EscapeRoom.Core;
using EscapeRoom.Gameplay;
using EscapeRoom.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace EscapeRoom.Editor
{
    /// <summary>맵 1의 회색 상자 씬을 만든다. 다시 실행하면 씬과 데이터를 덮어쓴다.</summary>
    public static class MansionGraybox
    {
        const string Folder = "Assets/_Project/Maps/Mansion";
        public const string ScenePath = Folder + "/Mansion_Graybox.unity";
        public const string MapPath = Folder + "/Mansion_Map.asset";
        const string FontPath = "Assets/_Project/Shared/Fonts/NotoSansKR-Medium.otf";
        const float Wall = 0.2f, Height = 3.6f;

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static Font font;

        [MenuItem("Escape Room/맵 1 회색 상자 다시 만들기")]
        public static void Build()
        {
            materials.Clear();
            font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (!font) throw new InvalidOperationException("글꼴이 없습니다: " + FontPath);
            if (!AssetDatabase.IsValidFolder(Folder + "/Materials")) AssetDatabase.CreateFolder(Folder, "Materials");

            var map = AssetDatabase.LoadAssetAtPath<MapDefinition>(MapPath);
            if (!map)
            {
                map = ScriptableObject.CreateInstance<MapDefinition>();
                AssetDatabase.CreateAsset(map, MapPath);
            }
            MansionContent.Fill(map);
            EditorUtility.SetDirty(map);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Transform world = new GameObject("World").transform;
            BuildRooms(world);
            BuildHall(world);
            BuildStudy(world);
            BuildLights();
            BuildSystems(world, map);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("맵 1 회색 상자를 만들었습니다: " + ScenePath);
        }

        // ---- 공간 ----

        static void BuildRooms(Transform world)
        {
            Transform t = Group("Rooms", world);
            // 현관홀 x -4..4, z 0..9 / 서재 x -4..4, z 9..16
            Box("Floor", t, new Vector3(0f, -0.1f, 8f), new Vector3(8.4f, 0.2f, 16.4f), "Floor", new Color(0.33f, 0.24f, 0.17f));
            Box("Ceiling", t, new Vector3(0f, Height + 0.1f, 8f), new Vector3(8.4f, 0.2f, 16.4f), "Ceiling", new Color(0.32f, 0.31f, 0.3f));
            Color wall = new Color(0.36f, 0.4f, 0.4f);
            Box("West", t, new Vector3(-4.1f, Height / 2, 8f), new Vector3(Wall, Height, 16.4f), "Wall", wall);
            Box("East", t, new Vector3(4.1f, Height / 2, 8f), new Vector3(Wall, Height, 16.4f), "Wall", wall);
            Box("South", t, new Vector3(0f, Height / 2, -0.1f), new Vector3(8f, Height, Wall), "Wall", wall);
            Box("North", t, new Vector3(0f, Height / 2, 16.1f), new Vector3(8f, Height, Wall), "Wall", wall);
            // 서재 문은 x 1.4..2.6
            Box("DividerLeft", t, new Vector3(-1.3f, Height / 2, 9f), new Vector3(5.4f, Height, Wall), "Wall", wall);
            Box("DividerRight", t, new Vector3(3.3f, Height / 2, 9f), new Vector3(1.4f, Height, Wall), "Wall", wall);
            Box("DividerTop", t, new Vector3(2f, 2.9f, 9f), new Vector3(1.2f, 1.4f, Wall), "Wall", wall);
        }

        static void BuildHall(Transform world)
        {
            Transform t = Group("Hall", world);
            Color wood = new Color(0.3f, 0.17f, 0.1f);

            GameObject entrance = Box("Entrance", t, new Vector3(0f, 1.15f, 0.05f), new Vector3(1.8f, 2.3f, 0.1f), "Door", wood);
            Set(entrance.AddComponent<MessageObject>(), ("text", "현관문이 굳게 잠겼다. 다른 길을 찾아야 한다."));

            Transform hinge = Group("StudyDoor", t);
            hinge.localPosition = new Vector3(1.4f, 0f, 9f);
            Box("Leaf", hinge, new Vector3(0.6f, 1.1f, 0f), new Vector3(1.18f, 2.2f, 0.08f), "Door", wood);
            Label("Sign", hinge, new Vector3(0.6f, 1.65f, -0.05f), Quaternion.identity, "서재", 0.16f, Color.white);
            var blocker = hinge.gameObject.AddComponent<NavMeshObstacle>();
            blocker.shape = NavMeshObstacleShape.Box;
            blocker.center = new Vector3(0.6f, 1.1f, 0f);
            blocker.size = new Vector3(1.2f, 2.2f, 0.3f);
            blocker.carving = true;
            blocker.carveOnlyStationary = false;
            var mover = hinge.gameObject.AddComponent<FactMover>();
            Set(mover, ("fact", FactId.PuzzleSolved(MansionContent.Clock)), ("openEuler", new Vector3(0f, -100f, 0f)), ("blocker", blocker));
            Set(hinge.gameObject.AddComponent<MessageObject>(),
                ("text", "서재 문이다. 손잡이가 없고, 안에서 톱니바퀴 소리가 난다. 시계와 이어져 있는 것 같다."), ("silentWhenOpen", mover));

            BuildClock(t);
            BuildPhoto(t);

            Transform stand = Group("UmbrellaStand", t);
            stand.localPosition = new Vector3(3.3f, 0f, 1.3f);
            Primitive(PrimitiveType.Cylinder, "Pot", stand, new Vector3(0f, 0.3f, 0f), new Vector3(0.42f, 0.3f, 0.42f), "Brass", new Color(0.5f, 0.36f, 0.14f));
            for (int i = 0; i < 2; i++)
            {
                GameObject umbrella = Box("Umbrella", stand, new Vector3(-0.08f, 0.6f, -0.08f + i * 0.16f), new Vector3(0.05f, 0.7f, 0.05f), "Cloth", new Color(0.12f, 0.14f, 0.25f));
                umbrella.transform.localRotation = Quaternion.Euler(6f, 0f, 8f);
            }
            Pickup("MinuteHand", stand, new Vector3(0.06f, 0.78f, 0f), MansionContent.MinuteHand, "", "우산 사이에 긴 시곗바늘이 꽂혀 있었다.",
                v => Box("Hand", v, Vector3.zero, new Vector3(0.05f, 0.5f, 0.02f), "Gold", new Color(0.95f, 0.72f, 0.2f)), new Vector3(0.6f, 1f, 0.6f)); // 우산에 가려도 꽂이 어디든 누르면 집힌다.

            Box("Bench", t, new Vector3(3.6f, 0.25f, 5f), new Vector3(0.6f, 0.5f, 2f), "Door", wood);
            Box("Rug", t, new Vector3(0f, 0.005f, 4.5f), new Vector3(2.6f, 0.01f, 5f), "Rug", new Color(0.38f, 0.1f, 0.1f));
        }

        static void BuildClock(Transform parent)
        {
            Transform t = Group("GrandfatherClock", parent);
            t.localPosition = new Vector3(-1f, 0f, 8.65f);
            Color wood = new Color(0.24f, 0.12f, 0.07f);
            Box("Case", t, new Vector3(0f, 1.15f, 0.05f), new Vector3(0.75f, 2.3f, 0.4f), "ClockWood", wood);
            Box("Pendulum", t, new Vector3(0f, 0.85f, -0.16f), new Vector3(0.06f, 0.7f, 0.03f), "Gold", new Color(0.95f, 0.72f, 0.2f));
            Transform face = ClockFace(t, new Vector3(0f, 1.75f, -0.17f), Quaternion.identity, 0.28f, out Transform hour, out Transform minute);
            Set(t.gameObject.AddComponent<ClockStation>(),
                ("view", View(t, new Vector3(0f, 1.66f, -1f), Vector3.zero)),
                ("puzzleId", MansionContent.Clock), ("handItemId", MansionContent.MinuteHand),
                ("startMinutes", 719), ("targetMinutes", MansionContent.ClockAnswer), ("tolerance", 2),
                ("face", face), ("hourHand", hour), ("minuteHand", minute),
                ("missingText", "시계가 멈춰 있다. 긴 바늘이 빠져 있다."),
                ("insertedText", "분침이 딱 맞는다. 긴 바늘을 끌거나 아래 버튼을 눌러 시각을 맞춰 보자."),
                ("solvedText", "찰칵! 시계 안에서 무언가 풀리는 소리가 났다."));
        }

        static void BuildPhoto(Transform parent)
        {
            Transform t = Group("FamilyPhoto", parent);
            t.localPosition = new Vector3(-3.95f, 1.65f, 5f);
            t.localRotation = Quaternion.Euler(0f, -90f, 0f); // 앞면(-Z)이 방 안쪽(+X)을 본다.
            Box("Frame", t, Vector3.zero, new Vector3(1.1f, 0.8f, 0.05f), "Gold", new Color(0.95f, 0.72f, 0.2f));
            Box("Paper", t, new Vector3(0f, 0f, -0.02f), new Vector3(1f, 0.7f, 0.03f), "Sepia", new Color(0.72f, 0.62f, 0.46f));
            Color figure = new Color(0.25f, 0.18f, 0.12f);
            Person(t, new Vector3(-0.34f, -0.1f, -0.04f), 0.4f, figure);
            Person(t, new Vector3(-0.12f, -0.18f, -0.04f), 0.25f, figure);
            Box("PhotoClock", t, new Vector3(0.26f, -0.04f, -0.036f), new Vector3(0.36f, 0.6f, 0.012f), "ClockWood", figure);
            ClockFace(t, new Vector3(0.26f, 0.09f, -0.045f), Quaternion.identity, 0.15f, out Transform hour, out Transform minute);
            ClockStation.Pose(hour, minute, MansionContent.ClockAnswer);
            Set(t.gameObject.AddComponent<ClueStation>(), ("view", View(t, new Vector3(0f, -0.06f, -0.85f), Vector3.zero)),
                ("clueId", MansionContent.Photo), ("text", "할아버지와 어린 엄마다. 뒤에 저 괘종시계가 보인다. 시곗바늘이 멈추기 전의 시각을 가리키고 있다."));
        }

        static void Person(Transform parent, Vector3 position, float height, Color color)
        {
            Box("Body", parent, position, new Vector3(height * 0.38f, height * 0.7f, 0.01f), "Figure", color);
            GameObject head = Primitive(PrimitiveType.Sphere, "Head", parent, position + Vector3.up * height * 0.5f, new Vector3(height * 0.3f, height * 0.3f, 0.01f), "Figure", color);
            head.isStatic = false;
        }

        static Transform ClockFace(Transform parent, Vector3 position, Quaternion rotation, float radius, out Transform hour, out Transform minute)
        {
            Transform face = Group("Face", parent);
            face.localPosition = position;
            face.localRotation = rotation;
            GameObject disc = Primitive(PrimitiveType.Cylinder, "Disc", face, Vector3.zero, new Vector3(radius * 2f, 0.004f, radius * 2f), "Ivory", new Color(0.92f, 0.88f, 0.76f));
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int i = 1; i <= 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                Label("N" + i, face, new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * (radius * 0.8f) + Vector3.back * 0.006f,
                    Quaternion.identity, i.ToString(), radius * 0.24f, Color.black);
            }
            hour = Hand("HourHand", face, radius * 0.45f, radius * 0.08f, 0.009f);
            minute = Hand("MinuteHand", face, radius * 0.68f, radius * 0.05f, 0.013f);
            return face;
        }

        static Transform Hand(string name, Transform face, float length, float width, float depth)
        {
            Transform pivot = Group(name, face);
            Box("Bar", pivot, new Vector3(0f, length * 0.45f, -depth), new Vector3(width, length, 0.003f), "HandBlack", new Color(0.05f, 0.05f, 0.05f));
            return pivot;
        }

        static void BuildStudy(Transform world)
        {
            Transform t = Group("Study", world);
            Color wood = new Color(0.3f, 0.17f, 0.1f);

            Transform desk = Group("Desk", t);
            desk.localPosition = new Vector3(-2.9f, 0f, 12f);
            Box("Top", desk, new Vector3(0f, 0.75f, 0f), new Vector3(1f, 0.06f, 1.8f), "Door", wood);
            Box("Base", desk, new Vector3(-0.1f, 0.36f, 0f), new Vector3(0.7f, 0.72f, 1.6f), "Door", wood);
            Transform diary = Group("Diary", desk);
            diary.localPosition = new Vector3(0.1f, 0.8f, 0f);
            diary.localRotation = Quaternion.Euler(90f, -90f, 0f); // 앞면이 위를 보고, 방 쪽에서 읽는다.
            Box("Pages", diary, Vector3.zero, new Vector3(0.6f, 0.4f, 0.04f), "Ivory", new Color(0.92f, 0.88f, 0.76f));
            Label("Writing", diary, new Vector3(0f, 0f, -0.023f), Quaternion.identity,
                "서아는\n겨울에 태어나, 봄에 첫걸음을 떼고,\n가을에 첫 시계를 고쳤고,\n여름에 떠났다.", 0.034f, new Color(0.15f, 0.1f, 0.05f), 0.58f, 0.38f);
            Set(diary.gameObject.AddComponent<ClueStation>(), ("view", View(diary, new Vector3(0f, -0.05f, -0.55f), Vector3.zero)),
                ("clueId", MansionContent.Diary), ("text", "할아버지의 일기다. 엄마 이야기가 적혀 있다."));

            BuildBookcase(t, wood);
            Box("Armchair", t, new Vector3(3.2f, 0.4f, 13.5f), new Vector3(0.9f, 0.8f, 0.9f), "Cloth", new Color(0.12f, 0.14f, 0.25f));
        }

        static void BuildBookcase(Transform parent, Color wood)
        {
            Transform t = Group("Bookcase", parent);
            t.localPosition = new Vector3(0.4f, 0f, 15.75f);
            Box("Back", t, new Vector3(0f, 1.25f, 0.2f), new Vector3(2.4f, 2.5f, 0.05f), "Door", wood);
            foreach (float x in new[] { -1.2f, 1.2f }) Box("Side", t, new Vector3(x, 1.25f, 0f), new Vector3(0.06f, 2.5f, 0.42f), "Door", wood);
            foreach (float y in new[] { 0.03f, 0.75f, 1.3f, 1.85f, 2.47f }) Box("Shelf", t, new Vector3(0f, y, 0f), new Vector3(2.4f, 0.05f, 0.42f), "Door", wood);

            Color[] fill = { new Color(0.28f, 0.2f, 0.16f), new Color(0.2f, 0.25f, 0.22f), new Color(0.25f, 0.18f, 0.22f) };
            foreach (float y in new[] { 0.055f, 1.325f, 1.875f })
                for (int i = 0; i < 20; i++)
                {
                    float x = -1.09f + i * 0.115f;
                    if (y > 1f && y < 1.5f && Mathf.Abs(x) < 0.52f) continue;
                    float h = 0.34f + 0.05f * (i * 7 % 3);
                    Box("Book", t, new Vector3(x, y + h / 2f, 0.03f), new Vector3(0.09f, h, 0.26f), "Book" + i % 3, fill[i % 3]);
                }

            // 놓인 순서는 정답과 다르게 섞는다.
            (string id, string label, Color color)[] special =
            {
                ("sunflower", "해바라기", new Color(0.85f, 0.6f, 0.08f)), ("snow", "눈꽃", new Color(0.55f, 0.75f, 0.9f)),
                ("maple", "단풍", new Color(0.75f, 0.24f, 0.1f)), ("cherry", "벚꽃", new Color(0.92f, 0.58f, 0.68f)),
            };
            var pieces = new SequenceStation.Piece[special.Length];
            for (int i = 0; i < special.Length; i++)
            {
                Transform book = Group("Book_" + special[i].id, t);
                book.localPosition = new Vector3(-0.375f + i * 0.25f, 1.555f, 0f);
                Box("Cover", book, Vector3.zero, new Vector3(0.2f, 0.45f, 0.28f), "Season_" + special[i].id, special[i].color);
                Label("Emblem", book, new Vector3(0f, 0f, -0.145f), Quaternion.identity, string.Join("\n", special[i].label.ToCharArray()), 0.075f, Color.black, 0.18f, 0.42f);
                pieces[i] = new SequenceStation.Piece { id = special[i].id, label = special[i].label, body = book };
            }

            string solved = FactId.PuzzleSolved(MansionContent.Books);
            Box("Tray", t, new Vector3(0f, 0.9f, 0.02f), new Vector3(1.04f, 0.03f, 0.3f), "Ivory", new Color(0.92f, 0.88f, 0.76f));
            foreach (float x in new[] { -0.54f, 0.54f }) // 옆에서 안이 보이지 않게 막는다.
                Box("TraySide", t, new Vector3(x, 1.025f, 0.015f), new Vector3(0.03f, 0.5f, 0.34f), "ClockWood", new Color(0.24f, 0.12f, 0.07f));
            GameObject panel = Box("SecretPanel", t, new Vector3(0f, 1.025f, -0.17f), new Vector3(1.1f, 0.5f, 0.03f), "ClockWood", new Color(0.24f, 0.12f, 0.07f));
            Set(panel.AddComponent<FactMover>(), ("fact", solved), ("openOffset", new Vector3(0f, -0.5f, -0.03f)));
            Pickup("WorkshopKey", t, new Vector3(-0.25f, 0.95f, -0.02f), MansionContent.WorkshopKey, solved, "비밀 칸에서 열쇠를 찾았다.",
                v => Box("Key", v, Vector3.zero, new Vector3(0.22f, 0.06f, 0.05f), "Gold", new Color(0.95f, 0.72f, 0.2f)), new Vector3(0.36f, 0.24f, 0.16f));
            Pickup("Crank", t, new Vector3(0.25f, 0.945f, -0.02f), MansionContent.Crank, solved, "비밀 칸에서 무거운 손잡이를 찾았다.",
                v =>
                {
                    Box("Arm", v, Vector3.zero, new Vector3(0.28f, 0.05f, 0.05f), "Iron", new Color(0.45f, 0.47f, 0.5f));
                    Box("Grip", v, new Vector3(0.13f, 0.07f, 0f), new Vector3(0.05f, 0.14f, 0.05f), "Iron", new Color(0.45f, 0.47f, 0.5f));
                }, new Vector3(0.36f, 0.26f, 0.16f));

            var station = t.gameObject.AddComponent<SequenceStation>();
            Set(station, ("view", View(t, new Vector3(0f, 1.3f, -1.15f), Vector3.zero)), ("puzzleId", MansionContent.Books),
                ("introText", "문양이 그려진 책이 네 권 있다. 눌러서 당길 수 있다."),
                ("wrongText", "책들이 스르륵 제자리로 돌아갔다. 순서가 다른 것 같다."),
                ("solvedText", "덜컹! 책장 아래의 비밀 칸이 열렸다."));
            var so = new SerializedObject(station);
            SerializedProperty list = so.FindProperty("pieces");
            list.arraySize = pieces.Length;
            for (int i = 0; i < pieces.Length; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("id").stringValue = pieces[i].id;
                e.FindPropertyRelative("label").stringValue = pieces[i].label;
                e.FindPropertyRelative("body").objectReferenceValue = pieces[i].body;
            }
            string[] answer = { "snow", "cherry", "maple", "sunflower" };
            SerializedProperty order = so.FindProperty("answer");
            order.arraySize = answer.Length;
            for (int i = 0; i < answer.Length; i++) order.GetArrayElementAtIndex(i).stringValue = answer[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildLights()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.3f, 0.33f, 0.42f);
            RenderSettings.skybox = null;
            Transform t = new GameObject("Lights").transform;
            Color warm = new Color(1f, 0.72f, 0.42f);
            foreach (Vector3 p in new[] { new Vector3(0f, 2.9f, 2.5f), new Vector3(-1f, 2.9f, 6.8f), new Vector3(-2f, 2.7f, 12f), new Vector3(1f, 2.8f, 14f) })
            {
                var light = new GameObject("Lamp").AddComponent<Light>();
                light.transform.SetParent(t);
                light.transform.position = p;
                light.type = LightType.Point;
                light.color = warm;
                light.range = 7f;
                light.intensity = 5f;
                light.shadows = LightShadows.None;
            }
        }

        static void BuildSystems(Transform world, MapDefinition map)
        {
            Transform spawn = new GameObject("Spawn").transform;
            spawn.position = new Vector3(0f, 0f, 1.6f);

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
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            var player = body.GetComponent<FirstPersonPlayer>();
            Set(player, ("head", head), ("view", camera));

            var control = new GameObject("Interaction").AddComponent<InteractionController>();
            Set(control, ("player", player));
            var navigation = new GameObject("Navigation").AddComponent<RuntimeNavMesh>();
            Set(navigation, ("root", world), ("bounds", new Bounds(new Vector3(0f, 1.5f, 8f), new Vector3(10f, 4f, 18f))));

            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var canvasObject = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(Hud));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            // 20:9 폰부터 펼친 폴더블(4:3)까지 이 크기를 항상 확보한다.
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var hud = canvasObject.GetComponent<Hud>();
            Set(hud, ("font", font));

            Set(new GameObject("GameSession").AddComponent<GameSession>(), ("map", map), ("player", player), ("control", control),
                ("navigation", navigation), ("hud", hud), ("uiInput", events.GetComponent<InputSystemUIInputModule>()), ("spawn", spawn));
        }

        // ---- 도우미 ----

        static Transform Group(string name, Transform parent)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static Transform View(Transform parent, Vector3 position, Vector3 euler)
        {
            Transform t = Group("View", parent);
            t.localPosition = position;
            t.localRotation = Quaternion.Euler(euler);
            return t;
        }

        static void Pickup(string name, Transform parent, Vector3 position, string item, string required, string text, Action<Transform> shape, Vector3 tapSize)
        {
            Transform root = Group(name, parent);
            root.localPosition = position;
            Transform visual = Group("Visual", root);
            shape(visual);
            foreach (Collider c in visual.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
            visual.gameObject.AddComponent<BoxCollider>().size = tapSize; // 작은 물건도 손가락으로 누르기 쉽게
            Set(root.gameObject.AddComponent<PickupItem>(), ("itemId", item), ("requiredFact", required), ("visual", visual.gameObject), ("pickupText", text));
        }

        static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, string material, Color color) =>
            Primitive(PrimitiveType.Cube, name, parent, position, size, material, color);

        static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 size, string material, Color color)
        {
            GameObject o = GameObject.CreatePrimitive(type);
            o.name = name;
            o.transform.SetParent(parent, false);
            o.transform.localPosition = position;
            o.transform.localScale = size;
            o.GetComponent<Renderer>().sharedMaterial = Material(material, color);
            return o;
        }

        static Material Material(string name, Color color)
        {
            if (materials.TryGetValue(name, out Material m)) return m;
            string path = $"{Folder}/Materials/GB_{name}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", 0.25f);
            EditorUtility.SetDirty(m);
            return materials[name] = m;
        }

        static void Label(string name, Transform parent, Vector3 position, Quaternion rotation, string text, float height, Color color, float width = 0.6f, float boxHeight = 0.3f)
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
            label.font = font;
            label.fontSize = Mathf.RoundToInt(height / scale);
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.color = color;
            label.text = text;
            label.raycastTarget = false;
        }

        static void Set(UnityEngine.Object target, params (string name, object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach ((string name, object value) in values)
            {
                SerializedProperty p = so.FindProperty(name) ?? throw new ArgumentException($"{target.GetType().Name}.{name} 필드가 없습니다.");
                switch (value)
                {
                    case string s: p.stringValue = s; break;
                    case int i: p.intValue = i; break;
                    case float f: p.floatValue = f; break;
                    case Vector3 v: p.vector3Value = v; break;
                    case Bounds b: p.boundsValue = b; break;
                    case UnityEngine.Object o: p.objectReferenceValue = o; break;
                    default: throw new ArgumentException("지원하지 않는 값: " + name);
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
