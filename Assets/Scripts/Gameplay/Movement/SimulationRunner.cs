using System;
using BlindDelivery.Core.Audio;
using BlindDelivery.Core.Balance;
using BlindDelivery.Core.Crates;
using BlindDelivery.Core.Levels;
using BlindDelivery.Core.Movement;
using BlindDelivery.Core.Run;
using BlindDelivery.Core.Scoring;
using BlindDelivery.Gameplay.Balance;
using BlindDelivery.Gameplay.Crates;
using BlindDelivery.Gameplay.Items;
using BlindDelivery.Gameplay.Levels;
using BlindDelivery.Gameplay.UI;
using Unity.U2D.Physics;
using UnityEngine;

namespace BlindDelivery.Gameplay.Movement
{
    /// <summary>
    /// Owns simulation time. Every fixed step it scans, ticks the pure movement state machine,
    /// then advances the 2D Physics Core world manually. Systems are added as separate steps
    /// later (cooldowns, wind, hazards, delivery events) without changing the state machine.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class SimulationRunner : MonoBehaviour, ISceneServiceConsumer
    {
        [SerializeField] GameBalanceAsset balance;
        [SerializeField] Level level;
        [SerializeField] CoreMotor deliverymanMotor;
        [SerializeField] ProbeMovementSensor sensor;
        [SerializeField] RectLevelGeometry geometry;
        [SerializeField] ItemInteractionSystem interactions;
        [SerializeField] ItemPlacementController itemController;
        [SerializeField, Min(0.1f)] float maxCatchUpSeconds = 0.25f;
        [SerializeField, Min(0.05f)] float deliveryRadius = 1.5f;
        [SerializeField, Min(0f)] float fallOutMargin = 1f;

        DeliverymanStateMachine machine;
        PhysicsWorld world;
        PhysicsWorld.SimulationType previousSimulationType;
        float fixedStep;
        bool worldReady;
        RunContext run;
        SceneServiceBundle services;

        public void Configure(SceneServiceBundle bundle)
        {
            services = bundle;
            if (run != null) services?.Runs.Set(run);
        }

        /// <summary>Raised once when the courier reaches point B with at least one crate.</summary>
        public event Action RunDelivered;

        /// <summary>Raised once when the last crate is lost.</summary>
        public event Action RunFailed;

        /// <summary>Raised when a crate is actually lost, with the courier's position.</summary>
        public event Action<Vector2> CrateLost;

        /// <summary>Raised each active fixed step before the movement state machine ticks.</summary>
        public event Action<float> Stepped;

        /// <summary>Raised at each whole-second prep tick and once when the countdown ends.</summary>
        public event Action<PrepCue> PrepCued;

        public DeliverymanStateMachine Machine => machine;

        /// <summary>The run module; consumers read its snapshot instead of polling this adapter.</summary>
        public RunContext Context => run;

        public bool IsPreparing => run != null && run.Snapshot.IsPreparing;

        public float PrepRemaining => run != null ? run.Snapshot.PrepRemaining : 0f;

        public float PrepDuration => run != null ? run.Snapshot.PrepDuration : 0f;

        /// <summary>Elapsed gameplay time, shown on the result screen (GDD §5).</summary>
        public float RunSeconds => run != null ? run.Snapshot.ElapsedSeconds : 0f;

        /// <summary>Walking speed from this level's data (or GameBalance on legacy scenes).</summary>
        public float LevelSpeed => run != null ? run.Snapshot.Speed : 0f;

        /// <summary>Crate state for this run; item interactions consume it on unsafe landings.</summary>
        public CrateStack Crates => run != null ? run.Crates : null;

        /// <summary>Hazard rule (GDD §4): lose one crate without waiting for a landing.</summary>
        public void LoseCrateFromHazard()
        {
            if (run != null && !run.Snapshot.HasEnded)
                OnFallLanded(run.Snapshot.SafeFallHeightCells + 1f);
        }

        /// <summary>Hazard rule (GDD §4): a lethal object ends the run immediately.</summary>
        public void FailRun() => EndRun(delivered: false);

        /// <summary>Headless entry point for the level validator; equivalent to the normal OnEnable init.</summary>
        public bool InitializeForValidation() => worldReady || TryInitialize();

        /// <summary>Advances one fixed step without waiting for Update (validator only).</summary>
        public void StepForValidation(float deltaTime)
        {
            if (worldReady) Step(deltaTime);
        }

        void OnEnable()
        {
            TryInitialize();
        }

        /// <summary>
        /// The Deliveryman is spawned by Level.Awake, so the motor may not exist on the runner's
        /// first OnEnable. Retrying keeps the runner independent of Awake ordering.
        /// </summary>
        bool TryInitialize()
        {
            if (balance == null) balance = FindAnyObjectByType<GameBalanceAsset>();
            if (level == null) level = FindAnyObjectByType<Level>();
            if (deliverymanMotor == null) deliverymanMotor = FindAnyObjectByType<CoreMotor>();
            if (sensor == null) sensor = FindAnyObjectByType<ProbeMovementSensor>();
            if (geometry == null) geometry = FindAnyObjectByType<RectLevelGeometry>();
            if (balance == null || level == null || deliverymanMotor == null || sensor == null || geometry == null)
            {
                return false;
            }

            GameBalance data = balance.ToGameBalance();
            LevelConfig levelConfig = level != null && level.Data != null ? level.Data.ToLevelConfig() : null;
            float speed = levelConfig != null ? levelConfig.DeliverymanSpeed : data.DeliverymanSpeed;
            fixedStep = data.FixedStepSeconds;
            // Legacy scenes without LevelData keep the old immediate-walk behaviour.
            float prepSeconds = levelConfig != null ? levelConfig.PrepCountdownSeconds : 0f;
            int crateCount = data.BaseCrateCount;
            if (BlindDelivery.Gameplay.AppBootstrap.Instance != null &&
                BlindDelivery.Gameplay.AppBootstrap.Instance.Services.TryGet<BlindDelivery.Core.Upgrades.IUpgradeService>(out var upgrades))
            {
                int boxLevel = upgrades.Level(BlindDelivery.Core.Upgrades.UpgradeKind.BoxCapacity);
                if (boxLevel == 1) crateCount = Mathf.Min(data.MaxCrateCount, 4);
                else if (boxLevel >= 2) crateCount = data.MaxCrateCount;
            }

            run = new RunContext();
            run.Begin(new RunConfig(speed, prepSeconds, data.SafeFallHeightCells, crateCount));
            services?.Runs.Set(run);
            geometry.Rebuild();
            machine = new DeliverymanStateMachine(deliverymanMotor, speed);
            machine.FallLanded += OnFallLanded;
            deliverymanMotor.GetComponent<DeliverymanView>()?.Configure(machine);
            deliverymanMotor.GetComponentInChildren<CarriedCrateStack>()?.ConfigureFacing(machine);

            if (interactions == null) interactions = FindAnyObjectByType<ItemInteractionSystem>();
            if (itemController == null) itemController = FindAnyObjectByType<ItemPlacementController>();
            interactions?.Initialize(data, this);

            world = PhysicsWorld.defaultWorld;
            previousSimulationType = world.simulationType;
            world.simulationType = PhysicsWorld.SimulationType.Script;
            world.gravity = new Vector2(0f, -data.Gravity);
            worldReady = true;
            return true;
        }

        void Update()
        {
            if (!worldReady && !TryInitialize()) return;
            int steps = run.AdvanceClock(Time.deltaTime, fixedStep, maxCatchUpSeconds);
            for (int i = 0; i < steps; i++) Step(fixedStep);
        }

        void Step(float deltaTime)
        {
            // Tech Plan §4.1: cooldowns tick first, on the same deterministic fixed step.
            itemController?.TickCooldowns(deltaTime);

            deliverymanMotor.ReadPosition(out float x, out float y);

            if (!run.Snapshot.HasEnded && !run.Snapshot.IsPreparing &&
                CrateFallRules.IsOutOfWorld(y, geometry.LevelBounds.min.y, fallOutMargin))
            {
                // GDD §3: any fall past the safe height loses a crate — including a fall into the
                // void, where the state machine never raises FallLanded. A forced over-limit value
                // reuses the same crate-loss rule and event as an ordinary landing.
                OnFallLanded(run.Snapshot.SafeFallHeightCells + 1f);
                EndRun(delivered: false);
                return;
            }

            if (run.Snapshot.IsPreparing)
            {
                // GDD §2: the player may place items during prep, but the courier waits at A.
                // Holding zero velocity every step also stops the Core body drifting under gravity.
                float prepBefore = run.Snapshot.PrepRemaining;
                run.StartStep(deltaTime);
                PrepCue cue = PrepCueRules.ForRemaining(prepBefore, run.Snapshot.PrepRemaining);
                if (cue != PrepCue.None) PrepCued?.Invoke(cue);
                deliverymanMotor.SetVelocity(0f, 0f);
                world.Simulate(deltaTime);
                itemController?.StepItems(deltaTime);
                deliverymanMotor.StabilizeRotation();
                SyncTransform();
                return;
            }

            if (run.Snapshot.HasEnded)
            {
                // The result screen is up: freeze the courier before stepping the world. Without
                // this, a run that failed by falling out of the world keeps accelerating forever.
                deliverymanMotor.SetVelocity(0f, 0f);
                world.Simulate(deltaTime);
                itemController?.StepItems(deltaTime);
                deliverymanMotor.StabilizeRotation();
                SyncTransform();
                return;
            }

            run.StartStep(deltaTime);
            interactions?.BeforeTick(deltaTime, x, y);
            Stepped?.Invoke(deltaTime);
            MovementSensorResult reading = sensor.Scan(x, y, machine.Facing);
            machine.Tick(deltaTime, reading);

            world.Simulate(deltaTime);
            itemController?.StepItems(deltaTime);
            deliverymanMotor.StabilizeRotation();
            SyncTransform();

            deliverymanMotor.ReadPosition(out x, out y);
            Vector2 end = level.EndPoint != null
                ? (Vector2)level.EndPoint.position
                : new Vector2(x, y);
            if (Vector2.Distance(new Vector2(x, y), end) <= deliveryRadius)
            {
                machine.Deliver();
                EndRun(delivered: true);
            }
        }

        void SyncTransform()
        {
            deliverymanMotor.ReadPosition(out float x, out float y);
            deliverymanMotor.transform.position = new Vector3(x, y, deliverymanMotor.transform.position.z);
        }

        void EndRun(bool delivered)
        {
            if (run == null || run.Snapshot.HasEnded) return;
            run.EndRun(delivered);
            if (delivered) RunDelivered?.Invoke();
            else RunFailed?.Invoke();
        }

        void OnFallLanded(float fallCells)
        {
            if (run == null) return;

            GuidanceItem cushion = null;
            bool cushioned = interactions != null && interactions.IsCushionedLanding(out cushion);
            bool lost = run.ApplyFall(fallCells, cushioned);
            if (lost)
            {
                deliverymanMotor.ReadPosition(out float x, out float y);
                CrateLost?.Invoke(new Vector2(x, y));
            }

            if (cushioned && cushion != null) cushion.GetComponent<CardboxDestroyEffect>()?.Play();
            if (run.Crates.Count == 0) EndRun(delivered: false);
        }

        void OnDisable()
        {
            if (machine != null) machine.FallLanded -= OnFallLanded;
            if (worldReady)
            {
                world.simulationType = previousSimulationType;
                worldReady = false;
            }
        }
    }
}
