using System.Collections.Generic;
using EscapeRoom.Content;
using EscapeRoom.Core;
using UnityEditor;
using UnityEngine;

namespace EscapeRoom.Editor
{
    /// <summary>맵 3의 글과 소리. docs/scenarios/03-new-year.md를 따른다.</summary>
    public static class NewYearContent
    {
        public const string RiceCake = "newyear.ricecake", Dumpling = "newyear.dumpling";
        public const string Dolls = "newyear.p1_dolls", Soup = "newyear.p2_soup", Bells = "newyear.p3_bells", Gate = "newyear.p4_gate", Fireworks = "newyear.p5_fireworks", Exit = "newyear.exit";
        public const string ZodiacClue = "newyear.zodiac", SoupClue = "newyear.recipe", SongClue = "newyear.song", GateClue = "newyear.gate_note", FireClue = "newyear.fire_note";
        public static readonly string[] Pouches = { "newyear.pouch1", "newyear.pouch2", "newyear.pouch3", "newyear.pouch4", "newyear.pouch5" };
        public static readonly string[] PouchTexts =
        {
            "'당번 인수인계 하나. 새해 당번은 몽실이. 잠이 아주 많음!' 복주머니 속 쪽지에 말발굽 도장이 찍혀 있다.",
            "'둘. 몽실이는 떡국 냄새에 제일 약함. 따끈할수록 좋음.' 또 말발굽 도장이다.",
            "'셋. 까치는 노래를 좋아함. 틀려도 절대 화내지 않음.'",
            "'넷. 혼자 하면 힘들지만, 같이 하면 하나도 안 힘듦.'",
            "'다섯. 사실은 나도 작년에 늦잠 잤음. 몽실이한텐 비밀!' 말도 늦잠을 잤었구나!",
        };
        public static readonly string[] DollAnswer = { "horse", "sheep", "monkey", "rooster" };
        public static readonly int[] SoupAnswer = { 2, 3, 6 }; // 달걀, 만두, 떡
        public static readonly string[] Notes = { "G", "C", "D", "E" };                 // 눈꽃, 달, 별, 구름
        public static readonly string[] Song = { "G", "C", "C", "C", "E", "D" };        // 올드 랭 사인의 첫머리
        public static readonly int[] GateAnswer = { 5, 3, 7 };                          // 등불, 눈사람, 장독
        public static readonly string[] FireAnswer = { "flower", "butterfly", "heart", "sun" };

        public static string Solved(string puzzle) => FactId.PuzzleSolved(puzzle);
        static AudioClip Clip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(NewYearScene.Folder + "/Audio/" + path + ".ogg");

        public static void Fill(MapDefinition map)
        {
            map.id = "newyear";
            map.title = "새해를 깨워라!";
            map.summary = "새해를 데려올 아기 양이 늦잠을 잔다.\n자정이 오기 전에 깨워서 새해를 열자!";
            map.spookiness = 0;
            map.endFact = Solved(Exit);
            map.themeFact = Solved(Soup);
            map.musicBed = Clip("newyear_bed");
            map.musicTheme = Clip("newyear_theme");
            map.ambience = Clip("room");
            map.calmFact = Solved(Soup); // 마당으로 나가면 겨울밤 바람이 들린다.
            map.calmAmbience = Clip("yard");
            map.pulseFact = null;
            map.pulse = null;
            map.items = new List<ItemEntry>
            {
                new ItemEntry { id = RiceCake, title = "떡", description = "동글납작하게 썬 하얀 떡. 떡국에 빠질 수 없다." },
                new ItemEntry { id = Dumpling, title = "만두", description = "할머니가 빚은 통통한 만두. 떡국에 넣으면 맛있다." },
            };
            map.collectibleTitle = "복주머니";
            map.collectibles = new List<ItemEntry>();
            for (int i = 0; i < Pouches.Length; i++) map.collectibles.Add(new ItemEntry { id = Pouches[i], title = $"복주머니 {i + 1}", description = PouchTexts[i] });
            map.clues = new List<ClueEntry>
            {
                new ClueEntry { id = ZodiacClue, title = "열두 띠", text = "쥐, 소, 호랑이, 토끼, 용, 뱀, 말, 양, 원숭이, 닭, 개, 돼지. 해마다 한 동물씩, 화살표를 따라 돈다." },
                new ClueEntry { id = SoupClue, title = "할머니의 떡국", text = "달걀은 두 개. 만두는 달걀보다 하나 더. 떡은 만두의 두 배! 모두 합쳐 열한 개." },
                new ClueEntry { id = SongClue, title = "까치의 노래", text = "눈꽃, 달, 달, 달, 구름, 별" },
                new ClueEntry { id = GateClue, title = "대문 여는 법", text = "마당을 천천히 둘러보고 등불, 눈사람, 장독을 하나하나 세어 보렴." },
                new ClueEntry { id = FireClue, title = "불꽃놀이 순서", text = "꽃이 피면 바로 다음에 나비가 온다. 하트는 나비보다 나중에. 맨 마지막은 새해를 여는 해님!" },
            };
            map.puzzles = new List<PuzzleEntry>
            {
                Puzzle(Dolls, "띠 인형 줄 세우기", null,
                    "낮은 장 위에 띠 인형 네 개가 있다. 벽에 걸린 열두 띠 그림을 살펴보자.",
                    "그림의 화살표를 따라가며 말부터 찾아보자. 말 다음은 누구일까?",
                    "왼쪽부터 말, 양, 원숭이, 닭이다."),
                Puzzle(Soup, "할머니의 떡국", Solved(Dolls),
                    "부엌 솥에서 국물이 끓고 있다. 떡과 만두를 찾아 솥 앞의 빈 그릇에 담자.",
                    "벽에 할머니의 조리법이 있다. 달걀 두 개부터 시작해서 하나씩 계산해 보자.",
                    "달걀 두 개, 만두 세 개, 떡 여섯 개를 넣고 섞으면 된다."),
                Puzzle(Bells, "까치와 새해 종", Solved(Soup),
                    "마당의 종틀 위에 까치가 앉아 있다. 까치를 눌러 노래를 들어 보자.",
                    "까치가 노래할 때 떠오르는 그림이 종에도 달려 있다. 같은 그림의 종을 차례로 울리자.",
                    "눈꽃, 달, 달, 달, 구름, 별 차례로 울리면 된다."),
                Puzzle(Gate, "대문 자물쇠", Solved(Bells),
                    "대문 옆에 까치가 떨어뜨린 쪽지가 있다. 자물쇠의 그림과 비교해 보자.",
                    "마당에 있는 등불, 눈사람, 장독이 몇 개인지 하나씩 세어 보자. 처마 밑과 종틀도 잊지 말자.",
                    "등불 다섯, 눈사람 셋, 장독 일곱. 자물쇠를 5, 3, 7로 맞추면 된다."),
                Puzzle(Fireworks, "새해 불꽃놀이", Solved(Gate),
                    "언덕에 폭죽 네 개와 안내판이 있다. 안내판의 순서대로 불을 붙이자.",
                    "꽃과 나비는 꼭 붙어 있고, 해는 맨 마지막이다. 하트는 어디에 들어갈까?",
                    "꽃, 나비, 하트, 해 차례로 누르면 된다."),
                Puzzle(Exit, "새해 종 울리기", Solved(Fireworks),
                    "불꽃이 터졌다! 이제 종각의 커다란 종만 남았다.",
                    "종을 울리면 새해가 온다. 아직 찾지 못한 복주머니가 있다면 지금 둘러봐도 좋다.",
                    "종각 안의 커다란 종을 누르면 된다."),
            };
            map.stories = new List<StoryEntry>
            {
                Story("intro", null,
                    "할머니 집에서 맞는 섣달그믐 밤! 그런데 벽시계가 11시에서 꼼짝도 안 하네?",
                    "(이불 속에서 콜콜 소리가 난다.)",
                    "아기 양이 자고 있다! 목에 '새해 당번 몽실이'라고 적혀 있어.",
                    "새해를 데려올 당번이 늦잠을 자면, 새해가 못 오는 거잖아. 빨리 깨우자!"),
                Story("kitchen", Solved(Dolls), "(드르륵, 부엌문이 열린다.)", "부엌에서 맛있는 냄새가 난다. 몽실이도 이 냄새를 맡으면 일어나지 않을까?"),
                Story("awake", Solved(Soup),
                    "(보글보글, 떡국 냄새가 온 집 안에 퍼진다.)",
                    "'음매… 떡국이다!' 몽실이가 벌떡 일어났다!",
                    "'큰일 났다, 내가 새해 당번인데! 같이 가 줄래?'",
                    "(몽실이가 마당 문을 힘껏 밀고 달려 나간다. 시계가 다시 움직인다!)"),
                Story("magpie", Solved(Bells), "(까치가 신나게 날갯짓하더니 대문 옆에 쪽지를 떨어뜨린다.)", "까치가 우리를 도와주려나 봐!"),
                Story("hill", Solved(Gate), "대문이 열렸다! 언덕 위에 커다란 종이 보여.", "'저 종을 치면 새해가 와! 그런데 불꽃놀이가 먼저야.'"),
                Story("fire", Solved(Fireworks), "(펑! 펑펑! 밤하늘에 꽃과 나비가 활짝 핀다.)", "우아, 정말 예쁘다!", "'이제 자정이야! 우리 같이 종을 치자!'"),
            };
            map.zones = new List<ZoneEntry>
            {
                new ZoneEntry { id = "room", title = "할머니의 안방", entry = new Vector3(1.6f, 0f, 1f), yaw = -40f },
                new ZoneEntry { id = "kitchen", title = "부엌", entry = new Vector3(5.6f, 0f, 3.9f), yaw = 90f, requires = Solved(Dolls) },
                new ZoneEntry { id = "yard", title = "눈 내린 마당", entry = new Vector3(1.2f, 0f, 9f), yaw = -20f, requires = Solved(Soup) },
                new ZoneEntry { id = "hill", title = "종각 언덕", entry = new Vector3(2.2f, 0f, 21.6f), yaw = 20f, requires = Solved(Gate) },
            };
            map.endings = new List<EndingEntry>
            {
                new EndingEntry
                {
                    id = "newyear.true", title = "새해 첫 해", requires = System.Array.ConvertAll(Pouches, FactId.ItemOwned),
                    lines = new[]
                    {
                        "(대앵! 종소리가 온 마을에 울려 퍼진다.)",
                        "'새해 복 많이 받아! 네 덕분에 새해가 왔어.'",
                        "몽실아, 이 복주머니들 네 거지? 작년 당번이 남긴 거야.",
                        "'어? 말 형도 작년에 늦잠을 잤대! 나만 그런 게 아니었구나.'",
                        "(하늘이 환해지며 새해 첫 해가 떠오른다.)",
                    },
                    text = "복주머니 다섯 개를 모두 모아 몽실이에게 돌려주었다.\n\n몽실이는 쪽지 하나를 새로 썼다.\n\"다음 당번 원숭이에게. 늦잠 자도 괜찮아.\n도와줄 친구가 꼭 있을 거야.\"\n\n우리는 어깨동무를 하고 새해 첫 해를 보았다.\n새해 복 많이 받으세요!",
                },
                new EndingEntry
                {
                    id = "newyear.basic", title = "새해가 왔다!",
                    lines = new[] { "(대앵! 종소리가 온 마을에 울려 퍼진다.)", "'새해 복 많이 받아! 네 덕분에 새해가 왔어.'", "너도 새해 복 많이 받아, 몽실아! 내일은 늦잠 자도 돼." },
                    text = "종이 울리고 새해가 왔다.\n\n마을 집집마다 웃음소리가 들린다.\n몽실이는 남은 떡국을 두 그릇이나 먹고 다시 잠들었다.\n\n복주머니가 아직 어딘가에 남아 있다. 다섯 개를 모두 찾아보자.",
                },
            };
            map.sounds = Sounds();
        }

        static PuzzleEntry Puzzle(string id, string title, string requires, params string[] hints) =>
            new PuzzleEntry { id = id, title = title, requires = requires == null ? new string[0] : new[] { requires }, hints = hints };

        static StoryEntry Story(string id, string requires, params string[] lines) =>
            new StoryEntry { id = "newyear." + id, requires = requires == null ? new string[0] : new[] { requires }, lines = lines };

        static List<SoundEntry> Sounds()
        {
            var list = new List<SoundEntry>();
            void Cue(string id, string clip, float volume = 1f) => list.Add(new SoundEntry { id = id, clip = Clip("Sfx/" + clip), volume = volume });
            void Fact(string fact, string clip, float volume = 1f, float delay = 0f) => list.Add(new SoundEntry { fact = fact, clip = Clip("Sfx/" + clip), volume = volume, delay = delay });
            Cue("jar.slide", "doll");
            Cue("mix.insert", "bowl"); Cue("mix.drop", "plop"); Cue("mix.pour", "pour", 0.8f); Cue("mix.fail", "burp", 0.7f);
            foreach (string n in Notes) { Cue("chime." + n, "chime_" + n); Cue("bird." + n, "bird_" + n, 0.7f); }
            Cue("dial.tick", "dial", 0.8f); Cue("lever.stuck", "stuck", 0.8f);
            Cue("book.pull", "fuse", 0.8f); Cue("book.back", "fizzle", 0.8f);
            Cue("ending.newyear.true", "bigbell"); Cue("ending.newyear.basic", "bigbell");

            Fact(FactId.StoryDone("newyear.intro"), "snore", 0.5f, 0.4f);
            foreach (string p in new[] { Dolls, Soup, Bells, Gate }) Fact(Solved(p), "solve");
            Fact(Solved(Dolls), "slide", 0.7f, 0.7f);
            Fact(Solved(Soup), "baa", 0.7f, 1.2f); Fact(Solved(Soup), "slide", 0.7f, 2.2f);
            Fact(Solved(Bells), "flutter", 0.6f, 0.8f);
            Fact(Solved(Gate), "gate", 0.8f, 0.6f);
            Fact(Solved(Fireworks), "fireworks"); Fact(Solved(Fireworks), "solve", 0.7f, 0.3f);
            foreach (string id in new[] { RiceCake, Dumpling }) Fact(FactId.ItemOwned(id), "pickup", 0.8f);
            foreach (string id in Pouches) Fact(FactId.ItemOwned(id), "coins", 0.7f);
            return list;
        }
    }
}
