namespace BlindDelivery.Core.Levels
{
    /// <summary>
    /// The hand-authored tutorial order (GDD §6, levels 1-5). Kept in Core as plain strings so the
    /// result screen can offer "next level" without a scene reference or a designer-editable list.
    /// </summary>
    public static class TutorialRoute
    {
        public static readonly string[] LevelIds =
        {
            "Tutorial01", "Tutorial02", "Tutorial03", "Tutorial04", "Tutorial05",
        };

        /// <summary>The next level id, or null when this is the last tutorial level.</summary>
        public static string Next(string levelId)
        {
            if (string.IsNullOrEmpty(levelId)) return null;
            for (int i = 0; i < LevelIds.Length - 1; i++)
            {
                if (LevelIds[i] == levelId) return LevelIds[i + 1];
            }
            return null;
        }
    }
}
