using System;
using System.Collections.Generic;
using EscapeRoom.App;
using EscapeRoom.Audio;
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
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace EscapeRoom.Editor
{
    /// <summary>맵 1의 씬을 만든다. 여기서는 충돌체, 퍼즐, 시스템을 놓고 겉모습과 조명은 MansionArt가 맡는다. 다시 실행하면 덮어쓴다.</summary>
    public static class MansionScene
    {
        public const string Folder = "Assets/_Project/Maps/Mansion";
        public const string ScenePath = Folder + "/Mansion.unity";
        public const string MapPath = Folder + "/Mansion_Map.asset";
        const string FontPath = "Assets/_Project/Shared/Fonts/NotoSansKR-Medium.otf";
        const float Wall = 0.2f, Height = 3.6f;

        static Font font;

        [MenuItem("Escape Room/맵 1 다시 만들기 (조명 굽기 포함)")]
        public static void Build()
        {
            font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (!font) throw new InvalidOperationException("글꼴이 없습니다: " + FontPath);

            var map = AssetDatabase.LoadAssetAtPath<MapDefinition>(MapPath);
            if (!map)
            {
                map = ScriptableObject.CreateInstance<MapDefinition>();
                AssetDatabase.CreateAsset(map, MapPath);
            }
            MansionContent.Fill(map);
            map.musicBed = AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + "/Audio/mansion_bed.ogg");
            map.musicTheme = AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + "/Audio/mansion_theme.ogg");
            map.ambience = AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + "/Audio/rain.ogg");
            EditorUtility.SetDirty(map);

            MansionArt.Begin();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Transform world = new GameObject("World").transform;
            BuildRooms(world);
            BuildHall(world);
            BuildStudy(world);
            MansionArt.Dress(world);
            BuildSystems(world, map);

            map.voices = VoiceTools.Bind(map);
            EditorUtility.SetDirty(map);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            MansionArt.Bake(scene);
            Debug.Log("맵 1을 만들었습니다: " + ScenePath);
        }

        // ---- 공간 ----

        static void BuildRooms(Transform world)
        {
            Transform t = Group("Rooms", world);
            // 현관홀 x -4..4, z 0..9 / 서재 x -4..4, z 9..16
            Solid("Floor", t, new Vector3(0f, -0.1f, 8f), new Vector3(8.4f, 0.2f, 16.4f));
            Solid("Ceiling", t, new Vector3(0f, Height + 0.1f, 8f), new Vector3(8.4f, 0.2f, 16.4f));
            Solid("West", t, new Vector3(-4.1f, Height / 2, 8f), new Vector3(Wall, Height, 16.4f));
            Solid("East", t, new Vector3(4.1f, Height / 2, 8f), new Vector3(Wall, Height, 16.4f));
            Solid("South", t, new Vector3(0f, Height / 2, -0.1f), new Vector3(8f, Height, Wall));
            Solid("North", t, new Vector3(0f, Height / 2, 16.1f), new Vector3(8f, Height, Wall));
            // 서재 문은 x 1.4..2.6
            Solid("DividerLeft", t, new Vector3(-1.3f, Height / 2, 9f), new Vector3(5.4f, Height, Wall));
            Solid("DividerRight", t, new Vector3(3.3f, Height / 2, 9f), new Vector3(1.4f, Height, Wall));
            Solid("DividerTop", t, new Vector3(2f, 2.9f, 9f), new Vector3(1.2f, 1.4f, Wall));
        }

        static void BuildHall(Transform world)
        {
            Transform t = Group("Hall", world);
            GameObject entrance = Solid("Entrance", t, new Vector3(0f, 1.15f, 0.05f), new Vector3(1.8f, 2.3f, 0.1f));
            Set(entrance.AddComponent<MessageObject>(), ("text", "현관문이 굳게 잠겼다. 다른 길을 찾아야 한다."));

            Transform hinge = Group("StudyDoor", t);
            hinge.localPosition = new Vector3(1.4f, 0f, 9f);
            Solid("Leaf", hinge, new Vector3(0.6f, 1.1f, 0f), new Vector3(1.18f, 2.2f, 0.08f));
            MansionArt.Part("StudyDoor", hinge, Vector3.zero, Quaternion.identity);
            Label("Sign", hinge, new Vector3(0.6f, 1.65f, -0.0505f), Quaternion.identity, "서재", 0.10f, new Color(0.98f, 0.88f, 0.66f));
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
            Solid("Pot", stand, new Vector3(0f, 0.3f, 0f), new Vector3(0.42f, 0.6f, 0.42f));
            Pickup("MinuteHand", stand, new Vector3(0.06f, 0.78f, 0f), MansionContent.MinuteHand, "", "우산 사이에 긴 시곗바늘이 꽂혀 있었다.",
                v => MansionArt.Part("PickupHand", v, new Vector3(0f, -0.20f, 0f), Quaternion.Euler(6f, 70f, -5f)), new Vector3(0.6f, 1f, 0.6f)); // 우산에 가려도 꽂이 어디든 누르면 집힌다.
        }

        static void BuildClock(Transform parent)
        {
            Transform t = Group("GrandfatherClock", parent);
            t.localPosition = new Vector3(-1f, 0f, 8.65f);
            Solid("Case", t, new Vector3(0f, 1.18f, 0f), new Vector3(0.68f, 2.36f, 0.34f));
            Transform face = ClockFace(t, new Vector3(0f, 1.874f, -0.158f), out Transform hour, out Transform minute);
            Set(t.gameObject.AddComponent<ClockStation>(),
                ("view", View(t, new Vector3(0f, 1.815f, -0.68f), Vector3.zero)),
                ("puzzleId", MansionContent.Clock), ("handItemId", MansionContent.MinuteHand),
                ("startMinutes", 719), ("targetMinutes", MansionContent.ClockAnswer), ("tolerance", 2),
                ("face", face), ("hourHand", hour), ("minuteHand", minute),
                ("missingText", "시계가 멈춰 있다. 긴 바늘이 빠져 있다."),
                ("pickHandText", "가방에서 분침을 골라 보자."),
                ("insertedText", "분침이 딱 맞는다. 긴 바늘을 끌거나 아래 버튼을 눌러 시각을 맞춰 보자."),
                ("solvedText", "찰칵! 시계 안에서 무언가 풀리는 소리가 났다."));
        }

        static void BuildPhoto(Transform parent)
        {
            Transform t = Group("FamilyPhoto", parent);
            t.localPosition = new Vector3(-3.95f, 1.65f, 5f);
            t.localRotation = Quaternion.Euler(0f, -90f, 0f); // 앞면(-Z)이 방 안쪽(+X)을 본다.
            Solid("Frame", t, Vector3.zero, new Vector3(1.1f, 0.84f, 0.05f));
            Set(t.gameObject.AddComponent<ClueStation>(), ("view", View(t, new Vector3(0.04f, -0.08f, -0.78f), Vector3.zero)),
                ("clueId", MansionContent.Photo), ("text", "할아버지와 어린 엄마다. 뒤에 저 괘종시계가 보인다. 시곗바늘이 멈추기 전의 시각을 가리키고 있다."));
        }

        /// <summary>반지름 0.16m 문자판과 두 바늘. 앞면은 -Z이고, 바늘은 ClockStation이 돌린다.</summary>
        static Transform ClockFace(Transform parent, Vector3 position, out Transform hour, out Transform minute)
        {
            Transform face = Group("Face", parent);
            face.localPosition = position;
            MansionArt.Part("Dial", face, Vector3.zero, Quaternion.identity);
            hour = Group("HourHand", face);
            MansionArt.Part("HourHand", hour, Vector3.zero, Quaternion.identity);
            minute = Group("MinuteHand", face);
            MansionArt.Part("MinuteHand", minute, Vector3.zero, Quaternion.identity);
            return face;
        }

        static void BuildStudy(Transform world)
        {
            Transform t = Group("Study", world);
            Transform desk = Group("Desk", t);
            desk.localPosition = new Vector3(-2.9f, 0f, 12f);
            Solid("Top", desk, new Vector3(0f, 0.75f, 0f), new Vector3(1f, 0.06f, 1.8f));
            Solid("Base", desk, new Vector3(-0.1f, 0.36f, 0f), new Vector3(0.7f, 0.72f, 1.6f));
            Transform diary = Group("Diary", desk);
            diary.localPosition = new Vector3(0.1f, 0.8f, 0f);
            diary.localRotation = Quaternion.Euler(90f, -90f, 0f); // 앞면이 위를 보고, 방 쪽에서 읽는다.
            Solid("Pages", diary, Vector3.zero, new Vector3(0.62f, 0.42f, 0.05f));
            MansionArt.Part("Diary", diary, Vector3.zero, Quaternion.identity);
            Set(diary.gameObject.AddComponent<ClueStation>(), ("view", View(diary, new Vector3(0f, -0.05f, -0.55f), Vector3.zero)),
                ("clueId", MansionContent.Diary), ("text", "할아버지의 일기다. 엄마 이야기가 적혀 있다."));

            BuildBookcase(t);
            Solid("Armchair", t, new Vector3(3.2f, 0.4f, 13.5f), new Vector3(0.9f, 0.8f, 0.9f));
        }

        static void BuildBookcase(Transform parent)
        {
            Transform t = Group("Bookcase", parent);
            t.localPosition = new Vector3(0.4f, 0f, 15.75f);
            Solid("Back", t, new Vector3(0f, 1.25f, 0.2f), new Vector3(2.4f, 2.5f, 0.05f));
            foreach (float x in new[] { -1.2f, 1.2f }) Solid("Side", t, new Vector3(x, 1.25f, 0f), new Vector3(0.06f, 2.5f, 0.42f));
            foreach (float y in new[] { 0.03f, 0.75f, 1.3f, 1.85f, 2.47f }) Solid("Shelf", t, new Vector3(0f, y, 0f), new Vector3(2.4f, 0.05f, 0.42f));

            // 놓인 순서는 정답과 다르게 섞는다.
            (string id, string label, string part)[] special =
            {
                ("sunflower", "해바라기", "Season3"), ("snow", "눈꽃", "Season0"), ("maple", "단풍", "Season2"), ("cherry", "벚꽃", "Season1"),
            };
            var pieces = new SequenceStation.Piece[special.Length];
            for (int i = 0; i < special.Length; i++)
            {
                Transform book = Group("Book_" + special[i].id, t);
                book.localPosition = new Vector3(-0.375f + i * 0.25f, 1.555f, 0f);
                Solid("Cover", book, Vector3.zero, new Vector3(0.2f, 0.45f, 0.3f));
                MansionArt.Part(special[i].part, book, Vector3.zero, Quaternion.identity);
                pieces[i] = new SequenceStation.Piece { id = special[i].id, label = special[i].label, body = book };
            }

            string solved = FactId.PuzzleSolved(MansionContent.Books);
            Solid("Tray", t, new Vector3(0f, 0.9f, 0.02f), new Vector3(1.04f, 0.03f, 0.3f));
            foreach (float x in new[] { -0.54f, 0.54f }) // 옆에서 안이 보이지 않게 막는다.
                Solid("TraySide", t, new Vector3(x, 1.025f, 0.015f), new Vector3(0.03f, 0.5f, 0.34f));
            GameObject panel = Solid("SecretPanel", t, new Vector3(0f, 1.025f, -0.17f), new Vector3(1.1f, 0.5f, 0.03f));
            MansionArt.Part("SecretPanel", panel.transform, Vector3.zero, Quaternion.identity);
            Set(panel.AddComponent<FactMover>(), ("fact", solved), ("openOffset", new Vector3(0f, -0.5f, -0.03f)));
            Pickup("WorkshopKey", t, new Vector3(-0.25f, 0.95f, -0.02f), MansionContent.WorkshopKey, solved, "비밀 칸에서 열쇠를 찾았다.",
                v => MansionArt.Part("Key", v, new Vector3(0f, -0.01f, 0f), Quaternion.Euler(70f, 0f, 0f)), new Vector3(0.36f, 0.24f, 0.16f));
            Pickup("Crank", t, new Vector3(0.25f, 0.945f, -0.02f), MansionContent.Crank, solved, "비밀 칸에서 무거운 손잡이를 찾았다.",
                v => MansionArt.Part("Crank", v, Vector3.zero, Quaternion.Euler(0f, 12f, 0f)), new Vector3(0.36f, 0.26f, 0.16f));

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
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            cameraData.dithering = true; // 어두운 벽의 색 띠를 없앤다.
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

            var sound = new GameObject("Sound").AddComponent<AudioDirector>();
            Set(new GameObject("GameSession").AddComponent<GameSession>(), ("map", map), ("player", player), ("control", control),
                ("navigation", navigation), ("hud", hud), ("sound", sound), ("uiInput", events.GetComponent<InputSystemUIInputModule>()), ("spawn", spawn));
        }

        // ---- 도우미 ----

        internal static Transform Group(string name, Transform parent)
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

        /// <summary>보이지 않는 충돌체. 겉모습은 MansionArt가 같은 자리에 얹는다.</summary>
        static GameObject Solid(string name, Transform parent, Vector3 position, Vector3 size)
        {
            GameObject o = Group(name, parent).gameObject;
            o.transform.localPosition = position;
            o.AddComponent<BoxCollider>().size = size;
            return o;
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
