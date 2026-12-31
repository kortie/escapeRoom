using System.Linq;
using EscapeRoom.Content;
using EscapeRoom.Core;
using EscapeRoom.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using static EscapeRoom.Editor.SceneKit;

namespace EscapeRoom.Editor
{
    /// <summary>맵 3의 씬을 만든다. 안방, 부엌, 마당, 언덕이 한 평면에 이어져 있다. 다시 실행하면 덮어쓴다.</summary>
    public static class NewYearScene
    {
        public const string Folder = "Assets/_Project/Maps/NewYear";
        public const string ScenePath = Folder + "/NewYear.unity";
        public const string MapPath = Folder + "/NewYear_Map.asset";

        static FactMover kitchenDoor, yardDoor;

        [MenuItem("Escape Room/맵 3 다시 만들기 (조명 굽기 포함)")]
        public static void Build()
        {
            MapDefinition map = Map(MapPath);
            NewYearContent.Fill(map);
            EditorUtility.SetDirty(map);

            NewYearArt.Begin();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Transform world = new GameObject("World").transform;
            NewYearArt.Dress(world);
            Camera view = Systems(world, map, V(1.6f, 0f, 1f), -40f, NewYearArt.Box(-8.6f, 12.4f, -1f, 4f, -0.2f, 34.2f));
            view.farClipPlane = 130f;

            BuildShell(Group("Shell", world));
            BuildRoom(Group("Room", world));
            BuildKitchen(Group("Kitchen", world));
            BuildYard(Group("Yard", world));
            BuildHill(Group("Hill", world));
            BuildMood();
            BuildCulling(world, view);

            map.voices = VoiceTools.Bind(map, Folder, "NewYear");
            EditorUtility.SetDirty(map);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            NewYearArt.Bake(scene);
            Debug.Log("맵 3을 만들었습니다: " + ScenePath);
        }

        // ---- 도우미 ----

        static string Solved(string puzzle) => NewYearContent.Solved(puzzle);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static void Show(string fact, GameObject target, bool hide = false) =>
            Set(target.transform.parent.gameObject.AddComponent<FactShow>(), ("fact", fact), ("hide", hide), ("target", target));

        static Transform LookFrom(Transform parent, Vector3 at, Vector3 target)
        {
            Transform t = Group("View", parent);
            t.SetPositionAndRotation(at, Quaternion.LookRotation(target - at));
            return t;
        }

        static void Tell(Transform parent, string name, Vector3 at, Vector3 size, string text, float range = 2.6f) =>
            Set(Solid(name, parent, at, size).AddComponent<MessageObject>(), ("text", text), ("range", range));

        /// <summary>벽에 걸린 안내문. part가 비면 이미 벽에 그려진 그림을 쓴다.</summary>
        static Transform Clue(string id, Transform parent, Vector3 at, float yaw, string part, Vector2 size, float away, string text)
        {
            Transform t = Group("Clue_" + id.Substring(id.IndexOf('.') + 1), parent);
            t.localPosition = at; t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (part != null) NewYearArt.Part(part, t);
            Solid("Sheet", t, V(0f, 0f, 0.02f), V(size.x, size.y, 0.05f));
            Set(t.gameObject.AddComponent<ClueStation>(), ("view", View(t, V(0f, 0f, -away), Vector3.zero)), ("clueId", id), ("text", text), ("range", 2.8f));
            return t;
        }

        static void Pouch(int number, Transform parent, Vector3 at, float yaw) =>
            Pickup("LuckyPouch" + number, parent, at, NewYearContent.Pouches[number - 1], "", NewYearContent.PouchTexts[number - 1], v => NewYearArt.Part("Pouch" + (number - 1), v, V(0f, -0.09f, 0f), yaw, 1.15f), V(0.30f, 0.30f, 0.30f), 2.6f);

        /// <summary>벽 속으로 미끄러져 들어가는 띠살문 두 짝.</summary>
        static FactMover Sliding(string name, Transform parent, Vector3 center, float yaw, float width, string fact, string text)
        {
            FactMover first = null;
            foreach (int side in new[] { -1, 1 })
            {
                Transform leaf = Group(name + (side < 0 ? "L" : "R"), parent);
                leaf.localPosition = center + Quaternion.Euler(0f, yaw, 0f) * V(side * width / 4f, 0f, side * 0.022f); leaf.localRotation = Quaternion.Euler(0f, yaw, 0f);
                GameObject art = NewYearArt.Part("SlideDoor", leaf);
                art.transform.localScale = Vector3.Scale(art.transform.localScale, V((width / 2f + 0.03f) / 0.92f, 1f, 1f));
                Solid("Leaf", leaf, V(0f, 1.1f, 0f), V(width / 2f, 2.2f, 0.06f));
                var blocker = leaf.gameObject.AddComponent<NavMeshObstacle>();
                blocker.shape = NavMeshObstacleShape.Box; blocker.center = V(0f, 1.1f, 0f); blocker.size = V(width / 2f, 2.2f, 0.3f); blocker.carving = true; blocker.carveOnlyStationary = false;
                var mover = leaf.gameObject.AddComponent<FactMover>();
                Set(mover, ("fact", fact), ("openOffset", Quaternion.Euler(0f, yaw, 0f) * V(side * (width / 2f - 0.04f), 0f, 0f)), ("duration", 1.1f), ("blocker", blocker));
                Set(leaf.gameObject.AddComponent<MessageObject>(), ("text", text), ("silentWhenOpen", mover), ("range", 2.6f));
                first ??= mover;
            }
            return first;
        }

        // ---- 바닥과 벽 ----

        static void BuildShell(Transform t)
        {
            Solid("Walkway", t, V(2f, -0.25f, 17.1f), V(21.4f, 0.5f, 34.6f));
            WallSolid("WallSouth", t, true, -0.1f, -4.2f, 10f, 2.9f);
            WallSolid("WallWest", t, false, -4.1f, 0f, 7f, 2.9f);
            WallSolid("WallEast", t, false, 9.9f, 0f, 7f, 2.9f);
            WallSolid("WallMiddle", t, false, 4.1f, 0f, 7f, 2.9f, (3.2f, 4.6f, 2.15f));
            WallSolid("WallNorth", t, true, 7.1f, -8.6f, 11.6f, 2.9f, (0.2f, 2f, 2.15f));
            WallSolid("YardWest", t, false, -8.6f, 7f, 20f, 2.4f); WallSolid("YardEast", t, false, 11.6f, 7f, 20f, 2.4f);
            WallSolid("YardNorth", t, true, 20f, -8.6f, 11.6f, 2.4f, (1.2f, 3.2f, 2.3f));
            WallSolid("RailWest", t, false, -8.2f, 20f, 34f, 1.4f); WallSolid("RailEast", t, false, 12.2f, 20f, 34f, 1.4f); WallSolid("RailNorth", t, true, 34f, -8.2f, 12.2f, 1.4f);
        }

        // ---- 안방 (P1) ----

        static void BuildRoom(Transform t)
        {
            // 몽실이. 떡국 냄새를 맡으면 이불만 남기고 마당으로 나간다.
            Transform bed = Group("Bed", t);
            bed.localPosition = V(-2.55f, 0.17f, 3.5f); bed.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Show(Solved(NewYearContent.Soup), NewYearArt.Part("SheepSleep", bed, Vector3.zero, 0f, 1.35f), true);
            Solid("Mat", t, V(-2.55f, 0.12f, 3.4f), V(1.4f, 0.24f, 2.1f));
            Transform sleeper = Group("Sleeper", t);
            GameObject tap = Solid("SleepingSheep", sleeper, V(-2.55f, 0.48f, 3.45f), V(0.95f, 0.56f, 1.3f));
            Set(tap.AddComponent<MessageObject>(), ("text", "'음냐… 오 분만 더…' 아무리 흔들어도 안 일어난다. 맛있는 냄새라도 나면 모를까."), ("range", 2.6f));
            Show(Solved(NewYearContent.Soup), tap, true);

            Tell(t, "FoldingScreen", V(-3.63f, 0.85f, 3.4f), V(0.24f, 1.6f, 3.76f), "해와 달과 소나무가 그려진 병풍이다. 몽실이가 여기 숨어서 자고 있었구나.");
            Solid("LampWest", t, V(-3.45f, 0.42f, 0.75f), V(0.34f, 0.84f, 0.34f)); Solid("LampEast", t, V(3.45f, 0.42f, 6.35f), V(0.34f, 0.84f, 0.34f));
            Tell(t, "NewClothes", V(3.66f, 1.3f, 5.75f), V(0.20f, 1.2f, 1.0f), "색동 소매가 달린 설빔이다. 새해 아침에 입어야지!");
            Tell(t, "Wardrobe", V(3.34f, 1f, 1.7f), V(0.06f, 1.9f, 0.9f), "할머니의 옷장이다. 이불 냄새가 솔솔 난다.");
            Tell(t, "Fruit", V(0f, 0.48f, 3.4f), V(0.5f, 0.24f, 0.5f), "사과와 배다. 차례상에 올릴 거니까 지금은 참자.");

            // 낮은 장 위의 띠 인형
            Solid("Chest", t, V(-2.4f, 0.31f, 6.64f), V(2.36f, 0.62f, 0.46f));
            Transform dolls = Group("Dolls", t);
            string[] start = { "monkey", "rooster", "horse", "sheep" };
            (string id, string label)[] kinds = { ("horse", "말"), ("sheep", "양"), ("monkey", "원숭이"), ("rooster", "닭") };
            var row = start.Select((id, i) =>
            {
                int k = System.Array.FindIndex(kinds, x => x.id == id);
                Transform b = Group("Doll_" + id, dolls);
                b.localPosition = V(-3.20f + i * 0.533f, 0.62f, 6.66f);
                NewYearArt.Part("Doll" + k, b, Vector3.zero, 0f, 1.12f);
                Solid("Tap", b, V(0f, 0.2f, -0.06f), V(0.36f, 0.42f, 0.40f));
                return Row(("id", id), ("label", kinds[k].label), ("body", b));
            }).ToArray();
            Set(dolls.gameObject.AddComponent<ArrangeStation>(), ("view", LookFrom(dolls, V(-2.4f, 1.62f, 4.1f), V(-2.4f, 1.02f, 6.7f))), ("range", 2.8f), ("puzzleId", NewYearContent.Dolls), ("pieces", row), ("answer", NewYearContent.DollAnswer),
                ("lift", 0.10f), ("speed", 1.6f),
                ("introText", "띠 인형 네 개가 뒤죽박죽이다. '해가 돌아오는 순서대로 세워 주세요'라고 적혀 있다."), ("pickText", "누구와 자리를 바꿀까?"), ("swapText", "자리를 바꿨다."),
                ("lockedText", "말은 제자리에 서 있다. 올해가 말의 해니까!"), ("solvedText", "말, 양, 원숭이, 닭! 순서가 딱 맞았다. 부엌문이 스르륵 열린다."));
            Clue(NewYearContent.ZodiacClue, t, V(-2.4f, 1.72f, 6.92f), 0f, null, new Vector2(1.14f, 1.14f), 1.25f, "열두 띠 그림이다. 해마다 한 동물씩, 화살표를 따라 돌아간다.");

            // 멈춘 벽시계. 퍼즐을 풀 때마다 자정에 가까워진다.
            Transform clock = Group("WallClock", t);
            clock.localPosition = V(1.1f, 2.48f, 6.90f);
            NewYearArt.Part("ClockFace", clock);
            Transform hour = Group("Hour", clock), minute = Group("Minute", clock);
            hour.localPosition = V(0f, 0f, -0.012f); minute.localPosition = V(0f, 0f, -0.020f);
            NewYearArt.Part("ClockHour", hour); NewYearArt.Part("ClockMinute", minute);
            Set(clock.gameObject.AddComponent<StoryClock>(), ("startMinutes", 23 * 60), ("hourHand", hour), ("minuteHand", minute),
                ("steps", new[] { (NewYearContent.Dolls, 15), (NewYearContent.Soup, 30), (NewYearContent.Bells, 40), (NewYearContent.Gate, 50), (NewYearContent.Fireworks, 59) }
                    .Select(s => Row(("fact", Solved(s.Item1)), ("minutes", 23 * 60 + s.Item2)))));
            Tell(t, "ClockTap", V(1.1f, 2.48f, 6.86f), V(0.5f, 0.5f, 0.06f), "자정이 지나야 새해가 온다. 몽실이가 일을 시작해야 시곗바늘도 움직인다.", 3.4f);

            kitchenDoor = Sliding("KitchenDoor", t, V(4.1f, 0f, 3.9f), 90f, 1.4f, Solved(NewYearContent.Dolls), "부엌으로 가는 문이다. 문 위에 띠 인형 네 개가 나란히 새겨져 있다.");
            yardDoor = Sliding("YardDoor", t, V(1.1f, 0f, 7.1f), 0f, 1.8f, Solved(NewYearContent.Soup), "마당으로 나가는 문이다. 밖에 눈이 쌓여서 혼자서는 열 수 없다.");
            Pouch(1, t, V(-2.75f, 0.10f, 0.55f), 20f);
        }

        // ---- 부엌 (P2) ----

        static void BuildKitchen(Transform t)
        {
            Solid("Stove", t, V(9.05f, 0.375f, 3.4f), V(1.5f, 0.75f, 3.6f));
            Solid("TableNorth", t, V(6f, 0.365f, 6.55f), V(2f, 0.73f, 0.66f)); Solid("ShelfSouth", t, V(6.1f, 0.30f, 0.52f), V(1.7f, 0.605f, 0.6f));
            Tell(t, "KitchenJars", V(8.7f, 0.38f, 0.48f), V(1.8f, 0.8f, 0.6f), "간장과 된장이 담긴 항아리다. 마당에도 장독이 많던데.");
            Tell(t, "Firewood", V(4.54f, 0.35f, 5.78f), V(0.62f, 0.7f, 1.1f), "겨울을 날 장작이 차곡차곡 쌓여 있다.");
            Tell(t, "Persimmons", V(8.55f, 2.0f, 6.80f), V(1.5f, 1.2f, 0.16f), "처마에서 말린 곶감이다. 하얀 가루가 단맛 덩어리라고 할머니가 그랬다.");
            Tell(t, "OtherPot", V(9.18f, 1f, 2.2f), V(0.9f, 0.5f, 0.9f), "밥이 폭폭 익어 가는 가마솥이다. 뚜껑이 뜨거우니까 만지지 말자.");

            Pickup("RiceCake", t, V(6.35f, 0.82f, 6.42f), NewYearContent.RiceCake, "", "떡을 얻었다! 말랑말랑하고 하얗다.", v => { NewYearArt.Part("Bowl", v, V(0f, -0.09f, 0f)); NewYearArt.Part("Fill2", v, V(0f, -0.09f, 0f)); }, V(0.40f, 0.30f, 0.40f), 2.6f);
            Pickup("Dumpling", t, V(6.2f, 0.695f, 0.55f), NewYearContent.Dumpling, "", "만두를 얻었다! 통통하고 귀엽다.", v => { NewYearArt.Part("Bowl", v, V(0f, -0.09f, 0f)); NewYearArt.Part("Fill1", v, V(0f, -0.09f, 0f)); }, V(0.40f, 0.30f, 0.40f), 2.6f);

            Transform mix = Group("Cooking", t);
            Solid("Pot", mix, V(9.18f, 0.84f, 4.1f), V(0.84f, 0.2f, 0.84f));
            Transform pot = Group("Broth", mix);
            pot.localPosition = V(9.18f, 0.765f, 4.1f);
            NewYearArt.Part("Broth", pot);
            (string label, string item, string token)[] kinds = { ("달걀", "", "Egg"), ("만두", NewYearContent.Dumpling, "Dumpling"), ("떡", NewYearContent.RiceCake, "Tteok") };
            var ingredients = kinds.Select((k, i) =>
            {
                Transform b = Group("Bowl" + i, mix);
                b.localPosition = V(8.47f, 0.755f, 4.78f - i * 0.70f); // 솥을 볼 때 왼쪽이 달걀이다.
                NewYearArt.Part("Bowl", b);
                GameObject filled = NewYearArt.Part("Fill" + i, b);
                Solid("Tap", b, V(0f, 0.10f, 0f), V(0.32f, 0.24f, 0.34f));
                Label("Name" + i, b, V(-0.192f, -0.10f, 0f), Quaternion.Euler(0f, 90f, 0f), k.label, 0.085f, new Color(1f, 0.93f, 0.78f), 0.4f, 0.12f);
                GameObject[] drops = Enumerable.Range(0, 11).Select(d => NewYearArt.Part(k.token, b, V(0.10f - d % 6 * 0.05f, 0.004f, -0.19f - d / 6 * 0.052f), 90f, 0.72f)).ToArray();
                return Row(("label", k.label), ("itemId", k.item), ("body", b), ("filled", filled), ("drops", drops));
            }).ToArray();
            GameObject picture = Group("EasyPicture", mix).gameObject;
            picture.transform.localPosition = V(9.72f, 1.55f, 4.86f); picture.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            NewYearArt.Part("Ratio", picture.transform, Vector3.zero, 0f, 1.1f);
            Set(mix.gameObject.AddComponent<MixStation>(), ("view", LookFrom(mix, V(6.98f, 1.95f, 4.1f), V(8.95f, 0.84f, 4.1f))), ("range", 2.8f), ("puzzleId", NewYearContent.Soup), ("ingredients", ingredients), ("answer", NewYearContent.SoupAnswer),
                ("liquid", pot), ("fullHeight", 0.15f), ("fizz", NewYearArt.Fizz(mix, V(9.18f, 0.95f, 4.1f))), ("easyPicture", picture),
                ("missingText", "국물이 끓고 있다. 달걀은 준비돼 있으니, 떡과 만두를 찾아 가방에서 골라 담자."), ("introText", "재료가 모두 모였다! 할머니의 조리법대로 넣어 보자."), ("fullText", "열한 개가 다 들어갔다. 섞거나 비우자."),
                ("fewText", "아직 열한 개가 안 된다."), ("solvedText", "보글보글! 할머니 떡국이 완성됐다. 냄새가 온 집 안에 퍼진다."),
                ("wrongTexts", new[] { "꺼억! 솥이 트림을 했다. 재료 수가 다른가 보다.", "어라, 떡국이 아니라 이상한 수프가 됐다. 다시 해 보자.", "음, 할머니 맛이 아니다. 조리법을 다시 읽어 보자." }));
            Clue(NewYearContent.SoupClue, t, V(9.72f, 1.58f, 4.1f), 90f, "Clue0", new Vector2(0.86f, 0.66f), 0.95f, "할머니가 벽에 붙여 둔 떡국 조리법이다.");

            // 완성된 떡국 두 그릇
            Transform served = Group("Served", t);
            Transform bowls = Group("SoupBowls", served);
            foreach (float x in new[] { 5.75f, 6.75f }) { NewYearArt.Part("SoupBowl", bowls, V(x, 0.73f, 6.38f)); NewYearArt.Steam("SoupSteam", bowls, V(x, 0.86f, 6.38f), 0.09f, 5f); }
            Show(Solved(NewYearContent.Soup), bowls.gameObject);
            Pouch(2, t, V(7.45f, 0.10f, 0.45f), -15f);
        }

        // ---- 마당 (P3, P4) ----

        static void BuildYard(Transform t)
        {
            Solid("JarStand", t, V(9.6f, 0.11f, 11.4f), V(2.5f, 0.22f, 3f));
            Tell(t, "Jars", V(9.85f, 0.65f, 11.4f), V(1.7f, 1.1f, 2.7f), "눈 모자를 쓴 장독들이다. 몇 개인지 세어 볼까?");
            Tell(t, "BigSnowman", V(-6f, 0.75f, 11f), V(0.9f, 1.5f, 0.9f), "갓을 쓴 눈사람이다. 할아버지를 닮았다.");
            Tell(t, "SmallSnowman", V(-5.35f, 0.5f, 9.75f), V(0.6f, 1f, 0.6f), "꼬마 눈사람이다. 큰 눈사람 옆에 꼭 붙어 있다.");
            Tell(t, "RedSnowman", V(8.2f, 0.58f, 17.6f), V(0.7f, 1.2f, 0.7f), "빨간 모자를 쓴 눈사람이다. 혼자 구석에서 숨바꼭질하나 보다.");
            Tell(t, "PersimmonTree", V(-7f, 1f, 14.4f), V(0.5f, 2f, 0.5f), "감이 몇 개 남아 있다. 까치 먹으라고 남겨 둔 '까치밥'이다.");
            Tell(t, "YutBoard", V(6.7f, 0.05f, 12.9f), V(1.8f, 0.08f, 1.3f), "윷판이다. 아침이 되면 온 가족이 한판 하기로 했다.");
            Tell(t, "Campfire", V(5.2f, 0.25f, 14.4f), V(0.9f, 0.4f, 0.9f), "모닥불이 타닥타닥 탄다. 손이 따뜻해진다.");

            // 깨어난 몽실이. 대문이 열리면 종각 앞으로 먼저 간다.
            Friend("SheepYard", t, V(2.9f, 0f, 10.6f), 160f, NewYearContent.Soup, NewYearContent.Gate, "'까치한테 노래를 배우면 대문을 열 수 있을 거야!' 몽실이가 종틀 쪽을 가리킨다.");

            // 종틀과 까치
            Transform rack = Group("BellRack", t);
            rack.localPosition = V(-4.4f, 0f, 16.6f);
            foreach (float x in new[] { -1.05f, 1.05f }) Solid("Post", rack, V(x, 1.1f, 0f), V(0.2f, 2.2f, 0.2f));
            Solid("Bar", rack, V(0f, 2.2f, 0f), V(2.6f, 0.13f, 0.12f));
            string[] names = { "눈꽃", "달", "별", "구름" };
            var bells = new Transform[4]; var glows = new GameObject[4];
            float[] size = { 1.18f, 1f, 0.86f, 0.74f };
            for (int i = 0; i < 4; i++)
            {
                bells[i] = Group("Bell_" + NewYearContent.Notes[i], rack);
                bells[i].localPosition = V(-0.72f + i * 0.48f, 2.14f, 0f);
                NewYearArt.Part("Bell" + i, bells[i]);
                float tag = -0.405f - 0.27f * size[i];
                var box = bells[i].gameObject.AddComponent<BoxCollider>();
                box.center = V(0f, (tag - 0.3f) / 2f, 0f); box.size = V(0.40f, -tag + 0.02f, 0.30f);
                glows[i] = NewYearArt.Halo(bells[i], V(0f, tag, 0.05f), 0.78f);
            }
            Transform magpie = Group("Magpie", rack);
            magpie.localPosition = V(0f, 2.31f, 0f);
            NewYearArt.Part("Magpie", magpie);
            Transform left = Group("LeftWing", magpie), right = Group("RightWing", magpie);
            left.localPosition = V(-0.05f, 0.155f, -0.01f); right.localPosition = V(0.05f, 0.155f, -0.01f);
            NewYearArt.Part("WingL", left); NewYearArt.Part("WingR", right);
            var perch = magpie.gameObject.AddComponent<BoxCollider>();
            perch.center = V(0f, 0.14f, 0f); perch.size = V(0.28f, 0.32f, 0.36f);
            GameObject[] pictures = NewYearContent.Notes.Select((_, i) => NewYearArt.Emblem(i, magpie, V(0f, 0.46f, 0f))).ToArray();
            var bird = magpie.gameObject.AddComponent<SongBird>();
            Set(bird, ("requiredFact", Solved(NewYearContent.Soup)), ("singsOnFact", false), ("clueId", NewYearContent.SongClue), ("song", NewYearContent.Song), ("leftWing", left), ("rightWing", right),
                ("emblems", NewYearContent.Notes.Select((n, i) => Row(("note", n), ("picture", pictures[i])))), ("text", "까치가 노래한다. 떠오르는 그림을 순서대로 잘 보자."), ("sleepingText", "까치가 깃털을 부풀리고 졸고 있다."), ("range", 3.2f));
            Set(rack.gameObject.AddComponent<ChimeStation>(), ("view", LookFrom(rack, V(-4.4f, 1.86f, 14.1f), V(-4.4f, 1.78f, 16.6f))), ("puzzleId", NewYearContent.Bells), ("range", 3f),
                ("chimes", NewYearContent.Notes.Select((n, i) => Row(("note", n), ("label", names[i]), ("body", bells[i]), ("glow", glows[i])))), ("song", NewYearContent.Song), ("bird", bird),
                ("introText", "그림이 달린 종 네 개가 있다. 까치의 노래와 같은 그림을 차례로 울려 보자."),
                ("wrongText", "까치가 괜찮다는 듯 고개를 끄덕인다. 까치를 눌러 노래를 다시 들어 보자."), ("solvedText", "딩동댕! 까치가 기뻐서 폴짝폴짝 뛴다."));

            // 까치가 떨어뜨린 쪽지
            Transform note = Group("GateNoteHolder", t);
            Show(Solved(NewYearContent.Bells), Clue(NewYearContent.GateClue, note, V(-0.45f, 1.36f, 19.70f), 0f, "Clue1", new Vector2(0.86f, 0.66f), 0.95f, "까치가 떨어뜨린 쪽지다. 할머니 글씨다.").gameObject);

            // 대문과 자물쇠
            foreach ((string name, float x, float width, float turn) in new[] { ("GateL", 1.2f, 1f, -100f), ("GateR", 3.2f, -1f, 100f) })
            {
                FactMover leaf = Door(name, t, x, 20f, width, Solved(NewYearContent.Gate), V(0f, turn, 0f));
                Set(leaf, ("duration", 1.8f));
                GameObject art = NewYearArt.Part("GateDoor", leaf.transform);
                if (width < 0f) art.transform.localScale = Vector3.Scale(art.transform.localScale, V(-1f, 1f, 1f));
                Set(leaf.gameObject.AddComponent<MessageObject>(), ("text", "언덕으로 나가는 대문이다. 오른쪽에 숫자 자물쇠가 달려 있다."), ("silentWhenOpen", leaf), ("range", 2.6f));
            }
            Transform code = Group("GateLock", t);
            code.localPosition = V(4.42f, 1.30f, 19.68f);
            NewYearArt.Part("LockPlate", code);
            Solid("Plate", code, V(0f, 0.06f, 0.08f), V(0.9f, 0.64f, 0.12f));
            Transform[] wheels = Enumerable.Range(0, 3).Select(i =>
            {
                Transform w = Group("Wheel" + i, code);
                w.localPosition = V(-0.19f + i * 0.19f, -0.09f, 0f);
                NewYearArt.Part("Wheel", w);
                w.gameObject.AddComponent<SphereCollider>().radius = 0.096f; // 돌아가도 모양이 같다.
                return w;
            }).ToArray();
            Transform lever = Group("GateLever", code);
            lever.localPosition = V(0.355f, -0.10f, 0f);
            NewYearArt.Part("Lever", lever);
            var grip = lever.gameObject.AddComponent<BoxCollider>();
            grip.center = V(0f, 0.07f, -0.04f); grip.size = V(0.11f, 0.22f, 0.12f);
            Set(code.gameObject.AddComponent<CodeStation>(), ("view", View(code, V(0f, 0.02f, -1.02f), V(0f, -0.10f, 0f))), ("puzzleId", NewYearContent.Gate), ("requiredFact", Solved(NewYearContent.Bells)), ("range", 2.8f),
                ("answer", NewYearContent.GateAnswer), ("wheels", wheels), ("lever", lever),
                ("blockedText", "자물쇠가 꽁꽁 얼어 있다. 종소리가 울리면 녹을지도 모른다."), ("introText", "등불, 눈사람, 장독 그림 아래에 숫자 바퀴가 있다. 몇 개씩일까?"),
                ("wrongText", "달그락. 안 열린다. 마당을 한 바퀴 돌며 다시 세어 보자."), ("solvedText", "찰칵! 다섯, 셋, 일곱. 대문이 활짝 열렸다."));

            Pouch(3, t, V(-6.35f, 0.12f, 13.75f), 30f);
            Pouch(4, t, V(10.75f, 0.12f, 13.55f), -30f);
        }

        /// <summary>따라다니는 몽실이. from을 풀면 나타나고 to를 풀면 다음 자리로 떠난다.</summary>
        static void Friend(string name, Transform parent, Vector3 at, float yaw, string from, string to, string text)
        {
            Transform holder = Group(name + "Holder", parent), middle = Group(name + "Stay", holder), body = Group(name, middle);
            body.localPosition = at; body.localRotation = Quaternion.Euler(0f, yaw, 0f);
            NewYearArt.Part("SheepAwake", body, Vector3.zero, 0f, 1.15f);
            var box = body.gameObject.AddComponent<BoxCollider>();
            box.center = V(0f, 0.5f, 0f); box.size = V(0.62f, 1f, 1f);
            Set(body.gameObject.AddComponent<MessageObject>(), ("text", text), ("range", 2.8f));
            Show(Solved(from), middle.gameObject);
            if (to != null) Show(Solved(to), body.gameObject, true);
        }

        // ---- 종각 언덕 (P5) ----

        static void BuildHill(Transform t)
        {
            // 불꽃놀이
            Transform stand = Group("FireworkStand", t);
            Solid("Table", stand, V(-2.2f, 0.28f, 27.6f), V(2.6f, 0.55f, 0.46f));
            (string id, string label, int part)[] row = { ("sun", "해", 3), ("butterfly", "나비", 1), ("flower", "꽃", 0), ("heart", "하트", 2) };
            var pieces = row.Select((p, i) =>
            {
                Transform b = Group("Mortar_" + p.id, stand);
                b.localPosition = V(-3.13f + i * 0.62f, 0.56f, 27.6f);
                NewYearArt.Part("Mortar" + p.part, b);
                Solid("Tap", b, V(0f, 0.32f, 0f), V(0.34f, 0.66f, 0.30f));
                return Row(("id", p.id), ("label", p.label), ("body", b));
            }).ToArray();
            Set(stand.gameObject.AddComponent<SequenceStation>(), ("view", LookFrom(stand, V(-2.7f, 1.42f, 25.1f), V(-2.7f, 1.12f, 27.6f))), ("puzzleId", NewYearContent.Fireworks), ("range", 3f),
                ("pieces", pieces), ("answer", NewYearContent.FireAnswer), ("chosenOffset", V(0f, 0.13f, 0f)),
                ("introText", "그림이 그려진 폭죽 네 개가 있다. 안내판의 순서대로 눌러 불을 붙이자."), ("wrongText", "피식. 심지가 꺼졌다. 순서를 다시 생각해 보자."), ("solvedText", "치지직… 펑! 밤하늘에 불꽃이 활짝 피었다!"));
            Clue(NewYearContent.FireClue, t, V(-4.35f, 1.42f, 27.76f), 0f, "Clue2", new Vector2(0.86f, 0.66f), 0.95f, "불꽃놀이 순서가 적힌 안내판이다.");
            Transform sky = Group("FireworkSky", t), shells = Group("Shells", sky);
            NewYearArt.Bursts(shells);
            Show(Solved(NewYearContent.Fireworks), shells.gameObject);

            // 종각과 새해 종
            Solid("PavilionFloor", t, V(6.5f, 0.05f, 28f), V(4.8f, 0.14f, 4.8f));
            foreach (float x in new[] { 4.8f, 8.2f }) foreach (float z in new[] { 26.3f, 29.7f }) Solid("Pillar", t, V(x, 1.5f, z), V(0.36f, 3f, 0.36f));
            Transform bell = Group("NewYearBell", t);
            bell.localPosition = V(6.5f, 0f, 28f);
            Solid("Bronze", bell, V(0f, 1.4f, 0f), V(1.2f, 1.5f, 1.2f));
            Set(bell.gameObject.AddComponent<ExitDoor>(), ("requiredFact", Solved(NewYearContent.Fireworks)), ("exitFact", Solved(NewYearContent.Exit)), ("lockedText", "커다란 새해 종이다. '불꽃놀이가 끝난 뒤에 울려 주세요'라고 적혀 있다."), ("range", 3.2f));
            NewYearArt.Part("Striker", t, V(4.38f, 1.08f, 28f));
            Tell(t, "StrikerTap", V(4.75f, 1.08f, 28f), V(0.7f, 0.24f, 0.3f), "종을 치는 통나무다. 혼자 밀기엔 무겁지만, 몽실이랑 같이라면 문제없다.");
            Friend("SheepHill", t, V(4.0f, 0f, 26.0f), 150f, NewYearContent.Gate, null, "'저기 폭죽 보이지? 불꽃놀이가 끝나면 같이 종을 치자!'");
            Pouch(5, t, V(9.35f, 0.12f, 31.2f), 200f);
        }

        // ---- 연출과 최적화 ----

        static void BuildMood()
        {
            var (gentle, wake) = NewYearArt.Moods();
            Set(new GameObject("MoodDirector").AddComponent<MoodDirector>(), ("gentle", gentle), ("wake", wake), ("wakeFact", Solved(NewYearContent.Fireworks)), ("lamps", new object[0]));
        }

        static void BuildCulling(Transform world, Camera view)
        {
            Transform art = world.Find("Art");
            Set(new GameObject("ZoneCulling").AddComponent<ZoneCulling>(), ("view", view),
                ("zones", new[] { ("Room", NewYearArt.Box(-4.1f, 4.1f, -1f, 3f, -0.2f, 7.1f)), ("Kitchen", NewYearArt.Box(4.1f, 10f, -1f, 3f, -0.2f, 7.1f)), ("Yard", NewYearArt.Box(-8.8f, 11.8f, -1f, 14f, 7.1f, 20f)), ("Hill", NewYearArt.Box(-9f, 13f, -1f, 14f, 20f, 36f)) }
                    .Select(z => Row(("id", z.Item1), ("bounds", z.Item2), ("roots", new[] { world.Find(z.Item1), art.Find(z.Item1) })))),
                // 담이 낮아 마당과 언덕은 담 너머로도 서로 보인다.
                ("portals", new (int a, int b, Bounds opening, FactMover door)[]
                {
                    (0, 1, NewYearArt.Box(4f, 4.2f, 0f, 2.2f, 3.2f, 4.6f), kitchenDoor), (0, 2, NewYearArt.Box(0.2f, 2f, 0f, 2.2f, 7f, 7.2f), yardDoor), (2, 3, NewYearArt.Box(-30f, 34f, 0f, 30f, 19.9f, 20.1f), null),
                }.Select(p => Row(("a", p.a), ("b", p.b), ("opening", p.opening), ("door", p.door)))));
        }
    }
}
