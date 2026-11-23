using System.Collections.Generic;
using BlindDelivery.Core.Balance;
using BlindDelivery.Core.Items;
using BlindDelivery.Core.Levels;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    /// <summary>The level validator's pure rules stay testable without a scene or the Editor.</summary>
    public sealed class LevelValidationTests
    {
        static LevelConfig Valid()
        {
            return new LevelConfig
            {
                Id = "Tutorial01",
                StartingPoints = 200,
                CrateTarget = LevelValidation.CrateTarget,
                PrepCountdownSeconds = 5,
                DeliverymanSpeed = 2.5f,
                Tools = new[]
                {
                    new ItemDefinitionData { Type = ItemType.JumpPad, Usage = ItemUsage.Guidance, MoveCost = 10, CooldownSeconds = 2f },
                    new ItemDefinitionData { Type = ItemType.Cardbox, Usage = ItemUsage.Guidance, MoveCost = 15, CooldownSeconds = 3f },
                },
            };
        }

        static bool Has(List<LevelIssue> issues, string code)
        {
            foreach (LevelIssue issue in issues)
            {
                if (issue.Code == code) return true;
            }

            return false;
        }

        [Test]
        public void ValidLevel_HasNoIssues()
        {
            List<LevelIssue> issues = LevelValidation.Validate(Valid());

            Assert.That(issues, Is.Empty);
            Assert.That(LevelValidation.Count(issues, LevelIssueSeverity.Error), Is.Zero);
        }

        [Test]
        public void NullLevel_IsAnError()
        {
            List<LevelIssue> issues = LevelValidation.Validate(null);

            Assert.That(issues.Count, Is.EqualTo(1));
            Assert.That(issues[0].Code, Is.EqualTo("Level.Missing"));
        }

        [Test]
        public void InvalidScalars_AreReported()
        {
            LevelConfig level = Valid();
            level.Id = "  ";
            level.StartingPoints = 0;
            level.CrateTarget = 4;
            level.PrepCountdownSeconds = -1;
            level.DeliverymanSpeed = 4f;

            List<LevelIssue> issues = LevelValidation.Validate(level);

            Assert.That(Has(issues, "Level.Id"), Is.True);
            Assert.That(Has(issues, "Level.Points"), Is.True);
            Assert.That(Has(issues, "Level.Crates"), Is.True);
            Assert.That(Has(issues, "Level.Prep"), Is.True);
            Assert.That(Has(issues, "Level.Speed"), Is.True);
        }

        [Test]
        public void SpeedBelowRange_IsAnError()
        {
            LevelConfig level = Valid();
            level.DeliverymanSpeed = 1.4f;

            Assert.That(Has(LevelValidation.Validate(level), "Level.Speed"), Is.True);
        }

        [Test]
        public void LevelWithoutTools_IsAnError()
        {
            LevelConfig level = Valid();
            level.Tools = new ItemDefinitionData[0];

            List<LevelIssue> issues = LevelValidation.Validate(level);

            Assert.That(Has(issues, "Level.Tools"), Is.True);
            Assert.That(LevelValidation.Count(issues, LevelIssueSeverity.Error), Is.EqualTo(1));
        }

        [Test]
        public void DuplicateToolsAndLevelFixtures_AreReportedWithoutRejectingFixtures()
        {
            LevelConfig level = Valid();
            level.Tools = new[]
            {
                new ItemDefinitionData { Type = ItemType.JumpPad, Usage = ItemUsage.Guidance, MoveCost = 10, CooldownSeconds = 2f },
                new ItemDefinitionData { Type = ItemType.JumpPad, Usage = ItemUsage.Guidance, MoveCost = 10, CooldownSeconds = 2f },
                new ItemDefinitionData { Type = ItemType.Spikes, Usage = ItemUsage.LevelObject, MoveCost = 0, CooldownSeconds = 0f },
                null,
            };

            List<LevelIssue> issues = LevelValidation.Validate(level);

            Assert.That(Has(issues, "Tool.Duplicate"), Is.True);
            Assert.That(Has(issues, "Tool.Usage"), Is.False,
                "LevelData merges design-time fixtures into Tools; they are not misplaced player tools.");
            Assert.That(Has(issues, "Tool.Empty"), Is.True);
        }

        [Test]
        public void NegativeToolTuning_IsAnError()
        {
            LevelConfig level = Valid();
            level.Tools = new[]
            {
                new ItemDefinitionData { Type = ItemType.Ramp, Usage = ItemUsage.Guidance, MoveCost = -1, CooldownSeconds = -2f },
            };

            List<LevelIssue> issues = LevelValidation.Validate(level);

            Assert.That(Has(issues, "Tool.Cost"), Is.True);
            Assert.That(Has(issues, "Tool.Cooldown"), Is.True);
        }
    }
}
