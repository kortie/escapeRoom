namespace EscapeRoom.Content
{
    /// <summary>맵과 상관없이 나오는 말. 음성을 만들 때 모두 포함한다.</summary>
    public static class CommonLines
    {
        public const string OutOfReach = "여기서는 닿지 않는다.";
        public const string ComeCloser = "조금 더 가까이 가 보자.";
        public const string PickPlaceFirst = "쓸 곳을 먼저 가까이서 살펴보자.";
        public const string WrongItem = "여기에는 맞지 않는다.";
        public const string NoHint = "지금은 자유롭게 둘러보자.";

        public static readonly string[] All = { OutOfReach, ComeCloser, PickPlaceFirst, WrongItem, NoHint };
    }
}
