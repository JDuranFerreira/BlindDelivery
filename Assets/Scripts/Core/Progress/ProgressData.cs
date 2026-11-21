using System;
using System.Collections.Generic;

namespace BlindDelivery.Core.Progress
{
    /// <summary>
    /// Durable meta-progress: credits, purchased tiers and which levels have paid out. Plain data
    /// so JsonUtility can serialize it under ISaveService; all decisions live in ProgressRules.
    /// </summary>
    [Serializable]
    public sealed class ProgressData
    {
        public int credits;
        public int[] upgradeLevels = new int[9];
        public List<string> completedLevels = new List<string>();

        /// <summary>Repairs saves written before a new upgrade kind was added.</summary>
        public void EnsureShape()
        {
            if (upgradeLevels == null) upgradeLevels = new int[9];
            if (upgradeLevels.Length < 9)
            {
                int[] resized = new int[9];
                Array.Copy(upgradeLevels, resized, upgradeLevels.Length);
                upgradeLevels = resized;
            }
            if (completedLevels == null) completedLevels = new List<string>();
        }
    }
}
