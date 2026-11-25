using BlindDelivery.Core.Run;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    public sealed class RunContextTests
    {
        static RunContext Started(float prep = 2f)
        {
            var run = new RunContext();
            run.Begin(new RunConfig(speed: 2f, prepSeconds: prep, safeFallHeightCells: 3, baseCrateCount: 3));
            return run;
        }

        [Test]
        public void Begin_BuildsSnapshotFromResolvedConfig()
        {
            RunSnapshot snapshot = Started().Snapshot;

            Assert.That(snapshot.Phase, Is.EqualTo(RunPhase.Preparing));
            Assert.That(snapshot.Speed, Is.EqualTo(2f));
            Assert.That(snapshot.CrateCount, Is.EqualTo(3));
            Assert.That(snapshot.PrepDuration, Is.EqualTo(2f));
        }

        [Test]
        public void AdvanceClock_CapsCatchUpAndReturnsWholeSteps()
        {
            RunContext run = Started();

            Assert.That(run.AdvanceClock(0.12f, 0.05f, 0.1f), Is.EqualTo(2));
            Assert.That(run.AdvanceClock(0.03f, 0.05f, 0.1f), Is.Zero);
        }

        [Test]
        public void StartStep_CountsDownPrepThenStartsTheRunTimer()
        {
            RunContext run = Started(prep: 0.1f);

            run.StartStep(0.05f);
            Assert.That(run.Snapshot.IsPreparing, Is.True);
            Assert.That(run.Snapshot.ElapsedSeconds, Is.Zero);

            run.StartStep(0.05f);
            Assert.That(run.Snapshot.Phase, Is.EqualTo(RunPhase.Running));
            Assert.That(run.Snapshot.PrepRemaining, Is.Zero);
            Assert.That(run.Snapshot.ElapsedSeconds, Is.Zero);

            run.StartStep(0.25f);
            Assert.That(run.Snapshot.ElapsedSeconds, Is.EqualTo(0.25f).Within(0.0001f));
        }

        [Test]
        public void ApplyFall_UsesTheSafeHeightAndCushionRule()
        {
            RunContext run = Started(prep: 0f);

            Assert.That(run.ApplyFall(2.9f, false), Is.False);
            Assert.That(run.ApplyFall(3f, false), Is.True);
            Assert.That(run.ApplyFall(4f, true), Is.False);
            Assert.That(run.Snapshot.CrateCount, Is.EqualTo(2));
        }

        [Test]
        public void EndRun_IsOnceOnlyAndStopsTheTimer()
        {
            RunContext run = Started(prep: 0f);
            run.StartStep(0.5f);
            run.EndRun(delivered: true);
            float atEnd = run.Snapshot.ElapsedSeconds;

            run.EndRun(delivered: false);

            Assert.That(run.Snapshot.Phase, Is.EqualTo(RunPhase.Delivered));
            Assert.That(run.Snapshot.ElapsedSeconds, Is.EqualTo(atEnd));
        }
    }
}
