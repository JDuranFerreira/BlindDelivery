using System;
using BlindDelivery.Core.Crates;
using BlindDelivery.Core.Scoring;

namespace BlindDelivery.Core.Run
{
    public enum RunPhase
    {
        Preparing,
        Running,
        Delivered,
        Failed,
    }

    /// <summary>Immutable view of the run every consumer can read without touching the scene.</summary>
    public readonly struct RunSnapshot
    {
        public RunPhase Phase { get; }
        public float Speed { get; }
        public float PrepRemaining { get; }
        public float PrepDuration { get; }
        public float ElapsedSeconds { get; }
        public int CrateCount { get; }
        public int SafeFallHeightCells { get; }

        public RunSnapshot(RunPhase phase, float speed, float prepRemaining, float prepDuration,
            float elapsedSeconds, int crateCount, int safeFallHeightCells)
        {
            Phase = phase;
            Speed = speed;
            PrepRemaining = prepRemaining;
            PrepDuration = prepDuration;
            ElapsedSeconds = elapsedSeconds;
            CrateCount = crateCount;
            SafeFallHeightCells = safeFallHeightCells;
        }

        public bool IsPreparing => Phase == RunPhase.Preparing;
        public bool HasEnded => Phase == RunPhase.Delivered || Phase == RunPhase.Failed;
    }

    /// <summary>Resolved, per-level rules for one run. No Unity types.</summary>
    public sealed class RunConfig
    {
        public float Speed { get; }
        public float PrepSeconds { get; }
        public int SafeFallHeightCells { get; }
        public int BaseCrateCount { get; }

        public RunConfig(float speed, float prepSeconds, int safeFallHeightCells, int baseCrateCount)
        {
            if (speed <= 0f) throw new ArgumentOutOfRangeException(nameof(speed));
            if (prepSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(prepSeconds));
            if (safeFallHeightCells < 0) throw new ArgumentOutOfRangeException(nameof(safeFallHeightCells));
            if (baseCrateCount < 0) throw new ArgumentOutOfRangeException(nameof(baseCrateCount));

            Speed = speed;
            PrepSeconds = prepSeconds;
            SafeFallHeightCells = safeFallHeightCells;
            BaseCrateCount = baseCrateCount;
        }
    }

    /// <summary>
    /// The run module: owns the fixed-step clock, prep countdown, run timer, crate stack and
    /// outcome. Callers get one immutable snapshot; only the adapter changes the phase.
    /// </summary>
    public sealed class RunContext
    {
        readonly RunTimer timer = new RunTimer();
        readonly CrateStack crates = new CrateStack(0);

        RunConfig config;
        float accumulator;
        float prepRemaining;
        RunPhase phase = RunPhase.Preparing;
        bool timerStarted;

        public CrateStack Crates => crates;
        public RunSnapshot Snapshot => new RunSnapshot(
            phase, config == null ? 0f : config.Speed, prepRemaining,
            config == null ? 0f : config.PrepSeconds, timer.ElapsedSeconds,
            crates.Count, config == null ? 0 : config.SafeFallHeightCells);

        public void Begin(RunConfig runConfig)
        {
            config = runConfig ?? throw new ArgumentNullException(nameof(runConfig));
            accumulator = 0f;
            prepRemaining = runConfig.PrepSeconds;
            phase = RunPhase.Preparing;
            timerStarted = false;
            timer.Stop();
            crates.Reset(runConfig.BaseCrateCount);
        }

        /// <summary>Returns how many fixed steps this frame owes, capped to avoid catch-up spirals.</summary>
        public int AdvanceClock(float frameDeltaTime, float fixedStep, float maxCatchUp)
        {
            if (fixedStep <= 0f) throw new ArgumentOutOfRangeException(nameof(fixedStep));
            accumulator += Math.Max(0f, Math.Min(frameDeltaTime, maxCatchUp));
            int steps = (int)(accumulator / fixedStep);
            accumulator -= steps * fixedStep;
            return steps;
        }

        /// <summary>Advances prep and the timer at the start of one fixed step.</summary>
        public void StartStep(float deltaTime)
        {
            if (phase == RunPhase.Preparing)
            {
                prepRemaining = Math.Max(0f, prepRemaining - deltaTime);
                if (prepRemaining <= 0f && !timerStarted)
                {
                    timer.Start();
                    timerStarted = true;
                    phase = RunPhase.Running;
                }
                // The step that ends prep freezes the courier and does not count towards the timer.
                return;
            }

            if (phase == RunPhase.Running && !timerStarted)
            {
                timer.Start();
                timerStarted = true;
            }

            if (phase == RunPhase.Running) timer.Step(deltaTime);
        }

        /// <summary>One crate-loss rule, shared by landings, hazards and falls into the void.</summary>
        public bool ApplyFall(float fallCells, bool cushioned)
            => !HasEnded && crates.ApplyFall(fallCells, config.SafeFallHeightCells, cushioned);

        public void EndRun(bool delivered)
        {
            if (HasEnded) return;
            phase = delivered ? RunPhase.Delivered : RunPhase.Failed;
            timer.Stop();
        }

        bool HasEnded => phase == RunPhase.Delivered || phase == RunPhase.Failed;
    }
}
