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
    /// <summary>맵 2의 씬을 만든다. 걷는 자리는 구역마다 떨어진 판이고, 사이는 탈것(Ride)으로 오간다. 다시 실행하면 덮어쓴다.</summary>
    public static class KitchenScene
    {
        public const string Folder = "Assets/_Project/Maps/Kitchen";
        public const string ScenePath = Folder + "/Kitchen.unity";
        public const string MapPath = Folder + "/Kitchen_Map.asset";
        const float Counter = 27f, Deck = 31.2f, Desk = 22f;

        static FirstPersonPlayer player;
        static InteractionController control;
        static Transform robotBody;

        [MenuItem("Escape Room/맵 2 다시 만들기 (조명 굽기 포함)")]
        public static void Build()
        {
            MapDefinition map = Map(MapPath);
            KitchenContent.Fill(map);
            EditorUtility.SetDirty(map);

            KitchenArt.Begin();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Transform world = new GameObject("World").transform;
            KitchenArt.Dress(world);
            Camera view = Systems(world, map, new Vector3(20f, Counter, 37.5f), -80f, KitchenArt.Box(-48f, 92f, -1f, 36f, -34f, 45f));
            view.farClipPlane = 220f;
            player = UnityEngine.Object.FindAnyObjectByType<FirstPersonPlayer>();
            control = UnityEngine.Object.FindAnyObjectByType<InteractionController>();
            Set(player, ("speed", 4.4f)); // 넓은 주방을 답답하지 않게 걷는다.

            Transform inside = Group("Interior", world), outside = Group("Veranda", world);
            BuildCounter(inside);
            BuildShelf(inside);
            BuildFloor(inside);
            BuildVeranda(outside);
            BuildBench(inside);
            BuildMood(world);
            BuildCulling(world, view);

            map.voices = VoiceTools.Bind(map, Folder, "Kitchen");
            EditorUtility.SetDirty(map);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            KitchenArt.Bake(scene);
            Debug.Log("맵 2를 만들었습니다: " + ScenePath);
        }

        // ---- 도우미 ----

        static string Solved(string puzzle) => KitchenContent.Solved(puzzle);

        /// <summary>걷는 판. 윗면이 y에 오고, 걷지 않는 곳에는 판을 두지 않는다.</summary>
        static void Walkway(Transform parent, float y, float x0, float x1, float z0, float z1) =>
            Solid("Walkway", parent, new Vector3((x0 + x1) / 2f, y - 0.25f, (z0 + z1) / 2f), new Vector3(x1 - x0, 0.5f, z1 - z0));

        static void Show(string fact, GameObject target, bool hide = false) =>
            Set(target.transform.parent.gameObject.AddComponent<FactShow>(), ("fact", fact), ("hide", hide), ("target", target));

        static Transform LookFrom(Transform parent, Vector3 at, Vector3 target)
        {
            Transform t = Group("View", parent);
            t.SetPositionAndRotation(at, Quaternion.LookRotation(target - at));
            return t;
        }

        static void Clue(string id, Transform parent, Vector3 at, float yaw, float scale, int cell, string text)
        {
            Transform t = Group("Clue_" + cell, parent);
            t.localPosition = at; t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            KitchenArt.Part("Note" + cell, t, Vector3.zero, 0f, scale);
            Solid("Sheet", t, Vector3.zero, new Vector3(scale * 1.05f, scale * 1.05f, 0.3f));
            Set(t.gameObject.AddComponent<ClueStation>(), ("view", View(t, new Vector3(0f, 0f, -1.25f * scale), Vector3.zero)), ("clueId", id), ("text", text), ("range", 3.5f));
        }

        static void Note(int number, Transform parent, Vector3 at, Vector3 euler, float scale = 1.2f) =>
            Pickup("Note" + number, parent, at, KitchenContent.Notes[number - 1], "", KitchenContent.NoteTexts[number - 1], v =>
            {
                v.localRotation = Quaternion.Euler(euler);
                KitchenArt.Part("Note" + (number - 1), v, Vector3.zero, 0f, scale);
            }, new Vector3(scale * 1.1f, scale * 1.1f, 0.5f), 3.2f);

        static void Companion(string zone, Transform parent, Vector3 at, float yaw, string text)
        {
            Transform t = Group("Ladybug" + zone, parent);
            t.localPosition = at; t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Ladybug(t, 1.1f);
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.45f, 0f); box.size = new Vector3(1.5f, 1.1f, 1.7f);
            Set(t.gameObject.AddComponent<MessageObject>(), ("text", text), ("range", 3f));
        }

        static void Ladybug(Transform parent, float scale) { foreach (string n in new[] { "Ladybug", "ShellL", "ShellR" }) KitchenArt.Part(n, parent, Vector3.zero, 0f, scale); }

        /// <summary>탈것. path의 각 점은 눈의 자리와 바라보는 곳이다.</summary>
        static Ride AddRide(GameObject target, string fact, string locked, string text, string cue, float seconds, Vector3 arrive, float yaw, Transform vehicle, Vector3 offset, params (Vector3 at, Vector3 look)[] path)
        {
            Transform holder = Group("Ride_" + target.name, target.transform.parent);
            Transform[] points = path.Select((p, i) => { Transform t = Group("Path" + i, holder); t.SetPositionAndRotation(p.at, Quaternion.LookRotation(p.look - p.at)); return t; }).ToArray();
            Transform eye = Group("View", holder), end = Group("Arrival", holder);
            eye.SetPositionAndRotation(points[0].position, points[0].rotation);
            end.SetPositionAndRotation(arrive, Quaternion.Euler(0f, yaw, 0f));
            var ride = target.AddComponent<Ride>();
            Set(ride, ("view", eye), ("requiredFact", fact), ("lockedText", locked), ("rideText", text), ("player", player), ("control", control), ("path", points), ("seconds", seconds),
                ("vehicle", vehicle), ("vehicleOffset", offset), ("arrival", end), ("cue", cue), ("range", 3.4f));
            return ride;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // ---- 조리대 (P1) ----

        static void BuildCounter(Transform world)
        {
            Transform t = Group("Counter", world);
            Walkway(t, Counter, -2f, 27f, 28f, 44.4f);
            Solid("Backsplash", t, V(0f, 48f, 44.9f), V(108f, 42f, 0.4f));

            Transform scale = Group("Scale", t);
            Solid("Base", scale, V(3f, 27.4f, 40f), V(5.4f, 0.8f, 5.4f)); Solid("Post", scale, V(3f, 32f, 40f), V(0.9f, 9.4f, 0.9f));
            Transform beam = Group("Beam", scale), left = Group("LeftPan", scale), right = Group("RightPan", scale);
            beam.localPosition = V(3f, 35.6f, 40f); left.localPosition = V(-2f, Deck, 40f); right.localPosition = V(8f, Deck, 40f);
            KitchenArt.Part("Beam", beam); KitchenArt.Part("Pan", left); KitchenArt.Part("Pan", right); KitchenArt.Part("Walnut", right, V(0f, 0f, 0f), 30f, 0.86f);
            foreach (Transform pan in new[] { left, right }) Solid("Dish", pan, V(0f, 0.05f, 0f), V(3.4f, 0.4f, 3.4f));
            Solid("Nut", right, V(0f, 1f, 0f), V(1.8f, 1.8f, 1.8f));
            Transform[] slots = new[] { V(-0.62f, 0f, -0.55f), V(0.62f, 0f, -0.55f), V(-0.62f, 0f, 0.62f), V(0.62f, 0f, 0.62f) }.Select((p, i) => { Transform s = Group("Slot" + i, left); s.localPosition = p; return s; }).ToArray();
            (string label, int grams, string part, float x, float z, float size, float tap)[] pieces =
            {
                ("각설탕 하나", 4, "Sugar", 1.2f, 34.2f, 1.15f, 1.1f), ("각설탕 둘", 4, "Sugar", 2.9f, 34.8f, 1.15f, 1.1f), ("블루베리 하나", 2, "Blueberry", 4.6f, 34.1f, 1.15f, 1.1f),
                ("블루베리 둘", 2, "Blueberry", 6.1f, 34.9f, 1.15f, 1.1f), ("아몬드 하나", 1, "Almond", 7.6f, 34.1f, 0.95f, 1.2f), ("아몬드 둘", 1, "Almond", 9.2f, 34.8f, 0.95f, 1.2f),
            };
            Transform[] bodies = pieces.Select((p, i) =>
            {
                Transform b = Group("Piece" + i, scale);
                b.localPosition = V(p.x, Counter, p.z);
                KitchenArt.Part(p.part, b, Vector3.zero, i * 37f, p.size);
                Solid("Tap", b, V(0f, 0.5f, 0f), V(p.tap, 1f, p.tap));
                return b;
            }).ToArray();
            Set(scale.gameObject.AddComponent<BalanceStation>(), ("view", LookFrom(scale, V(3f, 33.6f, 26.4f), V(3f, 31.2f, 40f))), ("range", 3.2f), ("puzzleId", KitchenContent.Scale), ("targetGrams", 11),
                ("pieces", pieces.Select((p, i) => Row(("label", p.label), ("grams", p.grams), ("body", bodies[i])))), ("easyPieces", new[] { 0, 1 }),
                ("beam", beam), ("leftPan", left), ("rightPan", right), ("slots", slots), ("armLength", 5f), ("panDrop", 4.4f), ("degreesPerGram", 2f), ("maxTilt", 13f),
                ("introText", "오른쪽 접시에 11그램 호두가 있다. 왼쪽 접시의 네 칸을 채워 균형을 맞추자."), ("lightText", "아직 호두가 더 무겁다."), ("heavyText", "이번엔 이쪽이 너무 무겁다."),
                ("fullText", "네 칸이 다 찼다. 올려 둔 것을 눌러 내려놓자."), ("solvedText", "딱 맞았다! 접시가 선반과 나란해졌다."));
            Clue(KitchenContent.ScaleNote, t, V(9.4f, 28.5f, 39.2f), 14f, 2.2f, 7, "이모의 쪽지다. 저울 접시를 다리로 쓰라는 걸까?");

            GameObject fork = Solid("ForkLadder", t, V(-1.4f, 29f, 34.6f), V(1.9f, 4.4f, 5f));
            AddRide(fork, Solved(KitchenContent.Scale), "포크로 만든 사다리다. 끝에 걸린 저울 접시가 기울어서 아직 건널 수 없다.", "포크 사다리를 타고 올라가자!", "ride.climb", 4.5f,
                V(-6.4f, Deck, 40.4f), -80f, null, Vector3.zero,
                (V(-1.1f, 28.6f, 30.6f), V(-1.8f, 31.5f, 38f)), (V(-1.5f, 31f, 34.6f), V(-2f, 33f, 41f)), (V(-1.9f, 33.4f, 38.6f), V(-6f, 32.6f, 41f)), (V(-3.4f, 33f, 40.2f), V(-12f, 32.4f, 41.4f)), (V(-6.4f, 32.7f, 40.4f), V(-20f, 32.5f, 42.8f)));
            Note(1, t, V(16.6f, 27.75f, 40.4f), V(-12f, -28f, 0f));
            Companion("Counter", t, V(13.2f, Counter, 34.6f), 100f, "또또가 저울 쪽으로 더듬이를 까딱인다. 가운데 있는 쪽지도 읽어 보라는 것 같다.");
            Tell(t, "Teabag", V(23.5f, 29.4f, 41.2f), V(7f, 4.8f, 5.4f), "찻주전자다. 여기 빠지면 큰일 나겠다.");
                    }

        /// <summary>눌러 보면 한마디 하는 큰 소품.</summary>
        static void Tell(Transform parent, string name, Vector3 at, Vector3 size, string text)
        {
            Set(Solid(name, parent, at, size).AddComponent<MessageObject>(), ("text", text), ("range", 4f));
        }

        // ---- 양념 선반 (P2) ----

        static void BuildShelf(Transform world)
        {
            Transform t = Group("Shelf", world);
            Walkway(t, Deck, -22f, -4.1f, 38.5f, 44.4f);
            Solid("Back", t, V(-13.1f, 36.5f, 44.6f), V(18.6f, 18.6f, 0.3f)); Solid("SideWest", t, V(-22.4f, 36.6f, 41.6f), V(0.7f, 19.2f, 6.4f)); Solid("Upper", t, V(-13.1f, 38.45f, 41.6f), V(18f, 0.7f, 6.2f));

            Transform jars = Group("Spices", t);
            string[] start = { "green", "white", "yellow", "red" };
            (string id, string label, int part)[] kinds = { ("red", "빨강 고추", 0), ("yellow", "노랑 강황", 1), ("green", "초록 파슬리", 2), ("white", "하양 소금", 3) };
            var row = start.Select((id, i) =>
            {
                (string _, string label, int part) = kinds.First(k => k.id == id);
                Transform b = Group("Jar_" + id, jars);
                b.localPosition = V(-16.6f + i * 2.3f, Deck, 42.4f);
                KitchenArt.Part("Jar" + part, b);
                Solid("Tap", b, V(0f, 1.45f, 0f), V(1.7f, 2.9f, 1.7f));
                return Row(("id", id), ("label", label), ("body", b));
            }).ToArray();
            Set(jars.gameObject.AddComponent<ArrangeStation>(), ("view", LookFrom(jars, V(-13.15f, 33.9f, 35.4f), V(-13.15f, 33.3f, 42.4f))), ("range", 3f), ("puzzleId", KitchenContent.Spices), ("pieces", row), ("answer", KitchenContent.SpiceAnswer),
                ("lift", 0.5f), ("speed", 7f),
                ("introText", "양념통 네 개가 뒤죽박죽이다. 두 개를 차례로 눌러 자리를 바꾸자."), ("pickText", "어느 것과 바꿀까?"), ("swapText", "자리를 바꿨다."),
                ("lockedText", "빨강 고추는 제자리에 꽂혀 있다."), ("solvedText", "양념통이 가지런해졌다! 양철통이 열리고 실타래가 굴러간다."));
            Clue(KitchenContent.SpiceNote, t, V(-13.15f, 36.2f, 44.3f), 0f, 2.3f, 5, "이모가 써 둔 양념통 정리법이다.");

            // 별소금 양철통. 뚜껑은 가장자리를 축으로 젖혀진다.
            Transform tin = Group("SaltTin", t);
            tin.localPosition = V(-6.2f, Deck, 42.9f);
            KitchenArt.Part("SaltTin", tin, Vector3.zero, 0f, 1.2f);
            Solid("Can", tin, V(0f, 0.5f, 0f), V(2.3f, 1f, 2.3f));
            Transform lid = Group("SaltLid", tin);
            lid.localPosition = V(0f, 1.12f, 1.1f);
            KitchenArt.Part("SaltLid", lid, V(0f, 0f, -1.1f), 0f, 1.2f);
            Set(lid.gameObject.AddComponent<FactMover>(), ("fact", Solved(KitchenContent.Spices)), ("openEuler", V(105f, 0f, 0f)), ("duration", 0.9f));
            Set(tin.gameObject.AddComponent<MessageObject>(), ("text", "별 그림이 그려진 양철통이다. 뚜껑이 양념통 받침과 이어져 있다."), ("silentWhenOpen", lid.GetComponent<FactMover>()), ("range", 3f));
            Pickup("StarSalt", t, V(-6.2f, Deck + 1.35f, 42.9f), KitchenContent.StarSalt, Solved(KitchenContent.Spices), "별소금을 얻었다! 별 모양으로 반짝인다.", v => KitchenArt.Part("StarSalt", v, Vector3.zero, 0f, 1.3f), V(1.8f, 1.6f, 1.4f), 3.4f);

            // 실타래: 풀리면 바닥으로 굴러가고 줄이 남는다.
            Transform yarn = Group("Yarn", t);
            GameObject ball = KitchenArt.Part("YarnBall", yarn, V(-20.2f, Deck, 40.2f)), rope = KitchenArt.Part("Rope", yarn);
            Show(Solved(KitchenContent.Spices), ball, true);
            Transform ropeHolder = Group("RopeHolder", yarn);
            rope.transform.SetParent(ropeHolder, false);
            Show(Solved(KitchenContent.Spices), rope);
            GameObject zip = Solid("Zipline", t, V(-20f, Deck + 1.4f, 39.6f), V(3f, 2.8f, 2.6f));
            AddRide(zip, Solved(KitchenContent.Spices), "커다란 실타래다. 양념통 받침에 끼어서 꼼짝하지 않는다.", "줄을 꼭 잡고… 출발!", "ride.slide", 5.5f,
                V(18f, 0f, -12.4f), 100f, null, Vector3.zero,
                (V(-19.6f, 32.7f, 38.8f), V(0f, 16f, 10f)), (V(-10f, 25.6f, 26f), V(14f, 4f, -6f)), (V(2f, 15f, 11f), V(24f, 2f, -12f)), (V(12f, 5.6f, -2.6f), V(36f, 1f, -16f)), (V(18f, 1.5f, -12.4f), V(36f, 1.4f, -15.6f)));

            GameObject bridge = Solid("Bridge", t, V(-4.4f, Deck + 0.55f, 40f), V(1f, 1.1f, 1.6f));
            KitchenArt.Part("Bridge", bridge.transform, V(0.6f, -0.52f, 0f));
            AddRide(bridge, Solved(KitchenContent.Scale), "저울 접시로 이어지는 다리다.", "다시 조리대로 내려가자.", "ride.climb", 3.5f, V(2.6f, Counter, 31.6f), 80f, null, Vector3.zero,
                (V(-4.6f, 32.7f, 40f), V(4f, 30f, 36f)), (V(-1.9f, 33f, 38.4f), V(4f, 28f, 32f)), (V(-1.2f, 30.4f, 33.4f), V(8f, 28f, 32f)), (V(2.6f, 28.5f, 31.6f), V(16f, 28.4f, 33.9f)));
            Note(2, t, V(-21.6f, Deck + 0.75f, 43.2f), V(-10f, -60f, 0f));
            Companion("Shelf", t, V(-9.2f, Deck, 39.8f), 20f, "또또가 벽에 붙은 노란 쪽지를 올려다본다.");
        }

        // ---- 주방 바닥 (P3) ----

        static void BuildFloor(Transform world)
        {
            Transform t = Group("Floor", world);
            Walkway(t, 0f, 8f, 52f, -27f, 8f);
            foreach ((float x, float z) in new[] { (30f, -7f), (42f, -13f), (39f, -4f), (33f, -16f) }) Solid("StoolLeg", t, V(x, 3f, z), V(1.7f, 6f, 1.7f));
            Solid("Pencil", t, V(12.8f, 0.5f, -13f), V(1.4f, 1f, 1.4f));

            const float cell = 6f;
            Transform station = Group("RobotPuzzle", t);
            Transform board = Group("Board", station);
            board.localPosition = V(30f, 0f, -19f);
            robotBody = Group("Robot", board);
            KitchenArt.Part("Robot", robotBody);
            var hull = robotBody.gameObject.AddComponent<BoxCollider>();
            hull.center = V(0f, 1.1f, 0f); hull.size = V(4.6f, 2.2f, 4.6f);
            GameObject[] marks = Enumerable.Range(0, 16).Select(i =>
            {
                GameObject m = KitchenArt.Part("Mark", board, V(i % 4 * cell, 0.03f, i / 4 * cell));
                foreach (Renderer r in m.GetComponentsInChildren<Renderer>()) KitchenArt.Kit.Unlit(r, "mark");
                return m;
            }).ToArray();
            GameObject goal = KitchenArt.Part("Mark", board, V(2 * cell, 0.02f, 2 * cell), 0f, 1.08f);
            goal.name = "Goal";
            foreach (Renderer r in goal.GetComponentsInChildren<Renderer>()) KitchenArt.Kit.Unlit(r, "goal");
            Label("GoalLabel", board, V(2 * cell, 0.05f, 2 * cell), Quaternion.Euler(90f, 0f, 0f), "도착", 1.5f, new Color(0.45f, 0.16f, 0.02f), 5f, 2f);

            Transform tray = Group("CardTray", station);
            Solid("Tray", tray, V(39f, 0.25f, -25.4f), V(23.4f, 0.5f, 3.6f));
            var slots = Enumerable.Range(0, 7).Select(i =>
            {
                Vector3 at = V(30f + i * 3f, 0.40f, -25.4f);
                return Row(("forward", KitchenArt.Part("CardForward", tray, at)), ("left", KitchenArt.Part("CardLeft", tray, at)), ("right", KitchenArt.Part("CardRight", tray, at)));
            }).ToArray();
            Set(station.gameObject.AddComponent<RobotStation>(), ("view", LookFrom(station, V(39f, 21.5f, -37.5f), V(39f, 0f, -14.6f))), ("range", 3.4f), ("puzzleId", KitchenContent.Robot),
                ("blocked", new[] { 0, 2, 2, 1 }), ("easyCards", "FRFL"), ("board", board), ("robot", robotBody), ("cell", cell), ("slots", slots), ("marks", marks),
                ("introText", "먼지대장이 의자 다리 사이에서 길을 잃었다. 명령 카드를 놓아 도착 칸까지 데려다주자."), ("fullText", "카드는 일곱 장까지만 놓을 수 있다."), ("emptyText", "먼저 카드를 놓아 보자."),
                ("bumpText", "콩! 먼지대장이 부딪혀서 머쓱해한다. 다시 해 보자."), ("lostText", "먼지대장이 두리번거린다. 도착 칸까지 조금 더 가야 한다."), ("solvedText", "도착! 먼지대장이 신나서 붕붕거린다."));

            AddRide(robotBody.gameObject, Solved(KitchenContent.Robot), "부르릉… 콧수염을 단 로봇청소기다. 바닥에 놓인 명령 카드로 움직일 수 있을 것 같다.", "먼지대장, 베란다로 출발!", "ride.robot", 5.5f, V(61.4f, 0f, -5.4f), 100f, robotBody, V(0f, -3.6f, 0f),
                (V(42f, 3.6f, -7f), V(56f, 3f, -5f)), (V(48f, 3.6f, -6f), V(62f, 3f, -5f)), (V(54f, 3.6f, -5f), V(70f, 2.6f, -6f)), (V(60.5f, 3.6f, -5f), V(76f, 2f, -8f)));

            Transform yarn = Group("YarnEnd", t);
            GameObject landed = KitchenArt.Part("YarnBall", yarn, V(19.4f, 0f, -9.4f));
            Show(Solved(KitchenContent.Spices), landed);
            GameObject climb = Solid("YarnClimb", landed.transform.parent, V(19.4f, 1.5f, -9.4f), V(2.9f, 3f, 2.9f));
            AddRide(climb, Solved(KitchenContent.Spices), "실타래다.", "줄을 타고 선반으로 올라가자.", "ride.climb", 5f, V(-17.6f, Deck, 40f), 60f, null, Vector3.zero,
                (V(18f, 1.6f, -12f), V(4f, 14f, 8f)), (V(6f, 9.6f, 4f), V(-10f, 26f, 28f)), (V(-10f, 24f, 24f), V(-20f, 33f, 42f)), (V(-17.6f, 32.7f, 40f), V(-10f, 32.6f, 43f)));
            Note(3, t, V(48.4f, 0.16f, 2.4f), V(90f, 20f, 0f), 1.5f);
            Companion("Floor", t, V(24.6f, 0f, -21f), 60f, "또또가 바닥의 명령 카드 위를 빙글빙글 돈다.");
            Tell(t, "Button", V(13f, 0.2f, -3f), V(3f, 0.4f, 3f), "단추다. 접시로 써도 되겠다.");
            Tell(t, "Cap", V(20f, 0.45f, 4f), V(3.4f, 0.9f, 3.4f), "병뚜껑이다. 물놀이장만 하다.");
            Tell(t, "FallenApple", V(11f, 1.4f, 6f), V(2.7f, 2.8f, 2.7f), "사과가 집채만 하다. 평생 먹을 수 있겠다.");
        }

        // ---- 베란다 텃밭 (P4) ----

        static void BuildVeranda(Transform world)
        {
            Transform t = Group("Garden", world);
            Walkway(t, 0f, 58f, 89.5f, -32f, 18f);
            foreach ((float x, float z, float r, float h) in new[] { (65.6f, -12f, 1.5f, 5f), (86f, 8f, 5f, 12f), (86.5f, -24f, 4.5f, 12f), (73f, 12f, 3.4f, 8f), (80f, 14.5f, 2.6f, 4f), (62.5f, 14f, 3f, 8f), (76f, -28f, 3.6f, 8f), (63f, -29f, 3f, 4.6f), (80f, 3f, 3.6f, 1.2f), (71.5f, -18.4f, 2.6f, 8f) })
                Solid("Pot", t, V(x, h / 2f, z), V(r * 1.8f, h, r * 1.8f));

            const float cell = 3f, height = 2.55f;
            Transform station = Group("Mirrors", t);
            station.localPosition = V(64f, 0f, -12f);
            var mirrors = new[] { ("첫째 숟가락", 2, 0, 4), ("둘째 숟가락", 2, 3, 2), ("셋째 숟가락", -1, 3, 7) }.Select(((string label, int x, int y, int start) m, int i) =>
            {
                Transform holder = Group("SpoonPot" + i, station);
                holder.localPosition = V(m.x * cell, 0f, m.y * cell);
                Solid("Tap", holder, V(0f, 0.5f, 0f), V(1.9f, 1f, 1.9f));
                Transform body = Group("Spoon" + i, holder);
                body.localPosition = V(0f, 0.85f, 0f);
                KitchenArt.Part("Spoon", body);
                Solid("Bowl", body, V(0f, 1.4f, 0f), V(1.5f, 2.6f, 0.9f));
                return Row(("label", m.label), ("x", m.x), ("y", m.y), ("start", m.start), ("body", body));
            }).ToArray();
            Transform[] beams = Enumerable.Range(0, 4).Select(i =>
            {
                Transform b = Group("Beam" + i, station);
                KitchenArt.Kit.Beam("SunBeam", b, Vector3.zero, Vector3.forward, 0.17f, 0.17f, 0.55f, "sun_beam");
                return b;
            }).ToArray();
            // 햇빛을 처음 튕겨 주는 은박 뚜껑
            Transform foil = Group("Foil", station);
            foil.localPosition = V(5 * cell, 1.05f, 0f);
            KitchenArt.Part("Foil", foil, V(0f, 0f, 0f));
            Solid("Lid", foil, V(0f, 1.4f, 0f), V(0.8f, 3f, 2.8f));
            Transform sunlight = Group("Sunlight", station);
            KitchenArt.Kit.Beam("SunIncoming", sunlight, V(5 * cell, height, 0f) - KitchenArt.SunDirection * 26f, V(5 * cell, height, 0f), 0.9f, 0.45f, 0.5f, "sun_beam");
            Set(station.gameObject.AddComponent<MirrorStation>(), ("view", LookFrom(station, V(62.4f, 14.5f, -25.5f), V(68.2f, 0f, -6.2f))), ("range", 3.4f), ("puzzleId", KitchenContent.Mirrors), ("mirrors", mirrors),
                ("sourceX", 5), ("sourceY", 0), ("heading", 6), ("goalX", -1), ("goalY", 0), ("easyTurn", 1), ("answer", new[] { 1, 5, 3 }), ("cell", cell), ("beamHeight", height), ("beams", beams),
                ("introText", "꽃봉오리가 화분 그늘에 있다. 숟가락을 돌려 햇빛을 꽃까지 보내자."), ("turnText", ""), ("solvedText", "햇빛이 닿자 꽃봉오리가 활짝 피었다!"));

            Transform flower = Group("Flower", t);
            flower.localPosition = V(61f, -0.33f, -12f);
            Transform bud = Group("BudHolder", flower), open = Group("OpenHolder", flower);
            Show(Solved(KitchenContent.Mirrors), KitchenArt.Part("Bud", bud, Vector3.zero, 0f, 1.4f), true);
            Show(Solved(KitchenContent.Mirrors), KitchenArt.Part("Flower", open, Vector3.zero, 0f, 1.4f));
            Set(Solid("FlowerPot", t, V(61f, 1f, -12f), V(2.2f, 2f, 2.2f)).AddComponent<MessageObject>(), ("text", "그늘에 있어서 꽃봉오리가 꼭 닫혀 있다. 햇빛이 닿으면 필 텐데."), ("range", 3f));
            Pickup("Dew", t, V(61f, 2.95f, -12.5f), KitchenContent.Dew, Solved(KitchenContent.Mirrors), "꽃잎에 맺힌 아침 이슬을 담았다!", v => KitchenArt.Part("Dew", v, V(0f, 0.02f, 0f), 0f, 0.95f), V(1.9f, 1.4f, 1.9f), 3.6f);

            // 또또를 타고 이모의 실험대로
            Transform bug = Group("LadybugRide", t);
            bug.localPosition = V(66.4f, 0f, -20.6f); bug.localRotation = Quaternion.Euler(0f, -60f, 0f);
            Ladybug(bug, 1.7f);
            var box = bug.gameObject.AddComponent<BoxCollider>();
            box.center = V(0f, 0.7f, 0f); box.size = V(2.4f, 1.6f, 2.6f);
            AddRide(bug.gameObject, Solved(KitchenContent.Mirrors), "또또가 꽃봉오리를 걱정스럽게 바라본다. 꽃이 피면 태워 줄 것 같다.", "또또, 이모의 실험대로 날아가자!", "ride.fly", 7.5f, V(-24f, Desk, -5f), -75f, bug, V(0f, -2.3f, 0f),
                (V(66f, 3f, -20f), V(60f, 5f, -8f)), (V(60f, 9f, -7f), V(40f, 12f, -4f)), (V(44f, 21f, -2f), V(10f, 24f, 0f)), (V(14f, 31f, 8f), V(-20f, 24f, -2f)), (V(-12f, 29f, 4f), V(-34f, 22f, -4f)), (V(-24f, 23.6f, -5f), V(-38f, 23.2f, -1.2f)));

            GameObject sill = Solid("DoorSill", t, V(57.4f, 0.4f, 2f), V(1.6f, 0.8f, 6f));
            Label("SillLabel", t, V(59.2f, 0.06f, 2f), Quaternion.Euler(90f, 90f, 0f), "← 주방", 0.9f, new Color(0.98f, 0.95f, 0.88f), 5f, 1.4f);
            AddRide(sill, "", "", "문턱을 넘어 주방으로 돌아가자.", "ride.climb", 3.5f, V(49f, 0f, 0f), -90f, null, Vector3.zero, (V(58.4f, 1.6f, 1.6f), V(44f, 1.5f, 0f)), (V(54f, 2.2f, 1f), V(36f, 1.5f, -2f)), (V(49f, 1.5f, 0f), V(30f, 1.5f, -2f)));
            Note(4, t, V(79.2f, 0.75f, -0.7f), V(-12f, 8f, 0f));
            Tell(t, "Hose", V(80f, 0.7f, 3f), V(6f, 1.4f, 6f), "물뿌리개 호스다. 초록 용이 똬리를 튼 것 같다.");
        }

        // ---- 이모의 실험대 (P5) ----

        static void BuildBench(Transform world)
        {
            Transform t = Group("Bench", world);
            Walkway(t, Desk, -46f, -20f, -14f, 8f);
            Solid("Books", t, V(-41f, 24f, 5f), V(9f, 4f, 6.4f)); Solid("Stool", t, V(-25f, 23f, 6f), V(2.2f, 1.9f, 2.2f));
            Set(Solid("Thimble", t, V(-27.4f, 23.3f, 3.6f), V(2.5f, 2.6f, 2.5f)).AddComponent<MessageObject>(), ("text", "골무 뒤에서 부스럭거리는 소리가 난다. 누가 있나?"), ("range", 3f));

            Transform mix = Group("Mixing", t);
            Solid("Stand", mix, V(-34f, 22.25f, -4.2f), V(9.4f, 0.5f, 2.4f)); Solid("Burner", mix, V(-34f, 24.6f, -1f), V(3.4f, 5.2f, 3.4f));
            Transform beaker = Group("Beaker", mix);
            beaker.localPosition = V(-34f, 24.4f, -1f);
            KitchenArt.Part("Beaker", beaker);
            Transform liquid = Group("Liquid", beaker);
            liquid.localPosition = V(0f, 0.1f, 0f);
            KitchenArt.Part("Liquid", liquid, Vector3.zero, 0f, 0.98f);
            (string label, string item)[] kinds = { ("별소금", KitchenContent.StarSalt), ("이슬", KitchenContent.Dew), ("꿀", "") };
            var ingredients = kinds.Select((k, i) =>
            {
                Transform b = Group("Bottle" + i, mix);
                b.localPosition = V(-37f + i * 3f, 22.5f, -4.2f);
                KitchenArt.Part("Bottle", b);
                GameObject filled = KitchenArt.Part("Fill" + i, b);
                Solid("Tap", b, V(0f, 1.3f, 0f), V(1.8f, 2.6f, 1.8f));
                Label("Name" + i, b, V(0f, -0.28f, -1.23f), Quaternion.identity, k.label, 0.34f, new Color(0.22f, 0.12f, 0.05f), 2.4f, 0.5f);
                GameObject[] drops = Enumerable.Range(0, 12).Select(d => KitchenArt.Part("Drop", b, V(-0.95f + d % 6 * 0.38f, -0.46f, -2.0f - d / 6 * 0.55f), 0f, 1.15f)).ToArray();
                foreach (Renderer r in drops.SelectMany(d => d.GetComponentsInChildren<Renderer>())) r.sharedMaterial = KitchenArt.Kit.Mat(new[] { "potion_salt", "potion_dew", "potion_honey" }[i]);
                return Row(("label", k.label), ("itemId", k.item), ("body", b), ("filled", filled), ("drops", drops));
            }).ToArray();
            GameObject picture = Group("EasyPicture", mix).gameObject;
            picture.transform.localPosition = V(-30.6f, 23.3f, -0.4f);
            KitchenArt.Part("Ratio", picture.transform, Vector3.zero, 0f, 0.8f);
            Set(mix.gameObject.AddComponent<MixStation>(), ("view", LookFrom(mix, V(-34f, 28.1f, -12.4f), V(-34f, 24.1f, -2.4f))), ("range", 3.4f), ("puzzleId", KitchenContent.Candy), ("ingredients", ingredients), ("answer", KitchenContent.CandyAnswer),
                ("liquid", liquid), ("fullHeight", 2.3f), ("fizz", KitchenArt.Fizz(beaker, V(0f, 1.2f, 0f))), ("easyPicture", picture),
                ("missingText", "꿀은 이미 담겨 있다. 가방에서 별소금과 이슬을 골라 병에 담자."), ("introText", "재료가 모두 모였다. 조리법대로 방울을 떨어뜨리고 섞자."), ("fullText", "열두 방울이 다 찼다. 섞거나 비우자."),
                ("fewText", "아직 열두 방울이 안 된다."), ("solvedText", "분홍빛 물약이 동그란 사탕으로 굳었다!"),
                ("wrongTexts", new[] { "펑! 거품에서 딸꾹질 소리가 난다. 비율이 틀렸나 보다.", "앗, 머리카락이 잠깐 초록색이 됐다! 다시 해 보자.", "비커가 트림을 했다. 이모의 조리법을 다시 읽어 보자." }));
            Clue(KitchenContent.Recipe, t, V(-40.4f, 24f, 1.5f), 0f, 2.6f, 6, "이모의 '되돌림 사탕' 조리법이다.");

            Transform dish = Group("CandyDish", t);
            dish.localPosition = V(-28f, Desk, -5.4f);
            KitchenArt.Part("Dish", dish);
            Transform candy = Group("CandyHolder", dish);
            Show(Solved(KitchenContent.Candy), KitchenArt.Part("Candy", candy, V(0f, 0.12f, 0f), 0f, 1.3f));
            Solid("Tap", dish, V(0f, 0.6f, 0f), V(2.4f, 1.3f, 2.4f));
            Set(dish.gameObject.AddComponent<ExitDoor>(), ("requiredFact", Solved(KitchenContent.Candy)), ("exitFact", Solved(KitchenContent.Exit)), ("lockedText", "빈 접시다. 여기에 되돌림 사탕이 담길 모양이다."), ("range", 3f));

            Transform aunt = Group("AuntHolder", t);
            GameObject body = KitchenArt.Part("Aunt", aunt, V(-27.2f, Desk, 0.8f), Quaternion.Euler(0f, 20f, 0f), 0.95f);
            Show(Solved(KitchenContent.Candy), body);

            GameObject perch = Solid("BenchLadybug", t, V(-22.4f, Desk + 0.7f, -9.4f), V(2.2f, 1.4f, 2.4f));
            Transform bug = Group("Bug", perch.transform);
            bug.localPosition = V(0f, -0.7f, 0f); bug.localRotation = Quaternion.Euler(0f, 70f, 0f);
            Ladybug(bug, 1.4f);
            AddRide(perch, "", "", "또또, 베란다로 데려다줘!", "ride.fly", 6.5f, V(63.6f, 0f, -17f), 40f, bug, V(0f, -2.1f, 0f),
                (V(-22.4f, 24.2f, -9.4f), V(0f, 30f, -4f)), (V(-8f, 31f, -2f), V(30f, 20f, 0f)), (V(24f, 24f, 0f), V(56f, 8f, -6f)), (V(52f, 10f, -5f), V(66f, 1f, -16f)), (V(63.6f, 1.6f, -17f), V(68f, 1.5f, -11f)));
            Note(5, t, V(-23f, 22.9f, 5.2f), V(-12f, 150f, 0f));

            // 벽시계. 구역을 넘을 때마다 여섯 시에 가까워진다.
            Transform clock = Group("WallClock", world);
            clock.localPosition = V(0f, 60f, 44.3f);
            KitchenArt.Part("ClockFace", clock);
            Transform hour = Group("Hour", clock), minute = Group("Minute", clock);
            hour.localPosition = V(0f, 0f, -0.12f); minute.localPosition = V(0f, 0f, -0.22f);
            KitchenArt.Part("ClockHour", hour); KitchenArt.Part("ClockMinute", minute);
            Set(clock.gameObject.AddComponent<StoryClock>(), ("startMinutes", 16 * 60), ("hourHand", hour), ("minuteHand", minute),
                ("steps", new[] { (KitchenContent.Scale, 16 * 60 + 25), (KitchenContent.Spices, 16 * 60 + 50), (KitchenContent.Robot, 17 * 60 + 10), (KitchenContent.Mirrors, 17 * 60 + 35), (KitchenContent.Candy, 17 * 60 + 55) }
                    .Select(s => Row(("fact", Solved(s.Item1)), ("minutes", s.Item2)))));
        }

        // ---- 연출과 최적화 ----

        static void BuildMood(Transform world)
        {
            var (gentle, wake) = KitchenArt.Moods();
            Set(new GameObject("MoodDirector").AddComponent<MoodDirector>(), ("gentle", gentle), ("wake", wake), ("wakeFact", Solved(KitchenContent.Candy)), ("lamps", new object[0]));
        }

        static void BuildCulling(Transform world, Camera view)
        {
            Transform art = world.Find("Art");
            Set(new GameObject("ZoneCulling").AddComponent<ZoneCulling>(), ("view", view),
                ("zones", new[] { ("Interior", KitchenArt.Box(-54f, 55f, -1f, 73f, -46f, 46f)), ("Veranda", KitchenArt.Box(55f, 110f, -1f, 80f, -50f, 50f)) }
                    .Select(z => Row(("id", z.Item1), ("bounds", z.Item2), ("roots", new[] { world.Find(z.Item1), art.Find(z.Item1) })))),
                ("portals", new[] { KitchenArt.Box(54f, 57f, 0f, 60f, -20f, 10f), KitchenArt.Box(54f, 57f, 38f, 66f, 14f, 38f) }.Select(b => Row(("a", 0), ("b", 1), ("opening", b), ("door", null)))));
        }
    }
}
