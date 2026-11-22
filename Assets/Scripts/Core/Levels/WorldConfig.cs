using System.Collections.Generic;

namespace BlindDelivery.Core.Levels
{
    /// <summary>Pure world grouping: ordered level ids and the star total needed to enter it.</summary>
    public sealed class WorldConfig
    {
        readonly List<string> levelIds;

        public WorldConfig(string id, string displayName, string newMechanics, int requiredStars,
            IEnumerable<string> levels)
        {
            Id = id;
            DisplayName = displayName;
            NewMechanics = newMechanics;
            RequiredStars = requiredStars;
            levelIds = new List<string>(levels ?? System.Array.Empty<string>());
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string NewMechanics { get; }
        public int RequiredStars { get; }
        public IReadOnlyList<string> LevelIds => levelIds;
    }
}
