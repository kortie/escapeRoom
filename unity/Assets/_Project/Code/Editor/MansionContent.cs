using System.Collections.Generic;
using EscapeRoom.Content;
using EscapeRoom.Core;
using UnityEditor;
using UnityEngine;

namespace EscapeRoom.Editor
{
    /// <summary>맵 1의 글과 소리. docs/scenarios/01-mansion-1159.md를 따른다.</summary>
    static class MansionContent
    {
        public const string MinuteHand = "mansion.minute_hand", Crank = "mansion.crank", WorkshopKey = "mansion.workshop_key", Lens = "mansion.lens";
        public const string Clock = "mansion.p1_clock", Books = "mansion.p2_books", WorkshopDoor = "mansion.workshop_door", Gears = "mansion.p3_gears",
            Chimes = "mansion.p4_chimes", Moon = "mansion.p5_moon", Minute = "mansion.p6_minute", Exit = "mansion.exit";
        public const string Photo = "mansion.photo", Diary = "mansion.diary", Blueprint = "mansion.blueprint", SongClue = "mansion.song", Letter = "mansion.letter";
        public static readonly string[] Drawings = { "mansion.drawing1", "mansion.drawing2", "mansion.drawing3", "mansion.drawing4", "mansion.drawing5" };
        public const int ClockAnswer = 3 * 60 + 40;
        public static readonly int[] MoonAnswer = { 1, 4, 9, 7 }; // 눈꽃 1시, 벚꽃 4시, 단풍 9시, 해바라기 7시

        static string Solved(string puzzle) => FactId.PuzzleSolved(puzzle);
        static AudioClip Clip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(MansionScene.Folder + "/Audio/" + path + ".ogg");

        public static void Fill(MapDefinition map)
        {
            map.id = "mansion";
            map.title = "11시 59분의 저택";
            map.summary = "내일이면 팔리는 외할아버지의 저택.\n모든 시계가 자정 1분 전에 멈춰 있다.";
            map.spookiness = 2;
            map.endFact = Solved(Exit);
            map.themeFact = Solved(Clock);
            map.musicBed = Clip("mansion_bed");
            map.musicTheme = Clip("mansion_theme");
            map.ambience = Clip("rain");
            map.calmFact = Solved(Gears); // 새가 깨어나면 비가 그친다.
            map.calmAmbience = Clip("Sfx/night");
            map.pulseFact = Solved(Minute); // 초침은 마지막 1분이 흐른 뒤에야 들린다.
            map.pulse = Clip("mansion_tick");
            map.items = new List<ItemEntry>
            {
                new ItemEntry { id = MinuteHand, title = "분침", description = "길고 가느다란 시곗바늘. 어딘가에서 빠진 것 같다." },
                new ItemEntry { id = WorkshopKey, title = "공방 열쇠", description = "'공방'이라고 새겨진 열쇠." },
                new ItemEntry { id = Crank, title = "크랭크", description = "커다란 장치를 돌리는 손잡이. 잘 보관해 두자." },
                new ItemEntry { id = Lens, title = "달 렌즈", description = "놋쇠 테를 두른 둥근 렌즈. 달빛을 모을 수 있을 것 같다." },
            };
            map.collectibleTitle = "서아의 그림 조각";
            map.collectibles = new List<ItemEntry>();
            foreach (string id in Drawings) map.collectibles.Add(new ItemEntry { id = id, title = "그림 조각", description = "어린 서아가 그린 그림의 한 조각." });
            map.clues = new List<ClueEntry>
            {
                new ClueEntry { id = Photo, title = "가족사진", text = "사진 속 괘종시계의 짧은 바늘은 3과 4 사이, 긴 바늘은 8을 가리킨다." },
                new ClueEntry { id = Diary, title = "할아버지의 일기", text = "서아는 겨울에 태어나, 봄에 첫걸음을 떼고, 가을에 첫 시계를 고쳤고, 여름에 떠났다." },
                new ClueEntry { id = Blueprint, title = "태엽 새 설계도", text = "태엽이 세 번 돌면 새는 한 번 운다. 새의 톱니는 태엽의 톱니보다 세 배 많아야 한다. 태엽의 톱니는 열두 개다." },
                new ClueEntry { id = SongClue, title = "태엽 새의 노래", text = "달 - 별 - 물방울 - 잎 - 달 (솔 - 미 - 도 - 레 - 솔)" },
                new ClueEntry { id = Letter, title = "할아버지의 편지", text = "서아야. 네가 '오늘 안에는 돌아올게'라고 했지. 그래서 나는 오늘이 끝나지 않게 모든 시계를 멈추었단다. 밤길이 무섭지 않게 등불을 켜 두고, 발소리가 들리게 인형도 걷게 했지. 미안하다는 말을 먼저 하지 못한 건 나였어. 이 1분은 네가 돌아오면 함께 흐르게 하자." },
            };
            map.puzzles = new List<PuzzleEntry>
            {
                Puzzle(Clock, "분침 없는 괘종시계", null,
                    "괘종시계에 긴 바늘이 없다. 현관 근처를 둘러보자.",
                    "우산꽂이의 분침을 끼우고, 벽에 걸린 가족사진 속 시계와 비교해 보자.",
                    "시계를 3시 40분에 맞추면 된다."),
                Puzzle(Books, "네 계절의 책", Solved(Clock),
                    "책장에 문양이 있는 책이 네 권 있다. 책상 위도 살펴보자.",
                    "일기에 적힌 계절의 순서대로 책을 당겨 보자.",
                    "눈꽃, 벚꽃, 단풍, 해바라기 순서로 당기면 된다."),
                Puzzle(WorkshopDoor, "잠긴 공방", FactId.ItemOwned(WorkshopKey),
                    "열쇠에 '공방'이라고 새겨져 있다. 서재에 문이 하나 더 있다.",
                    "서재 안쪽, 책장 왼쪽의 문을 살펴보자.",
                    "'공방'이라고 적힌 문을 누르면 열쇠로 열린다."),
                Puzzle(Gears, "태엽 새", Solved(WorkshopDoor),
                    "벽에 빈 축이 두 개 있는 톱니바퀴 판이 있다. 옆에 걸린 설계도도 보자.",
                    "새의 톱니는 태엽의 톱니보다 세 배 많아야 한다. 톱니가 서로 맞물리는지도 보자.",
                    "왼쪽 축에 작은 톱니, 오른쪽 축에 큰 톱니를 끼우면 된다."),
                Puzzle(Chimes, "비의 풍경", Solved(Gears),
                    "안뜰에 길이가 다른 풍경 네 개가 걸려 있다. 문양을 잘 보자.",
                    "태엽 새가 노래할 때 빛나는 문양의 순서대로 풍경을 울려 보자.",
                    "달, 별, 물방울, 잎, 달 순서로 울리면 된다."),
                Puzzle(Moon, "달빛 문자판", Solved(Chimes),
                    "분수에서 찾은 것과, 시계탑 창가의 빈 받침대가 눈에 띈다.",
                    "달빛에 비친 문양의 순서를 어디선가 본 적이 있다. 할아버지의 일기를 다시 보자.",
                    "렌즈를 받침대에 놓고, 겨울, 봄, 가을, 여름 순서로 숫자를 읽으면 1, 4, 9, 7이다."),
                Puzzle(Minute, "마지막 1분", Solved(Moon),
                    "열린 덮개 안에 네모난 축이 있다. 무엇을 꽂을 수 있을까?",
                    "서재의 비밀 칸에서 찾은 크랭크를 꽂아 보자.",
                    "크랭크를 꽂고 시계 방향으로 두 바퀴 돌리면 된다."),
                Puzzle(Exit, "열린 현관문", Solved(Minute),
                    "저택이 깨어났다. 처음 들어온 곳으로 돌아가 보자.",
                    "현관문이 열렸다. 아직 찾지 못한 그림 조각이 있다면 지금 둘러봐도 좋다.",
                    "현관홀의 열린 문으로 나가면 된다."),
            };
            map.stories = new List<StoryEntry>
            {
                Story("intro", null,
                    "(등 뒤에서 문이 철컥 잠긴다.)",
                    "엄마 부탁으로 할아버지의 유품을 챙기러 왔는데… 문이 열리지 않는다.",
                    "괘종시계가 11시 59분에 멈춰 있다. 먼저 살펴보자."),
                Story("footsteps", Solved(Clock), "(위층에서 또각또각 발소리가 들린다.)", "…누가 있는 걸까? 서재 문이 열렸다."),
                Story("key", FactId.ItemOwned(WorkshopKey), "열쇠에 '공방'이라고 새겨져 있다. 할아버지가 시계를 만들던 곳이다."),
                Story("workshop", Solved(WorkshopDoor), "기름 냄새가 난다. 할아버지는 여기서 무엇을 만들고 있었을까?"),
                Story("bird", Solved(Gears), "발소리의 주인은 태엽 인형이었다. 유령이 아니었구나.", "빗소리가 멎었다. 안뜰 문이 열렸다."),
                Story("fountain", Solved(Chimes), "분수가 열렸다. 안에서 무언가 반짝인다.", "(시계탑의 문이 열리는 소리가 난다.)"),
                Story("moonlight", FactId.ItemUsed(Lens), "눈꽃, 벚꽃, 단풍, 해바라기… 책장에서 본 문양이다."),
                Story("letter", FactId.ClueFound(Letter),
                    "'네가 오늘 안에는 돌아올게라고 했지. 그래서 나는 오늘이 끝나지 않게 모든 시계를 멈추었단다.'",
                    "'밤길이 무섭지 않게 등불을 켜 두고, 발소리가 들리게 인형도 걷게 했지.'",
                    "할아버지는 30년 동안 엄마를 기다렸던 거다."),
                Story("midnight", Solved(Minute), "(자정을 알리는 종소리가 울려 퍼진다.)", "등불이 하나씩 켜진다. 저택이 잠에서 깨어난다.", "현관문이 열리는 소리가 났다. 이제 집에 가자."),
            };
            map.zones = new List<ZoneEntry>
            {
                new ZoneEntry { id = "hall", title = "현관홀", entry = new Vector3(0f, 0f, 1.6f), yaw = 0f },
                new ZoneEntry { id = "study", title = "서재", entry = new Vector3(2f, 0f, 10f), yaw = -25f, requires = Solved(Clock) },
                new ZoneEntry { id = "workshop", title = "공방", entry = new Vector3(-2.9f, 0f, 17.1f), yaw = 45f, requires = Solved(WorkshopDoor) },
                new ZoneEntry { id = "courtyard", title = "안뜰", entry = new Vector3(2f, 0f, 23.6f), yaw = -10f, requires = Solved(Gears) },
                new ZoneEntry { id = "tower", title = "시계탑", entry = new Vector3(-1.8f, 0f, 36.1f), yaw = 20f, requires = Solved(Chimes) },
            };
            string[] all = System.Array.ConvertAll(Drawings, FactId.ItemOwned);
            map.endings = new List<EndingEntry>
            {
                new EndingEntry
                {
                    id = "mansion.true", title = "자정을 지나, 아침", requires = all,
                    lines = new[]
                    {
                        "엄마, 할아버지가 남긴 그림이 있어. 엄마가 일곱 살 때 그린 거야.",
                        "(다음 날 아침, 엄마가 30년 만에 현관에 들어선다.)",
                        "다녀왔습니다, 아빠.",
                    },
                    text = "완성된 그림이 다시 액자에 걸렸다.\n\n다음 날 아침, 엄마는 30년 만에 집으로 돌아왔다.\n태엽 새가 노래했고, 모든 시계가 같은 시각을 가리켰다.\n\n멈춰 있던 '오늘'은 그렇게 끝났다.",
                },
                new EndingEntry
                {
                    id = "mansion.basic", title = "11시 59분, 그다음",
                    lines = new[] { "(엄마에게 전화를 건다.)", "엄마… 할아버지, 기다리고 계셨어." },
                    text = "편지를 품에 안고 저택을 나섰다.\n등 뒤에서 시계들이 나란히 새 하루를 세고 있었다.\n\n전화기 너머의 엄마는 오래 말이 없었다.\n\n액자 속 그림은 아직 비어 있다. 서아의 그림 조각을 모두 찾아보자.",
                },
            };
            map.sounds = Sounds();
        }

        static PuzzleEntry Puzzle(string id, string title, string requires, params string[] hints) =>
            new PuzzleEntry { id = id, title = title, requires = requires == null ? new string[0] : new[] { requires }, hints = hints };

        static StoryEntry Story(string id, string requires, params string[] lines) =>
            new StoryEntry { id = "mansion." + id, requires = requires == null ? new string[0] : new[] { requires }, lines = lines };

        static List<SoundEntry> Sounds()
        {
            var list = new List<SoundEntry>();
            void Cue(string id, string clip, float volume = 1f, float gentle = 1f) => list.Add(new SoundEntry { id = id, clip = Clip("Sfx/" + clip), volume = volume, gentle = gentle });
            void Fact(string fact, string clip, float volume = 1f, float delay = 0f, float gentle = 1f) =>
                list.Add(new SoundEntry { fact = fact, clip = Clip("Sfx/" + clip), volume = volume, delay = delay, gentle = gentle });
            foreach (string n in new[] { "do", "re", "mi", "sol" }) { Cue("bird." + n, "bird_" + n, 0.8f); Cue("chime." + n, "chime_" + n, 0.9f); }
            Cue("book.pull", "book"); Cue("book.back", "book_back");
            Cue("gear.in", "gear_in"); Cue("gear.out", "gear_out"); Cue("gear.clash", "gear_clash", 0.8f);
            Cue("dial.tick", "tick"); Cue("lever.stuck", "lever");
            Cue("crank.insert", "crank_in"); Cue("crank.click", "crank", 0.8f);
            Cue("doll.step", "step", 0.35f, 0.5f);
            Cue("ending.mansion.true", "shimmer", 0.7f); Cue("ending.mansion.basic", "shimmer", 0.5f);

            Fact(FactId.StoryDone("mansion.intro"), "thunder", 0.8f, 1.5f, 0.2f);
            Fact(Solved(Clock), "unlock"); Fact(Solved(Clock), "creak", 0.8f, 0.6f, 0.6f); Fact(Solved(Clock), "footsteps", 0.9f, 2.2f, 0.4f);
            Fact(Solved(Books), "panel");
            Fact(Solved(WorkshopDoor), "unlock"); Fact(Solved(WorkshopDoor), "creak", 0.8f, 0.5f, 0.6f);
            Fact(Solved(Gears), "gear_train", 0.9f, 0.3f); Fact(Solved(Gears), "creak", 0.6f, 2.4f, 0.6f);
            Fact(Solved(Chimes), "fountain", 0.9f, 0.8f); Fact(Solved(Chimes), "creak", 0.5f, 3.2f, 0.6f);
            Fact(FactId.ItemUsed(Lens), "lens"); Fact(FactId.ItemUsed(Lens), "shimmer", 0.8f, 0.5f);
            Fact(Solved(Moon), "lever"); Fact(Solved(Moon), "cover", 1f, 0.3f);
            Fact(Solved(Minute), "bells", 0.9f, 0.5f); Fact(Solved(Minute), "front_door", 0.8f, 5f);
            foreach (string id in new[] { MinuteHand, WorkshopKey, Crank, Lens }) Fact(FactId.ItemOwned(id), "pickup", 0.8f);
            foreach (string id in Drawings) Fact(FactId.ItemOwned(id), "pickup", 0.6f);
            return list;
        }
    }
}
