using BlindDelivery.Core.Movement;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    public class DeliverymanStateMachineTests
    {
        sealed class FakeMotor : IMotor
        {
            public float X, Y, Vx, Vy;

            public void SetVelocity(float x, float y) { Vx = x; Vy = y; }

            public void ReadVelocity(out float x, out float y) { x = Vx; y = Vy; }

            public void ReadPosition(out float x, out float y) { x = X; y = Y; }
        }

        static MovementSensorResult Grounded => new MovementSensorResult
        {
            WallAhead = false,
            GroundAhead = true,
            GroundBelow = true,
        };

        [Test]
        public void FirstTick_LeavesIdleAndWalksForwardAtConfiguredSpeed()
        {
            var motor = new FakeMotor();
            var machine = new DeliverymanStateMachine(motor, 2.5f);

            machine.Tick(0.02f, Grounded);

            Assert.That(machine.State, Is.EqualTo(MovementState.Walking));
            Assert.That(motor.Vx, Is.EqualTo(2.5f));
            Assert.That(machine.Facing, Is.EqualTo(1));
        }

        [Test]
        public void StepAhead_ClimbsTheRampThenResumesWalking()
        {
            var motor = new FakeMotor();
            var machine = new DeliverymanStateMachine(motor, 2f);
            machine.Tick(0.02f, Grounded);

            var step = new MovementSensorResult
            {
                GroundAhead = true, GroundBelow = true, StepAhead = true,
            };
            machine.Tick(0.02f, step);

            Assert.That(machine.State, Is.EqualTo(MovementState.Climbing));
            Assert.That(motor.Vy, Is.GreaterThan(0f), "the courier must lift to climb");

            for (int i = 0; i < 20; i++) machine.Tick(0.02f, Grounded);
            Assert.That(machine.State, Is.EqualTo(MovementState.Walking));
        }

        [Test]
        public void WallAhead_TurnsAroundAndWalksTheOtherWay()
        {
            var motor = new FakeMotor();
            var machine = new DeliverymanStateMachine(motor, 2f, turnDuration: 0.1f);
            machine.Tick(0.02f, Grounded);

            var wall = new MovementSensorResult { WallAhead = true, GroundAhead = true, GroundBelow = true };
            machine.Tick(0.02f, wall);
            Assert.That(machine.State, Is.EqualTo(MovementState.Turning));
            Assert.That(motor.Vx, Is.Zero);

            for (int i = 0; i < 6; i++) machine.Tick(0.02f, Grounded);
            Assert.That(machine.State, Is.EqualTo(MovementState.Walking));
            Assert.That(machine.Facing, Is.EqualTo(-1));
            Assert.That(motor.Vx, Is.EqualTo(-2f));
        }

        [Test]
        public void Ledge_EntersFallingAndLandingEmitsFallDistance()
        {
            var motor = new FakeMotor { Y = 4f, Vy = -1f };
            var machine = new DeliverymanStateMachine(motor, 2f, cellSize: 1f);
            machine.Tick(0.02f, Grounded);

            var ledge = new MovementSensorResult();
            machine.Tick(0.02f, ledge);
            Assert.That(machine.State, Is.EqualTo(MovementState.Falling));

            float landed = -1f;
            machine.FallLanded += distance => landed = distance;
            motor.Y = 1f;
            motor.Vy = -2f;
            machine.Tick(0.02f, Grounded);

            Assert.That(machine.State, Is.EqualTo(MovementState.Walking));
            Assert.That(landed, Is.EqualTo(3f).Within(0.001f));
        }

        [Test]
        public void Launch_KeepsImpulseUntilLanding_ThenReturnsToWalking()
        {
            var motor = new FakeMotor { Y = 1f, Vy = 0f };
            var machine = new DeliverymanStateMachine(motor, 2f, cellSize: 1f);
            machine.Tick(0.02f, Grounded);

            machine.Launch(1f, 8f);
            Assert.That(machine.State, Is.EqualTo(MovementState.Launched));
            Assert.That(motor.Vy, Is.EqualTo(8f));

            // Rising: the walking controller must not zero out the launch velocity.
            motor.Y = 2f;
            motor.Vy = 6f;
            machine.Tick(0.02f, new MovementSensorResult());
            Assert.That(motor.Vy, Is.EqualTo(6f));
            Assert.That(motor.Vx, Is.EqualTo(1f));

            float landed = -1f;
            machine.FallLanded += distance => landed = distance;
            motor.Y = -2f;
            motor.Vy = -5f;
            machine.Tick(0.02f, Grounded);

            Assert.That(machine.State, Is.EqualTo(MovementState.Walking));
            Assert.That(landed, Is.EqualTo(4f).Within(0.001f),
                "the apex (y=2) is the fall start, not the launch point (y=1)");
        }

        [Test]
        public void Launch_FallDistanceIsMeasuredFromApex_NotLaunchPoint()
        {
            var motor = new FakeMotor { Y = 0f, Vy = 0f };
            var machine = new DeliverymanStateMachine(motor, 2f, cellSize: 1f);
            machine.Tick(0.02f, Grounded);

            machine.Launch(0f, 8f);
            float landed = -1f;
            machine.FallLanded += distance => landed = distance;

            // A five-cell jump: rise to the apex, then come back down to the launch height.
            motor.Y = 4f;
            motor.Vy = 1f;
            machine.Tick(0.02f, new MovementSensorResult());
            motor.Y = 5f;
            motor.Vy = 0f;
            machine.Tick(0.02f, new MovementSensorResult());

            motor.Y = 0f;
            motor.Vy = -8f;
            machine.Tick(0.02f, Grounded);

            Assert.That(machine.State, Is.EqualTo(MovementState.Walking));
            Assert.That(landed, Is.EqualTo(5f).Within(0.001f),
                "The fall starts at the apex: five cells down must cost a crate.");
        }

        [Test]
        public void Launch_AfterDelivery_IsIgnored()
        {
            var motor = new FakeMotor();
            var machine = new DeliverymanStateMachine(motor, 2f);
            machine.Deliver();

            machine.Launch(0f, 8f);

            Assert.That(machine.State, Is.EqualTo(MovementState.Delivered));
            Assert.That(motor.Vy, Is.Zero);
        }

        [Test]
        public void ApplySpeed_AboveOne_SpeedsWalking()
        {
            var motor = new FakeMotor();
            var machine = new DeliverymanStateMachine(motor, 2f);
            machine.Tick(0.02f, Grounded); // enter Walking
            machine.ApplySpeed(1.5f, 1f);
            machine.Tick(0.02f, Grounded);
            Assert.That(machine.State, Is.EqualTo(MovementState.Slowed));
            Assert.That(motor.Vx, Is.EqualTo(3f).Within(0.0001f));
        }

        [Test]
        public void ShortDrop_LandsEvenWhenGroundIsOnlyMillimetresBelow()
        {
            var motor = new FakeMotor { Y = 4f, Vy = -1f };
            var machine = new DeliverymanStateMachine(motor, 2f, cellSize: 1f);
            machine.Tick(0.02f, Grounded);
            machine.Tick(0.02f, new MovementSensorResult());
            Assert.That(machine.State, Is.EqualTo(MovementState.Falling));

            float landed = -1f;
            machine.FallLanded += distance => landed = distance;
            motor.Y = 3.98f;
            motor.Vy = -0.5f;
            machine.Tick(0.02f, Grounded);

            Assert.That(machine.State, Is.EqualTo(MovementState.Walking),
                "A 0.02-cell drop must land, not stall in Falling at half speed forever.");
            Assert.That(landed, Is.EqualTo(0.02f).Within(0.001f));
        }

        [Test]
        public void Deliver_StopsTheController()
        {
            var motor = new FakeMotor { Vx = 2f };
            var machine = new DeliverymanStateMachine(motor, 2f);

            machine.Deliver();
            machine.Tick(0.02f, Grounded);

            Assert.That(machine.State, Is.EqualTo(MovementState.Delivered));
            Assert.That(motor.Vx, Is.Zero);
        }
    }
}
