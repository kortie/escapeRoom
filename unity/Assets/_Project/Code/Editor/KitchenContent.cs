using System.Collections.Generic;
using EscapeRoom.Content;
using EscapeRoom.Core;
using UnityEditor;
using UnityEngine;

namespace EscapeRoom.Editor
{
    /// <summary>맵 2의 글과 소리. docs/scenarios/02-tiny-kitchen.md를 따른다.</summary>
    public static class KitchenContent
    {
        public const string StarSalt = "kitchen.star_salt", Dew = "kitchen.dew";
        public const string Scale = "kitchen.p1_scale", Spices = "kitchen.p2_spices", Robot = "kitchen.p3_robot", Mirrors = "kitchen.p4_mirrors", Candy = "kitchen.p5_candy", Exit = "kitchen.exit";
        public const string ScaleNote = "kitchen.scale_note", SpiceNote = "kitchen.spice_note", Recipe = "kitchen.recipe";
        public static readonly string[] Notes = { "kitchen.note1", "kitchen.note2", "kitchen.note3", "kitchen.note4", "kitchen.note5" };
        public static readonly string[] NoteTexts =
        {
            "'콩알 사탕은 성공이야! 그런데 되돌리는 사탕을 아직 안 만들었네. 하하.' 이모 글씨다. 유난히 작다.",
            "'큰일이다. 연필이 통나무만 하다. 글씨가 작아도 이해해 줘.' 연필이 통나무만 하다고?",
            "'먼지대장이 의자 밑에서 길을 잃었어. 무섭게 생겼지만 순한 친구야.'",
            "'또또는 내가 조종해. 네가 잘 따라와 줘서 얼마나 든든한지 몰라.' 이모가 나를 보고 있었어?",
            "'골무 뒤는 아늑하다. 사탕이 완성되면 제일 먼저 뛰어나갈게!' 골무 뒤라니, 바로 여기잖아.",
        };
        public static readonly string[] SpiceAnswer = { "red", "yellow", "green", "white" };
        public static readonly int[] CandyAnswer = { 2, 4, 6 }; // 별소금, 이슬, 꿀

        public static string Solved(string puzzle) => FactId.PuzzleSolved(puzzle);
        static AudioClip Clip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(KitchenScene.Folder + "/Audio/" + path + ".ogg");

        public static void Fill(MapDefinition map)
        {
            map.id = "kitchen";
            map.title = "콩알만 한 대소동";
            map.summary = "이모의 사탕을 먹었더니 콩알만 해졌다.\n가족이 돌아오기 전에 원래대로 돌아가자!";
            map.spookiness = 0;
            map.endFact = Solved(Exit);
            map.themeFact = Solved(Scale);
            map.musicBed = Clip("kitchen_bed");
            map.musicTheme = Clip("kitchen_theme");
            map.ambience = Clip("room");
            map.calmFact = Solved(Robot); // 베란다 문밖으로 나가면 새소리가 가까워진다.
            map.calmAmbience = Clip("garden");
            map.pulseFact = null;
            map.pulse = null;
            map.items = new List<ItemEntry>
            {
                new ItemEntry { id = StarSalt, title = "별소금", description = "별 모양으로 반짝이는 소금 결정. 되돌림 사탕의 첫 번째 재료다." },
                new ItemEntry { id = Dew, title = "아침 이슬", description = "갓 핀 꽃에 맺힌 이슬. 되돌림 사탕의 두 번째 재료다." },
            };
            map.collectibleTitle = "이모의 쪽지";
            map.collectibles = new List<ItemEntry>();
            for (int i = 0; i < Notes.Length; i++) map.collectibles.Add(new ItemEntry { id = Notes[i], title = $"이모의 쪽지 {i + 1}", description = NoteTexts[i] });
            map.clues = new List<ClueEntry>
            {
                new ClueEntry { id = ScaleNote, title = "저울 다리", text = "한쪽엔 11g 호두. 빈 접시 네 칸을 모두 채우면 다리가 된다!" },
                new ClueEntry { id = SpiceNote, title = "양념통 정리법", text = "빨강은 노랑의 바로 왼쪽. 초록은 양 끝이 아님. 하양은 초록보다 오른쪽." },
                new ClueEntry { id = Recipe, title = "되돌림 사탕", text = "이슬은 별소금의 두 배. 꿀은 그 둘을 합친 만큼. 모두 열두 방울!" },
            };
            map.puzzles = new List<PuzzleEntry>
            {
                Puzzle(Scale, "저울 엘리베이터", null,
                    "커다란 저울이 한쪽으로 기울어 있다. 앞에 놓인 재료를 올릴 수 있을 것 같다.",
                    "호두는 11그램이다. 네 칸을 모두 채우면서 무게가 같아야 한다.",
                    "각설탕 두 개, 블루베리 한 개, 아몬드 한 개를 올리면 된다."),
                Puzzle(Spices, "뒤죽박죽 양념통", Solved(Scale),
                    "양념통 네 개의 순서가 뒤섞여 있다. 선반 벽에 쪽지가 붙어 있다.",
                    "빨강과 노랑은 꼭 붙어 있다. 초록과 하양이 어디로 갈지 생각해 보자.",
                    "왼쪽부터 빨강, 노랑, 초록, 하양이다."),
                Puzzle(Robot, "길 잃은 먼지대장", Solved(Spices),
                    "로봇청소기가 의자 다리에 갇혀 있다. 바닥의 명령 카드를 살펴보자.",
                    "로봇의 눈으로 생각하자. 의자 다리를 피해 계단처럼 꺾어 가면 된다.",
                    "앞으로, 오른쪽, 앞으로, 왼쪽, 앞으로, 오른쪽, 앞으로를 차례로 넣으면 된다."),
                Puzzle(Mirrors, "숟가락 거울", Solved(Robot),
                    "꽃봉오리가 그늘에 있다. 반짝이는 숟가락 세 개가 화분에 꽂혀 있다.",
                    "햇빛이 처음 닿는 숟가락부터 하나씩 돌려, 빛이 다음 숟가락으로 가게 하자.",
                    "첫째는 둘째 숟가락 쪽, 둘째는 셋째 쪽, 셋째는 꽃 쪽으로 빛이 꺾이게 돌리면 된다."),
                Puzzle(Candy, "되돌림 사탕", Solved(Mirrors),
                    "실험대에 이모의 조리법이 있다. 재료를 스포이트 병에 넣어 보자.",
                    "별소금을 하나로 치면 이슬은 둘, 꿀은 셋이다. 모두 더하면 열두 방울이다.",
                    "별소금 두 방울, 이슬 네 방울, 꿀 여섯 방울을 넣고 섞으면 된다."),
                Puzzle(Exit, "원래 크기로", Solved(Candy),
                    "되돌림 사탕이 완성됐다. 실험대의 접시를 보자.",
                    "사탕을 먹으면 모험이 끝난다. 아직 찾지 못한 쪽지가 있다면 지금 둘러봐도 좋다.",
                    "접시 위의 사탕을 누르면 된다."),
            };
            map.stories = new List<StoryEntry>
            {
                Story("intro", null,
                    "이모네 식탁에 있던 사탕을 먹었을 뿐인데… 주방이 왜 이렇게 커졌지?",
                    "(어디선가 작은 날갯소리가 들린다.)",
                    "무당벌레 로봇이 나를 따라온다. 등에 '또또'라고 적혀 있다.",
                    "여섯 시면 가족이 돌아온다. 그 전에 원래 크기로 돌아가야 해!"),
                Story("bridge", Solved(Scale), "저울이 반듯해졌다! 포크 사다리를 타면 선반으로 건너갈 수 있겠다."),
                Story("rope", Solved(Spices), "(달칵, 하고 양철통 뚜껑이 열린다.)", "실타래가 바닥으로 굴러 내려갔다. 저걸 타면 미끄럼틀보다 신나겠는걸!"),
                Story("salt", FactId.ItemOwned(StarSalt), "별소금이다. 이모가 말하던 '되돌림 사탕'의 재료 아닐까?"),
                Story("boss", Solved(Robot), "먼지대장이 기분 좋게 붕붕거린다. 등에 타라는 것 같다.", "무서운 괴물인 줄 알았는데, 길을 잃었던 거구나."),
                Story("flower", Solved(Mirrors), "꽃이 활짝 피었다! 꽃잎 사이에 이슬이 맺혀 있다.", "(또또가 날개를 펴고 등을 내민다.)"),
                Story("lab", FactId.ClueFound(Recipe), "이 조리법, 글씨가 콩알만 하다. 이모는 왜 이렇게 작게 썼을까?"),
                Story("aunt", Solved(Candy),
                    "(펑! 하고 분홍빛 연기가 피어오른다.)",
                    "'해냈구나! 역시 내 조카야!' 골무 뒤에서 콩알만 한 이모가 뛰어나왔다.",
                    "이모도 작아져 있었던 거야? 그럼 또또를 조종한 것도 이모?",
                    "'자, 여섯 시가 다 됐어. 어서 사탕을 먹자!'"),
            };
            map.zones = new List<ZoneEntry>
            {
                new ZoneEntry { id = "counter", title = "조리대", entry = new Vector3(20f, 27f, 37.5f), yaw = -80f },
                new ZoneEntry { id = "shelf", title = "양념 선반", entry = new Vector3(-7f, 31.2f, 40f), yaw = -75f, requires = Solved(Scale) },
                new ZoneEntry { id = "floor", title = "주방 바닥", entry = new Vector3(18f, 0f, -13f), yaw = 95f, requires = Solved(Spices) },
                new ZoneEntry { id = "veranda", title = "베란다 텃밭", entry = new Vector3(61.5f, 0f, -6f), yaw = 110f, requires = Solved(Robot) },
                new ZoneEntry { id = "bench", title = "이모의 실험대", entry = new Vector3(-24f, 22f, -5f), yaw = -70f, requires = Solved(Mirrors) },
            };
            map.endings = new List<EndingEntry>
            {
                new EndingEntry
                {
                    id = "kitchen.true", title = "이건 뭐야?", requires = System.Array.ConvertAll(Notes, FactId.ItemOwned),
                    lines = new[]
                    {
                        "(몸이 간질간질하더니, 주방이 쑥쑥 작아진다.)",
                        "이모, 쪽지 다섯 장 다 찾았어. 다음부터는 큰 글씨로 써 줘!",
                        "(그날 저녁, 식탁에서 아빠가 알록달록한 사탕 하나를 집어 든다.)",
                        "아빠, 안 돼! 그거 먹으면…!",
                    },
                    text = "이모의 쪽지를 모두 모아 원래 크기로 돌아왔다.\n\n저녁 식탁은 평화로웠다.\n아빠가 사탕 하나를 집어 들기 전까지는.\n\n\"이건 뭐야?\"",
                },
                new EndingEntry
                {
                    id = "kitchen.basic", title = "아무 일도 없었어요",
                    lines = new[] { "(몸이 간질간질하더니, 주방이 쑥쑥 작아진다.)", "(현관문이 열리고 가족들의 목소리가 들린다.)", "우리? 아무 일도 없었는데. 그렇지, 이모?" },
                    text = "이모와 나는 여섯 시 정각에 원래 크기로 돌아왔다.\n\n가족들이 들어왔을 때 우리는 나란히 서서 웃고 있었다.\n머리카락에 붙은 빵 부스러기만 빼면 완벽했다.\n\n이모의 작은 쪽지가 아직 어딘가에 남아 있다. 다섯 장을 모두 찾아보자.",
                },
            };
            map.sounds = Sounds();
        }

        static PuzzleEntry Puzzle(string id, string title, string requires, params string[] hints) =>
            new PuzzleEntry { id = id, title = title, requires = requires == null ? new string[0] : new[] { requires }, hints = hints };

        static StoryEntry Story(string id, string requires, params string[] lines) =>
            new StoryEntry { id = "kitchen." + id, requires = requires == null ? new string[0] : new[] { requires }, lines = lines };

        static List<SoundEntry> Sounds()
        {
            var list = new List<SoundEntry>();
            void Cue(string id, string clip, float volume = 1f) => list.Add(new SoundEntry { id = id, clip = Clip("Sfx/" + clip), volume = volume });
            void Fact(string fact, string clip, float volume = 1f, float delay = 0f) => list.Add(new SoundEntry { fact = fact, clip = Clip("Sfx/" + clip), volume = volume, delay = delay });
            Cue("scale.put", "scale_put"); Cue("scale.take", "scale_take", 0.8f);
            Cue("jar.slide", "jar");
            Cue("card.put", "card"); Cue("card.take", "card_back", 0.8f);
            Cue("robot.start", "robot", 0.5f); Cue("robot.bump", "bump"); Cue("robot.lost", "lost", 0.35f);
            Cue("mirror.turn", "mirror", 0.8f);
            Cue("mix.insert", "cork"); Cue("mix.drop", "drop"); Cue("mix.pour", "pour", 0.8f); Cue("mix.fail", "hiccup");
            Cue("ride.climb", "climb", 0.8f); Cue("ride.slide", "slide"); Cue("ride.robot", "robot", 0.45f); Cue("ride.fly", "wings", 0.45f);
            Cue("ending.kitchen.true", "sparkle", 0.8f); Cue("ending.kitchen.basic", "sparkle", 0.7f);

            Fact(FactId.StoryDone("kitchen.intro"), "wings", 0.3f);
            Fact(Solved(Scale), "solve"); Fact(Solved(Spices), "solve"); Fact(Solved(Spices), "tin", 0.8f, 0.8f); Fact(Solved(Spices), "slide", 0.6f, 1.6f);
            Fact(Solved(Robot), "solve"); Fact(Solved(Robot), "happy", 0.45f, 0.9f);
            Fact(Solved(Mirrors), "solve"); Fact(Solved(Mirrors), "bloom", 0.8f, 0.5f);
            Fact(Solved(Candy), "poof"); Fact(Solved(Candy), "solve", 0.9f, 0.6f);
            foreach (string id in new[] { StarSalt, Dew }) Fact(FactId.ItemOwned(id), "pickup", 0.8f);
            foreach (string id in Notes) Fact(FactId.ItemOwned(id), "paper", 0.8f);
            return list;
        }
    }
}
