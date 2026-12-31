using System;
using EscapeRoom.Content;
using EscapeRoom.Core;

namespace EscapeRoom.Gameplay
{
    /// <summary>조건이 갖춰진 이야기를 한 번씩만 들려준다.</summary>
    public sealed class StoryDirector : IDisposable
    {
        readonly MapDefinition map;
        readonly GameContext game;

        public StoryDirector(MapDefinition map, GameContext game)
        {
            this.map = map;
            this.game = game;
            game.Facts.Added += OnFact;
        }

        public void Dispose() => game.Facts.Added -= OnFact;

        void OnFact(string _) => Evaluate();

        public void Evaluate()
        {
            foreach (StoryEntry s in map.stories)
            {
                string done = FactId.StoryDone(s.id);
                if (game.Facts.Has(done) || !game.Facts.HasAll(s.requires)) continue;
                foreach (string line in s.lines) game.Narrate(line);
                game.Facts.Set(done); // 중첩 호출이 일어나도 이미 끝난 이야기는 건너뛴다.
                game.RequestSave();
            }
        }
    }
}
