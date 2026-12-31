using System;
using System.Linq;
using EscapeRoom.Content;
using EscapeRoom.Core;
using EscapeRoom.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static EscapeRoom.Editor.SceneKit;

namespace EscapeRoom.Editor
{
    /// <summary>맵 1의 씬을 만든다. 여기서는 충돌체, 퍼즐, 시스템을 놓고 겉모습과 조명은 MansionArt가 맡는다. 다시 실행하면 덮어쓴다.</summary>
    public static class MansionScene
    {
        public const string Folder = "Assets/_Project/Maps/Mansion";
        public const string ScenePath = Folder + "/Mansion.unity";
        public const string MapPath = Folder + "/Mansion_Map.asset";
        const float Height = 3.6f;
        static readonly string[] Notes = { "do", "re", "mi", "sol" }, NoteNames = { "물방울", "잎", "별", "달" };
        static readonly string[] Song = { "sol", "mi", "do", "re", "sol" };
        static readonly Vector3 DoorOpen = new Vector3(0f, -100f, 0f);

        static FactMover studyDoor, workshopDoor, yardDoor, towerDoor, entranceDoor;

        [MenuItem("Escape Room/맵 1 다시 만들기 (조명 굽기 포함)")]
        public static void Build()
        {
            MapDefinition map = Map(MapPath);
            MansionContent.Fill(map);
            EditorUtility.SetDirty(map);

            MansionArt.Begin();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Transform world = new GameObject("World").transform;
            BuildRooms(world);
            BuildHall(world);
            BuildStudy(world);
            BuildWorkshop(world);
            BuildCourtyard(world);
            BuildTower(world);
            MansionArt.Dress(world);
            BuildMood(world);
            Camera view = Systems(world, map, new Vector3(0f, 0f, 1.6f), 0f, new Bounds(new Vector3(0f, 1.5f, 20.5f), new Vector3(15f, 4f, 43f)));
            BuildCulling(world, view);

            map.voices = VoiceTools.Bind(map, Folder, "Mansion");
            EditorUtility.SetDirty(map);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            MansionArt.Bake(scene);
            Debug.Log("맵 1을 만들었습니다: " + ScenePath);
        }

        // ---- 공간 ----

        static void BuildRooms(Transform world)
        {
            Transform t = Group("Rooms", world);
            void Box(string name, float x0, float x1, float y0, float y1, float z0, float z1) =>
                Solid(name, t, new Vector3(x0 + x1, y0 + y1, z0 + z1) / 2f, new Vector3(x1 - x0, y1 - y0, z1 - z0));
            // 현관홀 z 0..9 / 서재 9..16 / 공방 16.2..22.4 / 안뜰 22.6..35 / 시계탑 35.2..41.2
            Box("Floor", -4.2f, 4.2f, -0.2f, 0f, -0.2f, 22.5f);
            Box("Ceiling", -4.2f, 4.2f, Height, Height + 0.2f, -0.2f, 22.5f);
            Box("YardFloor", -7.2f, 7.2f, -0.2f, 0f, 22.5f, 35.1f);
            Box("TowerFloor", -3.7f, 3.7f, -0.2f, 0f, 35.1f, 41.4f);
            foreach (float x in new[] { -4.1f, 4.1f }) WallSolid("Side", t, false, x, -0.2f, 22.5f, Height);
            foreach (float x in new[] { -7.1f, 7.1f }) WallSolid("YardSide", t, false, x, 22.4f, 35.2f, 5.6f);
            foreach (float x in new[] { -3.6f, 3.6f }) WallSolid("TowerSide", t, false, x, 35f, 41.4f, 5.2f);
            WallSolid("South", t, true, -0.1f, -4f, 4f, Height, (-0.9f, 0.9f, 2.3f));
            WallSolid("Divider", t, true, 9f, -4f, 4f, Height, (1.4f, 2.6f, 2.2f));
            WallSolid("StudyNorth", t, true, 16.1f, -4f, 4f, Height, (-3.5f, -2.3f, 2.2f));
            WallSolid("YardSouth", t, true, 22.5f, -7f, 7f, 5.6f, (1.4f, 2.6f, 2.2f));
            WallSolid("YardNorth", t, true, 35.1f, -7f, 7f, 5.6f, (-2.6f, -1.4f, 2.2f));
            WallSolid("TowerNorth", t, true, 41.3f, -3.5f, 3.5f, 5.2f);
        }

        static void BuildHall(Transform world)
        {
            Transform t = Group("Hall", world);
            string minute = FactId.PuzzleSolved(MansionContent.Minute);
            foreach ((string name, float x, float turn) in new[] { ("EntranceLeft", -0.9f, 96f), ("EntranceRight", 0.9f, -96f) })
            {
                Transform leaf = Group(name, t);
                leaf.localPosition = new Vector3(x, 0f, -0.06f);
                MansionArt.Part(name, leaf, Vector3.zero, Quaternion.identity);
                var mover = leaf.gameObject.AddComponent<FactMover>();
                Set(mover, ("fact", minute), ("openEuler", new Vector3(0f, turn, 0f)), ("duration", 2.4f));
                if (x < 0f) entranceDoor = mover;
            }
            GameObject entrance = Solid("Entrance", t, new Vector3(0f, 1.15f, -0.06f), new Vector3(1.8f, 2.3f, 0.12f)); // 열린 뒤에도 남아 나가는 자리가 된다.
            Set(entrance.AddComponent<ExitDoor>(), ("requiredFact", minute), ("exitFact", FactId.PuzzleSolved(MansionContent.Exit)),
                ("lockedText", "현관문이 굳게 잠겼다. 다른 길을 찾아야 한다."));

            studyDoor = Door("StudyDoor", t, 1.4f, 9f, 1.2f, FactId.PuzzleSolved(MansionContent.Clock), DoorOpen);
            MansionArt.Part("StudyDoor", studyDoor.transform, Vector3.zero, Quaternion.identity);
            Sign(studyDoor.transform, "서재");
            Set(studyDoor.gameObject.AddComponent<MessageObject>(),
                ("text", "서재 문이다. 손잡이가 없고, 안에서 톱니바퀴 소리가 난다. 시계와 이어져 있는 것 같다."), ("silentWhenOpen", studyDoor));

            BuildClock(t);
            BuildPhoto(t);
            BuildFrame(t);

            Transform stand = Group("UmbrellaStand", t);
            stand.localPosition = new Vector3(3.3f, 0f, 1.3f);
            Solid("Pot", stand, new Vector3(0f, 0.3f, 0f), new Vector3(0.42f, 0.6f, 0.42f));
            Pickup("MinuteHand", stand, new Vector3(0.06f, 0.78f, 0f), MansionContent.MinuteHand, "", "우산 사이에 긴 시곗바늘이 꽂혀 있었다.",
                v => MansionArt.Part("PickupHand", v, new Vector3(0f, -0.20f, 0f), Quaternion.Euler(6f, 70f, -5f)), new Vector3(0.6f, 1f, 0.6f)); // 우산에 가려도 꽂이 어디든 누르면 집힌다.

            Drawing(1, t, new Vector3(3.90f, 1.52f, 4.72f), Quaternion.Euler(0f, 90f, 6f), "", "거울 틈에 어린아이가 그린 그림 조각이 끼워져 있었다. 액자에 맞는 자리가 있을까?");
            Companion(t, new Vector3(3.62f, 0.95f, 4.74f), 70f, "태엽 새가 고개를 갸웃하며 괘종시계를 바라본다.");
        }

        static void Sign(Transform door, string text) =>
            Label("Sign", door, new Vector3(0.6f, 1.65f, -0.0505f), Quaternion.identity, text, 0.10f, new Color(0.98f, 0.88f, 0.66f));

        /// <summary>구역마다 하나씩 있는 서아의 그림 조각. 모델의 원점은 그림 전체의 가운데라서 조각의 가운데로 옮겨 놓는다.</summary>
        static void Drawing(int number, Transform parent, Vector3 position, Quaternion turn, string required, string text)
        {
            const float scale = 0.7f;
            Vector2[] centers = { new Vector2(-0.216f, 0.155f), new Vector2(0.144f, 0.137f), new Vector2(-0.209f, -0.113f), new Vector2(0.027f, -0.034f), new Vector2(0.174f, -0.097f) };
            Pickup("Drawing" + number, parent, position, MansionContent.Drawings[number - 1], required, text, v =>
            {
                v.localRotation = turn;
                MansionArt.Part("Drawing" + number, v, -(Vector3)centers[number - 1] * scale, Quaternion.identity, scale);
            }, new Vector3(0.34f, 0.30f, 0.12f), 2.4f);
        }

        /// <summary>순한 모드에서만 보이는 안내 새.</summary>
        static void Companion(Transform parent, Vector3 position, float yaw, string text)
        {
            Transform root = Group("Companion", parent);
            root.localPosition = position;
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Transform body = BirdBody(root, out _, out _);
            body.localScale = Vector3.one * 0.8f;
            body.gameObject.AddComponent<BoxCollider>();
            var box = body.GetComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.14f, 0.02f); box.size = new Vector3(0.22f, 0.32f, 0.30f);
            Set(root.gameObject.AddComponent<MessageObject>(), ("text", text), ("range", 2.4f));
            Set(root.gameObject.AddComponent<FactShow>(), ("onlyGentle", true), ("target", body.gameObject));
        }

        static Transform BirdBody(Transform parent, out Transform left, out Transform right)
        {
            Transform body = Group("Body", parent);
            MansionArt.Part("Bird", body, Vector3.zero, Quaternion.identity);
            left = Group("LeftWing", body);
            left.localPosition = new Vector3(-0.055f, 0.135f, 0.01f);
            MansionArt.Part("WingL", left, Vector3.zero, Quaternion.identity);
            right = Group("RightWing", body);
            right.localPosition = new Vector3(0.055f, 0.135f, 0.01f);
            MansionArt.Part("WingR", right, Vector3.zero, Quaternion.identity);
            return body;
        }

        /// <summary>노래하는 태엽 새와 머리 위에 펼쳐지는 문양.</summary>
        static SongBird Bird(string name, Transform parent, Vector3 position, Quaternion turn, string required, bool singsOnFact, string clue, string text, string sleeping)
        {
            Transform root = Group(name, parent);
            root.localPosition = position;
            root.localRotation = turn;
            BirdBody(root, out Transform left, out Transform right);
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.14f, 0.02f); box.size = new Vector3(0.24f, 0.32f, 0.32f);
            GameObject[] pictures = Notes.Select((_, i) => MansionArt.NotePicture(i, root, new Vector3(0f, 0.42f, 0f), 1f)).ToArray();
            var bird = root.gameObject.AddComponent<SongBird>();
            Set(bird, ("requiredFact", required), ("singsOnFact", singsOnFact), ("clueId", clue), ("song", Song), ("leftWing", left), ("rightWing", right),
                ("emblems", Notes.Select((n, i) => Row(("note", n), ("picture", pictures[i])))), ("text", text), ("sleepingText", sleeping), ("range", 3f));
            return bird;
        }

        static void BuildFrame(Transform parent)
        {
            Transform t = Group("DrawingFrame", parent);
            t.localPosition = new Vector3(-3.05f, 1.75f, 8.86f);
            Solid("Frame", t, Vector3.zero, new Vector3(0.95f, 0.75f, 0.06f));
            GameObject[] pieces = Enumerable.Range(1, 5).Select(i => MansionArt.Part("Drawing" + i, t, new Vector3(0f, 0f, 0.001f), Quaternion.identity, 0.94f)).ToArray();
            Set(t.gameObject.AddComponent<CollectionFrame>(), ("view", View(t, new Vector3(0f, -0.04f, -0.80f), Vector3.zero)), ("itemIds", MansionContent.Drawings), ("pieces", pieces),
                ("emptyText", "빈 액자다. 아래에 '서아, 일곱 살'이라고 적혀 있다. 그림은 어디로 갔을까?"),
                ("partText", "조각난 그림이 조금씩 맞춰지고 있다. 방마다 한 조각씩 있는 것 같다."),
                ("fullText", "그림이 완성됐다. 할아버지와 어린 엄마가 손을 잡고 시계탑 앞에 서 있다."));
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
                ("face", face), ("hourHand", hour), ("minuteHand", minute), ("midnightFact", FactId.PuzzleSolved(MansionContent.Minute)),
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
            Drawing(2, t, new Vector3(3.12f, 0.50f, 13.48f), Quaternion.Euler(90f, 65f, 0f), "", "안락의자 위에서 어린아이가 그린 그림 조각을 찾았다.");
            Companion(t, new Vector3(3.62f, 1.21f, 11.75f), 90f, "태엽 새가 책상 쪽으로 고개를 돌린다. 할아버지의 일기가 펼쳐져 있다.");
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
            Solid("Armchair", t, new Vector3(3.2f, 0.21f, 13.5f), new Vector3(0.9f, 0.42f, 0.9f)); // 앉는 자리 위의 그림 조각을 덮지 않는 높이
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
            var books = new Transform[special.Length];
            for (int i = 0; i < special.Length; i++)
            {
                Transform book = Group("Book_" + special[i].id, t);
                book.localPosition = new Vector3(-0.375f + i * 0.25f, 1.555f, 0f);
                Solid("Cover", book, Vector3.zero, new Vector3(0.2f, 0.45f, 0.3f));
                MansionArt.Part(special[i].part, book, Vector3.zero, Quaternion.identity);
                books[i] = book;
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
                ("solvedText", "덜컹! 책장 아래의 비밀 칸이 열렸다."),
                ("pieces", special.Select((b, i) => Row(("id", b.id), ("label", b.label), ("body", books[i])))),
                ("answer", new[] { "snow", "cherry", "maple", "sunflower" }));
        }

        static void BuildWorkshop(Transform world)
        {
            Transform t = Group("Workshop", world);
            string door = FactId.PuzzleSolved(MansionContent.WorkshopDoor), solved = FactId.PuzzleSolved(MansionContent.Gears);
            workshopDoor = Door("WorkshopDoor", t, -3.5f, 16.1f, 1.2f, door, DoorOpen);
            MansionArt.Part("WorkshopDoor", workshopDoor.transform, Vector3.zero, Quaternion.identity);
            Sign(workshopDoor.transform, "공방");
            Set(workshopDoor.gameObject.AddComponent<KeyDoor>(), ("puzzleId", MansionContent.WorkshopDoor), ("keyItemId", MansionContent.WorkshopKey),
                ("lockedText", "'공방'이라고 적힌 문이다. 열쇠가 있어야 열 수 있다."), ("openText", "열쇠가 부드럽게 돌아간다. 공방 문이 열렸다."));

            Transform print = Group("Blueprint", t);
            print.localPosition = new Vector3(3.97f, 1.55f, 17.5f);
            print.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Solid("Sheet", print, Vector3.zero, new Vector3(0.94f, 0.68f, 0.03f));
            MansionArt.Part("Blueprint", print, Vector3.zero, Quaternion.identity);
            Set(print.gameObject.AddComponent<ClueStation>(), ("view", View(print, new Vector3(0f, 0f, -0.74f), Vector3.zero)),
                ("clueId", MansionContent.Blueprint), ("text", "태엽 새의 설계도다. 태엽이 세 번 돌면 새는 한 번 운다고 적혀 있다."));

            BuildGears(t, solved);
            BuildDoll(t, solved);
            Drawing(3, t, new Vector3(-2.95f, 0.455f, 20.15f), Quaternion.Euler(90f, -60f, 0f), "", "작업 의자 위에 그림 조각이 놓여 있었다. 할아버지가 일하며 바라보았을까?");
            Companion(t, new Vector3(3.55f, 0.46f, 21.05f), 60f, "태엽 새가 벽의 설계도와 톱니바퀴 판을 번갈아 바라본다.");
        }

        static void BuildGears(Transform parent, string solved)
        {
            Transform t = Group("GearBoard", parent);
            t.localPosition = new Vector3(3.93f, 1.42f, 19.3f);
            t.localRotation = Quaternion.Euler(0f, 90f, 0f); // 앞면이 방 안쪽을 본다. 지역 +X는 남쪽이다.
            Solid("Board", t, new Vector3(0f, 0f, 0.02f), new Vector3(1.5f, 1.05f, 0.05f));
            Solid("Tray", t, new Vector3(0f, -0.56f, -0.12f), new Vector3(1.5f, 0.035f, 0.30f));

            Transform Gear(int teeth, Vector3 at)
            {
                Transform g = Group("Gear" + teeth, t);
                g.localPosition = at;
                MansionArt.Part("Gear" + teeth, g, Vector3.zero, Quaternion.identity);
                float r = teeth * 0.004f + 0.012f;
                g.gameObject.AddComponent<BoxCollider>().size = new Vector3(r * 2f, r * 2f, 0.05f);
                return g;
            }
            Transform driver = Gear(12, new Vector3(-0.42f, 0.12f, -0.035f));
            Transform[] axles = new[] { -0.30f, -0.084f }.Select((x, i) => { Transform a = Group("Axle" + i, t); a.localPosition = new Vector3(x, 0.12f, -0.035f); return a; }).ToArray();
            (int teeth, string label, Vector3 at)[] gears =
            {
                (18, "작은 톱니", new Vector3(-0.45f, -0.462f, -0.10f)), (24, "중간 톱니", new Vector3(-0.10f, -0.4385f, -0.10f)), (36, "큰 톱니", new Vector3(0.35f, -0.39f, -0.10f)),
            };
            Transform[] bodies = gears.Select(g => Gear(g.teeth, g.at)).ToArray();
            Bird("WorkshopBird", t, new Vector3(0.42f, 0.615f, -0.10f), Quaternion.identity, solved, true, MansionContent.SongClue,
                "새가 다섯 번 노래한다. 울 때마다 날개 위에 문양이 빛난다.", "멈춰 있는 태엽 새다. 톱니바퀴 판에서 이어진 축이 새를 받치고 있다.");
            Set(t.gameObject.AddComponent<GearStation>(), ("view", View(t, new Vector3(0.05f, 0.33f, -1.75f), Vector3.zero)), ("puzzleId", MansionContent.Gears),
                ("driverTeeth", 12), ("ratio", 3), ("spacing", new[] { 30, 54 }), ("driver", driver), ("axles", axles),
                ("gears", gears.Select((g, i) => Row(("teeth", g.teeth), ("label", g.label), ("body", bodies[i])))),
                ("introText", "빈 축이 두 개 있다. 아래 톱니바퀴를 골라 왼쪽부터 끼워 보자."),
                ("bigText", "너무 커서 옆 톱니에 걸린다."), ("smallText", "톱니가 서로 닿지 않아 돌지 않는다."), ("fitText", "딱 맞물렸다. 다음 축도 채워 보자."),
                ("solvedText", "톱니바퀴가 돌기 시작했다. 태엽 새가 눈을 떴다!"));
        }

        static void BuildDoll(Transform parent, string solved)
        {
            Vector3 from = new Vector3(-3.0f, 0f, 21.35f), to = new Vector3(1.0f, 0f, 21.35f);
            Transform t = Group("Doll", parent);
            t.localPosition = from;
            t.localRotation = Quaternion.Euler(0f, -40f, 0f);
            MansionArt.Part("Doll", t, Vector3.zero, Quaternion.identity);
            Transform Piece(string name, Vector3 at) { Transform p = Group(name, t); p.localPosition = at; MansionArt.Part(name, p, Vector3.zero, Quaternion.identity); return p; }
            Transform left = Piece("LegL", new Vector3(-0.042f, 0.21f, 0f)), right = Piece("LegR", new Vector3(0.042f, 0.21f, 0f)), key = Piece("WindKey", new Vector3(0f, 0.35f, 0.065f));
            GameObject touch = Solid("Touch", t, new Vector3(0f, 0.33f, 0f), new Vector3(0.34f, 0.66f, 0.30f));
            touch.GetComponent<BoxCollider>().isTrigger = true;
            Set(t.gameObject.AddComponent<Walker>(), ("fact", solved), ("from", from), ("to", to), ("leftLeg", left), ("rightLeg", right), ("key", key));
            Set(t.gameObject.AddComponent<MessageObject>(), ("text", "또각또각 걷는 태엽 인형이다. 밤마다 들리던 발소리는 너였구나."), ("range", 2.4f));
            Set(t.gameObject.AddComponent<FactShow>(), ("fact", solved), ("target", touch));
        }

        static void BuildCourtyard(Transform world)
        {
            Transform t = Group("Courtyard", world);
            string gears = FactId.PuzzleSolved(MansionContent.Gears), solved = FactId.PuzzleSolved(MansionContent.Chimes);
            yardDoor = Door("YardDoor", t, 1.4f, 22.5f, 1.2f, gears, DoorOpen);
            MansionArt.Part("YardDoor", yardDoor.transform, Vector3.zero, Quaternion.identity);
            Set(yardDoor.gameObject.AddComponent<MessageObject>(), ("text", "안뜰로 나가는 문이다. 문틀의 쇠줄이 톱니바퀴 판으로 이어져 있다."), ("silentWhenOpen", yardDoor));

            foreach ((float x0, float x1, float z0, float z1) in new[] { (-7f, -5.82f, 23.32f, 27.68f), (5.82f, 7f, 23.52f, 28.48f), (-7f, -5.82f, 30.52f, 34.68f) })
                Solid("Planter", t, new Vector3((x0 + x1) / 2f, 0.14f, (z0 + z1) / 2f), new Vector3(x1 - x0, 0.28f, z1 - z0));

            Transform fountain = Group("Fountain", t);
            fountain.localPosition = new Vector3(0f, 0f, 28.6f);
            for (int i = 0; i < 2; i++) Solid("Basin", fountain, new Vector3(0f, 0.27f, 0f), new Vector3(2.4f, 0.54f, 2.4f)).transform.localRotation = Quaternion.Euler(0f, 45f * i, 0f);
            Solid("Pillar", fountain, new Vector3(0f, 0.6f, 0f), new Vector3(0.5f, 1.06f, 0.5f));
            Transform cap = Group("Cap", fountain);
            cap.localPosition = new Vector3(0f, 1.13f, 0f);
            MansionArt.Part("FountainCap", cap, Vector3.zero, Quaternion.identity);
            MansionArt.Rod(cap, new Vector3(0f, -0.24f, 0.05f), 0.02f, 0.5f);
            Solid("Shape", cap, new Vector3(0f, 0.17f, 0f), new Vector3(0.5f, 0.34f, 0.5f));
            var lift = cap.gameObject.AddComponent<FactMover>();
            Set(lift, ("fact", solved), ("openOffset", new Vector3(0f, 0.45f, 0f)), ("duration", 2.6f));
            Set(fountain.gameObject.AddComponent<MessageObject>(), ("text", "물이 말라 가는 분수다. 가운데 꽃봉오리 모양 뚜껑이 꼭 닫혀 있다."), ("silentWhenOpen", lift), ("range", 2.6f));
            Pickup("Lens", t, new Vector3(0f, 1.313f, 28.46f), MansionContent.Lens, solved, "분수 안에 달빛처럼 맑은 렌즈가 숨어 있었다.",
                v => MansionArt.Part("Lens", v, Vector3.zero, Quaternion.identity), new Vector3(0.36f, 0.42f, 0.24f), 3f);

            // 벤치는 좌판과 등받이를 나눈다. 한 상자로 덮으면 좌판 위의 그림을 누를 수 없다.
            Solid("BenchSeat", t, new Vector3(-5.355f, 0.24f, 29.295f), new Vector3(0.55f, 0.48f, 1.01f));
            Solid("BenchBack", t, new Vector3(-5.60f, 0.49f, 29.295f), new Vector3(0.06f, 0.98f, 1.01f));
            BuildChimes(t);
            Drawing(4, t, new Vector3(-5.30f, 0.55f, 29.35f), Quaternion.Euler(90f, -70f, 0f), "", "벤치 위의 젖은 종이는 그림 조각이었다. 물감이 번지지 않아 다행이다.");
            Companion(t, new Vector3(-0.95f, 0.53f, 27.55f), 30f, "태엽 새가 바람에 흔들리는 풍경 쪽으로 날개를 까딱인다.");
        }

        static void BuildChimes(Transform parent)
        {
            Transform t = Group("Chimes", parent);
            t.localPosition = new Vector3(4.3f, 0f, 33.2f);
            foreach (float x in new[] { -0.95f, 0.95f }) Solid("Post", t, new Vector3(x, 1.14f, 0f), new Vector3(0.12f, 2.28f, 0.12f));
            Solid("Bar", t, new Vector3(0f, 2.26f, 0f), new Vector3(1.9f, 0.10f, 0.08f));
            float[] length = { 1f, 0.84f, 0.70f, 0.52f };
            Transform[] bodies = new Transform[4];
            GameObject[] glows = new GameObject[4];
            for (int i = 0; i < 4; i++)
            {
                float middle = -0.14f - length[i] * 0.5f;
                bodies[i] = Group("Chime_" + Notes[i], t);
                bodies[i].localPosition = new Vector3(-0.66f + i * 0.44f, 2.28f, 0f);
                MansionArt.Part("Chime" + i, bodies[i], Vector3.zero, Quaternion.identity);
                var box = bodies[i].gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, middle, -0.01f); box.size = new Vector3(0.22f, length[i] + 0.12f, 0.12f);
                glows[i] = MansionArt.HaloRing(bodies[i], new Vector3(0f, middle, -0.056f), 0.34f);
            }
            SongBird bird = Bird("YardBird", t, new Vector3(0f, 2.335f, 0f), Quaternion.identity, "", false, MansionContent.SongClue,
                "풍경 위의 태엽 새가 다시 노래한다. 빛나는 문양의 순서를 잘 보자.", "");
            Set(t.gameObject.AddComponent<ChimeStation>(), ("view", View(t, new Vector3(0f, 1.95f, -1.85f), Vector3.zero)), ("puzzleId", MansionContent.Chimes), ("range", 2.4f),
                ("chimes", Notes.Select((n, i) => Row(("note", n), ("label", NoteNames[i]), ("body", bodies[i]), ("glow", glows[i])))), ("song", Song), ("bird", bird),
                ("introText", "길이가 다른 풍경 네 개에 문양이 새겨져 있다. 새의 노래와 같은 문양이다."),
                ("wrongText", "새가 고개를 갸웃한다. 새를 눌러 노래를 다시 들어 보자."), ("solvedText", "맑은 소리가 안뜰을 채우자 분수가 움직인다!"));
        }

        static void BuildTower(Transform world)
        {
            Transform t = Group("Tower", world);
            string lensUsed = FactId.ItemUsed(MansionContent.Lens), code = FactId.PuzzleSolved(MansionContent.Moon);
            towerDoor = Door("TowerDoor", t, -2.6f, 35.1f, 1.2f, FactId.PuzzleSolved(MansionContent.Chimes), DoorOpen);
            MansionArt.Part("TowerDoor", towerDoor.transform, Vector3.zero, Quaternion.identity);
            Set(towerDoor.gameObject.AddComponent<MessageObject>(), ("text", "시계탑으로 가는 문이다. 가운데에 음표와 네 가지 문양이 새겨져 있다."), ("silentWhenOpen", towerDoor));

            void Box(string name, float x0, float x1, float y0, float y1, float z0, float z1) =>
                Solid(name, t, new Vector3(x0 + x1, y0 + y1, z0 + z1) / 2f, new Vector3(x1 - x0, y1 - y0, z1 - z0));
            Box("MachineLow", -1.95f, 1.95f, 0f, 0.9f, 40.72f, 41.2f);
            Box("MachineTop", -1.95f, 1.95f, 1.82f, 1.98f, 40.72f, 41.2f);
            Box("MachineLeft", -1.95f, -0.45f, 0.9f, 1.82f, 40.72f, 41.2f);
            Box("MachinePost", 0.45f, 0.62f, 0.9f, 1.82f, 40.72f, 41.2f);
            Box("MachineEnd", 1.78f, 1.95f, 0.9f, 1.82f, 40.72f, 41.2f);
            Box("MachineBack", 0.62f, 1.78f, 0.9f, 1.82f, 41.11f, 41.2f);

            Transform dial = Group("BigDial", t);
            dial.localPosition = new Vector3(0f, 3.35f, 41.12f);
            MansionArt.Part("BigDial", dial, Vector3.zero, Quaternion.identity);
            Transform Hand(string name)
            {
                Transform h = Group("Big" + name, dial);
                MansionArt.Part(name, h, new Vector3(0f, 0f, -0.012f), Quaternion.identity).transform.localScale = new Vector3(6.25f, 6.25f, 2f);
                return h;
            }
            Transform hour = Hand("HourHand"), minute = Hand("MinuteHand");
            GameObject marks = MansionArt.MoonMarks(dial, new Vector3(0f, 0f, -0.05f));
            Set(dial.gameObject.AddComponent<FactShow>(), ("fact", lensUsed), ("target", marks));

            Transform stand = Group("LensStand", t);
            stand.localPosition = new Vector3(-2.75f, 1.12f, 38f);
            Solid("Pillar", stand, new Vector3(0f, -0.56f, 0f), new Vector3(0.46f, 1.12f, 0.46f));
            Solid("Top", stand, new Vector3(0f, 0.15f, 0f), new Vector3(0.36f, 0.34f, 0.36f));
            Transform placed = Group("Placed", stand);
            MansionArt.Part("Lens", placed, new Vector3(0f, 0.183f, 0f), Quaternion.Euler(0f, 62f, 0f));
            Transform beams = Group("MoonBeams", t);
            Vector3 lens = new Vector3(-2.75f, 1.305f, 38f), moon = new Vector3(1f, -0.78f, 0.22f).normalized;
            MansionArt.Beam("BeamIn", beams, lens - moon * 1.6f, lens, 0.09f, 0.07f, 0.2f);
            MansionArt.Beam("BeamOut", beams, lens, new Vector3(0f, 3.35f, 41.05f), 0.06f, 0.95f, 0.75f);
            Set(stand.gameObject.AddComponent<FactShow>(), ("fact", lensUsed), ("target", beams.gameObject));
            Set(stand.gameObject.AddComponent<ItemSlot>(), ("view", LookView(stand, new Vector3(0.85f, 0.45f, -0.75f), new Vector3(0f, 0.12f, 0f))), ("itemId", MansionContent.Lens), ("placed", placed.gameObject),
                ("emptyText", "창가에 빈 받침대가 있다. 달빛이 바로 이 자리로 쏟아진다. 둥근 것을 올려놓는 홈이 있다."),
                ("placedText", "달빛이 렌즈를 지나 커다란 문자판으로 뻗어 나간다. 문자판에 문양이 떠올랐다!"));

            BuildCode(t, lensUsed);
            BuildFinale(t, dial, hour, minute, code);
            Drawing(5, t, new Vector3(2.98f, 0.80f, 36.1f), Quaternion.Euler(90f, 40f, 0f), "", "나무 상자 위에서 그림 조각을 찾았다. 시계탑이 그려진 조각이다.");
            Companion(t, new Vector3(-0.35f, 1.98f, 40.95f), -15f, "태엽 새가 창가의 빈 받침대를 내려다본다.");
        }

        static Transform LookView(Transform parent, Vector3 at, Vector3 target)
        {
            Transform v = View(parent, at, Vector3.zero);
            v.localRotation = Quaternion.LookRotation(target - at);
            return v;
        }

        static void BuildCode(Transform parent, string lensUsed)
        {
            Transform t = Group("CodeLock", parent);
            t.localPosition = new Vector3(0f, 1.36f, 40.80f);
            Solid("Plate", t, new Vector3(0f, 0f, 0.20f), new Vector3(0.9f, 0.92f, 0.36f));
            var wheels = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                wheels[i] = Group("Wheel" + i, t);
                wheels[i].localPosition = new Vector3(-0.165f + i * 0.11f, 0f, 0f);
                MansionArt.Part("Wheel", wheels[i], Vector3.zero, Quaternion.identity);
                wheels[i].gameObject.AddComponent<SphereCollider>().radius = 0.092f; // 돌아가도 모양이 같다.
            }
            Transform lever = Group("CodeLever", t);
            lever.localPosition = new Vector3(0.27f, -0.06f, -0.06f);
            MansionArt.Part("Lever", lever, Vector3.zero, Quaternion.identity);
            var grip = lever.gameObject.AddComponent<BoxCollider>();
            grip.center = new Vector3(0f, 0.07f, -0.04f); grip.size = new Vector3(0.09f, 0.20f, 0.12f);
            Set(t.gameObject.AddComponent<CodeStation>(), ("view", View(t, new Vector3(0f, 0.06f, -0.85f), Vector3.zero)), ("puzzleId", MansionContent.Moon), ("requiredFact", lensUsed),
                ("answer", MansionContent.MoonAnswer), ("wheels", wheels), ("lever", lever),
                ("blockedText", "숫자 바퀴 네 개가 달린 자물쇠다. 무엇을 뜻하는 숫자인지 아직 알 수 없다."),
                ("introText", "문자판의 문양이 숫자를 가리킨다. 어떤 순서로 읽어야 할까?"),
                ("wrongText", "레버가 걸려 움직이지 않는다. 순서가 다른 것 같다."), ("solvedText", "찰칵! 시계 장치의 덮개가 스르륵 내려갔다."));
        }

        static void BuildFinale(Transform parent, Transform dial, Transform hour, Transform minute, string code)
        {
            Transform cover = Group("Cover", parent);
            cover.localPosition = new Vector3(1.2f, 1.36f, 40.70f);
            Solid("Lid", cover, Vector3.zero, new Vector3(1.17f, 0.93f, 0.03f));
            MansionArt.Part("Cover", cover, Vector3.zero, Quaternion.identity);
            var slide = cover.gameObject.AddComponent<FactMover>();
            Set(slide, ("fact", code), ("openOffset", new Vector3(0f, -0.90f, 0f)), ("duration", 1.8f));
            Set(cover.gameObject.AddComponent<MessageObject>(), ("text", "시계 장치를 덮은 나무판이다. 옆의 숫자 자물쇠와 이어져 있다."), ("silentWhenOpen", slide));
            GameObject face = Solid("Face", dial, new Vector3(0f, 0f, 0.02f), new Vector3(2f, 2f, 0.05f));
            Set(face.AddComponent<MessageObject>(), ("text", "이 커다란 시계도 11시 59분에 멈춰 있다."), ("silentWhenOpen", slide), ("range", 3f));

            Transform letter = Group("Letter", parent);
            letter.localPosition = new Vector3(0.90f, 1.235f, 41.02f);
            letter.localRotation = Quaternion.Euler(10f, 0f, 0f);
            Solid("Sheet", letter, Vector3.zero, new Vector3(0.30f, 0.40f, 0.02f));
            MansionArt.Part("Letter", letter, Vector3.zero, Quaternion.identity);
            Set(letter.gameObject.AddComponent<ClueStation>(), ("view", View(letter, new Vector3(0f, 0f, -0.42f), Vector3.zero)), ("clueId", MansionContent.Letter),
                ("text", "할아버지가 엄마에게 남긴 편지다."));

            Transform machine = Group("CrankMachine", parent);
            machine.localPosition = new Vector3(1.52f, 1.36f, 40.93f);
            Solid("Shaft", machine, new Vector3(0f, 0f, 0.05f), new Vector3(0.50f, 0.80f, 0.16f));
            Transform crank = Group("CrankHandle", machine);
            MansionArt.Part("Crank", crank, new Vector3(0.12f, 0f, 0f), Quaternion.Euler(-90f, 0f, 0f));
            Set(machine.gameObject.AddComponent<CrankStation>(), ("view", LookView(machine, new Vector3(-1.15f, 1.05f, -3.55f), new Vector3(-1.15f, 1.0f, 0f))),
                ("puzzleId", MansionContent.Minute), ("crankItemId", MansionContent.Crank), ("crank", crank), ("hourHand", hour), ("minuteHand", minute), ("totalDegrees", 720f),
                ("missingText", "네모난 축이 드러났다. 손잡이를 꽂아 돌릴 수 있을 것 같다."), ("pickText", "가방에서 크랭크를 골라 보자."),
                ("insertedText", "크랭크가 꼭 맞는다. 천천히 돌려 보자."), ("solvedText", "멈춰 있던 마지막 1분이 흘렀다. 자정이다."));
        }

        // ---- 연출과 최적화 ----

        static void BuildMood(Transform world)
        {
            var (gentle, wake) = MansionArt.Moods();
            Material lit = MansionArt.Kit.Mat("lamp_on");
            Set(new GameObject("MoodDirector").AddComponent<MoodDirector>(), ("gentle", gentle), ("wake", wake), ("wakeFact", FactId.PuzzleSolved(MansionContent.Minute)),
                ("lamps", MansionArt.SleepingLamps().Select(l => Row(("renderer", l.renderer), ("slot", l.slot), ("lit", lit)))));
        }

        static void BuildCulling(Transform world, Camera view)
        {
            (string id, Bounds bounds)[] zones =
            {
                ("Hall", MansionArt.Box(-4.1f, 4.1f, Height, -0.05f, 9f)), ("Study", MansionArt.Box(-4.1f, 4.1f, Height, 9f, 16.1f)), ("Workshop", MansionArt.Box(-4.1f, 4.1f, Height, 16.1f, 22.5f)),
                ("Courtyard", MansionArt.Box(-7.1f, 7.1f, 12f, 22.5f, 35.1f)), ("Tower", MansionArt.Box(-3.6f, 3.6f, 5.2f, 35.1f, 41.3f)), ("Porch", MansionArt.Box(-6f, 6f, 4f, -6f, -0.05f)),
            };
            Bounds Gap(float x0, float x1, float top, float z) => MansionArt.Box(x0, x1, top, z - 0.1f, z + 0.1f);
            (int a, int b, Bounds opening, FactMover door)[] portals =
            {
                (0, 1, Gap(1.4f, 2.6f, 2.2f, 9f), studyDoor), (1, 2, Gap(-3.5f, -2.3f, 2.2f, 16.1f), workshopDoor), (2, 3, Gap(1.4f, 2.6f, 2.2f, 22.5f), yardDoor),
                (3, 4, Gap(-2.6f, -1.4f, 2.2f, 35.1f), towerDoor), (0, 5, Gap(-0.9f, 0.9f, 2.3f, -0.05f), entranceDoor),
            };
            Transform art = world.Find("Art");
            Set(new GameObject("ZoneCulling").AddComponent<ZoneCulling>(), ("view", view),
                ("zones", zones.Select(z => Row(("id", z.id), ("bounds", z.bounds), ("roots", new[] { world.Find(z.id), art.Find(z.id) }.Where(r => r))))),
                ("portals", portals.Select(p => Row(("a", p.a), ("b", p.b), ("opening", p.opening), ("door", p.door)))));
        }
    }
}
