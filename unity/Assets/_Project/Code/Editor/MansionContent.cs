using System.Collections.Generic;
using EscapeRoom.Content;

namespace EscapeRoom.Editor
{
    /// <summary>맵 1의 글. docs/scenarios/01-mansion-1159.md의 P1~P2에 해당한다.</summary>
    static class MansionContent
    {
        public const string MinuteHand = "mansion.minute_hand", Crank = "mansion.crank", WorkshopKey = "mansion.workshop_key";
        public const string Clock = "mansion.p1_clock", Books = "mansion.p2_books";
        public const string Photo = "mansion.photo", Diary = "mansion.diary";
        public const int ClockAnswer = 3 * 60 + 40;

        public static void Fill(MapDefinition map)
        {
            map.id = "mansion";
            map.title = "11시 59분의 저택";
            map.summary = "내일이면 팔리는 외할아버지의 저택.\n모든 시계가 자정 1분 전에 멈춰 있다.";
            map.spookiness = 2;
            map.endFact = "story.mansion.stage_end.done";
            map.themeFact = "puzzle." + Clock + ".solved";
            map.endTitle = "1단계 완료";
            map.endText = "공방 열쇠와 낡은 크랭크를 찾았다.\n할아버지는 왜 시계를 멈췄을까?\n\n다음 이야기는 제작 중입니다.";
            map.items = new List<ItemEntry>
            {
                new ItemEntry { id = MinuteHand, title = "분침", description = "길고 가느다란 시곗바늘. 어딘가에서 빠진 것 같다." },
                new ItemEntry { id = WorkshopKey, title = "공방 열쇠", description = "'공방'이라고 새겨진 열쇠." },
                new ItemEntry { id = Crank, title = "크랭크", description = "커다란 장치를 돌리는 손잡이. 잘 보관해 두자." },
            };
            map.clues = new List<ClueEntry>
            {
                new ClueEntry { id = Photo, title = "가족사진", text = "사진 속 괘종시계의 짧은 바늘은 3과 4 사이, 긴 바늘은 8을 가리킨다." },
                new ClueEntry { id = Diary, title = "할아버지의 일기", text = "서아는 겨울에 태어나, 봄에 첫걸음을 떼고, 가을에 첫 시계를 고쳤고, 여름에 떠났다." },
            };
            map.puzzles = new List<PuzzleEntry>
            {
                new PuzzleEntry
                {
                    id = Clock, title = "분침 없는 괘종시계",
                    hints = new[]
                    {
                        "괘종시계에 긴 바늘이 없다. 현관 근처를 둘러보자.",
                        "우산꽂이의 분침을 끼우고, 벽에 걸린 가족사진 속 시계와 비교해 보자.",
                        "시계를 3시 40분에 맞추면 된다.",
                    },
                },
                new PuzzleEntry
                {
                    id = Books, title = "네 계절의 책", requires = new[] { "puzzle." + Clock + ".solved" },
                    hints = new[]
                    {
                        "책장에 문양이 있는 책이 네 권 있다. 책상 위도 살펴보자.",
                        "일기에 적힌 계절의 순서대로 책을 당겨 보자.",
                        "눈꽃, 벚꽃, 단풍, 해바라기 순서로 당기면 된다.",
                    },
                },
            };
            map.stories = new List<StoryEntry>
            {
                new StoryEntry
                {
                    id = "mansion.intro",
                    lines = new[]
                    {
                        "(등 뒤에서 문이 철컥 잠긴다.)",
                        "엄마 부탁으로 할아버지의 유품을 챙기러 왔는데… 문이 열리지 않는다.",
                        "괘종시계가 11시 59분에 멈춰 있다. 먼저 살펴보자.",
                    },
                },
                new StoryEntry
                {
                    id = "mansion.footsteps", requires = new[] { "puzzle." + Clock + ".solved" },
                    lines = new[] { "(위층에서 또각또각 발소리가 들린다.)", "…누가 있는 걸까? 서재 문이 열렸다." },
                },
                new StoryEntry
                {
                    id = "mansion.stage_end",
                    requires = new[] { "item." + Crank + ".owned", "item." + WorkshopKey + ".owned" },
                    lines = new[] { "열쇠에 '공방'이라고 새겨져 있다. 할아버지가 시계를 만들던 곳이다." },
                },
            };
        }
    }
}
