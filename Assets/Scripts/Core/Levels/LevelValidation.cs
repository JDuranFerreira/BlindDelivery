using System.Collections.Generic;
using BlindDelivery.Core.Balance;
using BlindDelivery.Core.Items;

namespace BlindDelivery.Core.Levels
{
    public enum LevelIssueSeverity
    {
        Error,
        Warning,
    }

    /// <summary>One authoring problem found in a level's data (Tech Plan §4.10 validator).</summary>
    public sealed class LevelIssue
    {
        public LevelIssueSeverity Severity { get; }
        public string Code { get; }
        public string Message { get; }

        public LevelIssue(LevelIssueSeverity severity, string code, string message)
        {
            Severity = severity;
            Code = code;
            Message = message;
        }

        public override string ToString() => Severity + " " + Code + ": " + Message;
    }

    /// <summary>
    /// Pure checks over a <see cref="LevelConfig"/>. No Unity API and no scene access, so the
    /// rules are EditMode-testable and the editor command can reuse them on every authored level.
    /// These are data-integrity checks; proving a level is solvable needs a simulation run.
    /// </summary>
    public static class LevelValidation
    {
        /// <summary>GDD §3: configurable walking speed is between 1.5 and 3.5 m/s.</summary>
        public const float MinSpeed = 1.5f;
        public const float MaxSpeed = 3.5f;

        /// <summary>GDD §5/§6: every level targets exactly three crates.</summary>
        public const int CrateTarget = 3;

        public static List<LevelIssue> Validate(LevelConfig level)
        {
            var issues = new List<LevelIssue>();
            if (level == null)
            {
                issues.Add(new LevelIssue(LevelIssueSeverity.Error, "Level.Missing", "No level config to validate."));
                return issues;
            }

            if (string.IsNullOrWhiteSpace(level.Id))
            {
                issues.Add(new LevelIssue(LevelIssueSeverity.Error, "Level.Id", "Level id is empty; results and progression need a stable id."));
            }

            if (level.StartingPoints <= 0)
            {
                issues.Add(new LevelIssue(LevelIssueSeverity.Error, "Level.Points", "Point pool must be positive; it is the efficiency score for this level."));
            }

            if (level.CrateTarget != CrateTarget)
            {
                issues.Add(new LevelIssue(LevelIssueSeverity.Error, "Level.Crates",
                    "Crate target is " + level.CrateTarget + "; the design fixes it at " + CrateTarget + "."));
            }

            if (level.PrepCountdownSeconds < 0f || float.IsNaN(level.PrepCountdownSeconds))
            {
                issues.Add(new LevelIssue(LevelIssueSeverity.Error, "Level.Prep", "Prep countdown cannot be negative."));
            }

            if (float.IsNaN(level.DeliverymanSpeed) ||
                level.DeliverymanSpeed < MinSpeed || level.DeliverymanSpeed > MaxSpeed)
            {
                issues.Add(new LevelIssue(LevelIssueSeverity.Error, "Level.Speed",
                    "Deliveryman speed " + level.DeliverymanSpeed + " is outside the " + MinSpeed + "-" + MaxSpeed + " m/s range."));
            }

            if (level.Tools == null || level.Tools.Count == 0)
            {
                issues.Add(new LevelIssue(LevelIssueSeverity.Error, "Level.Tools", "Level grants no tools, so the player cannot build a route."));
                return issues;
            }

            var seen = new HashSet<ItemType>();
            for (int i = 0; i < level.Tools.Count; i++)
            {
                ItemDefinitionData tool = level.Tools[i];
                if (tool == null)
                {
                    issues.Add(new LevelIssue(LevelIssueSeverity.Error, "Tool.Empty",
                        "Tool slot " + (i + 1) + " is empty."));
                    continue;
                }

                if (tool.Usage != ItemUsage.Guidance)
                {
                    issues.Add(new LevelIssue(LevelIssueSeverity.Error, "Tool.Usage",
                        "Tool '" + tool.Type + "' is not a Guidance Object; it would be hidden from the HUD."));
                }

                if (!seen.Add(tool.Type))
                {
                    issues.Add(new LevelIssue(LevelIssueSeverity.Error, "Tool.Duplicate",
                        "Tool '" + tool.Type + "' is granted more than once."));
                }

                if (tool.MoveCost < 0)
                {
                    issues.Add(new LevelIssue(LevelIssueSeverity.Error, "Tool.Cost",
                        "Tool '" + tool.Type + "' has a negative move cost."));
                }

                if (tool.CooldownSeconds < 0f || float.IsNaN(tool.CooldownSeconds))
                {
                    issues.Add(new LevelIssue(LevelIssueSeverity.Error, "Tool.Cooldown",
                        "Tool '" + tool.Type + "' has a negative cooldown."));
                }
            }

            return issues;
        }

        public static int Count(IReadOnlyList<LevelIssue> issues, LevelIssueSeverity severity)
        {
            int count = 0;
            for (int i = 0; i < issues.Count; i++)
            {
                if (issues[i].Severity == severity) count++;
            }

            return count;
        }
    }
}
