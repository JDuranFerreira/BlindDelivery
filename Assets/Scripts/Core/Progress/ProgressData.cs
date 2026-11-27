using System;
using System.Collections.Generic;
using BlindDelivery.Core.Balance;

namespace BlindDelivery.Core.Progress
{
    /// <summary>
    /// Durable meta-progress: credits, purchased tiers and which levels have paid out. Plain data
    /// so JsonUtility can serialize it under ISaveService; all decisions live in ProgressRules.
    /// </summary>
    [Serializable]
    public sealed class ProgressData
    {
        public static readonly int ToolTypeCount = Enum.GetValues(typeof(ItemType)).Length;

        public int credits;
        public int[] upgradeLevels = new int[9];
        public List<string> completedLevels = new List<string>();

        /// <summary>Extra instances assigned per tool type; indexed by (int)ItemType.</summary>
        public int[] itemExtras = new int[ToolTypeCount];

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
            if (itemExtras == null) itemExtras = new int[ToolTypeCount];
            if (itemExtras.Length < ToolTypeCount)
            {
                int[] resized = new int[ToolTypeCount];
                Array.Copy(itemExtras, resized, itemExtras.Length);
                itemExtras = resized;
            }
        }
    }
}
