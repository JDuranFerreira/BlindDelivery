using System;

namespace BlindDelivery.Core.Movement
{
    /// <summary>
    /// Pure C# walking controller. It never touches Unity or physics APIs: it reads a sensor result,
    /// writes movement commands through <see cref="IMotor"/>, and exposes the current state.
    /// Prep countdown, crates and upgrades are separate concerns and are not handled here.
    /// </summary>
    public sealed class DeliverymanStateMachine : IMovementStateProvider
    {
        readonly float speed;
        readonly float turnDuration;
        readonly IMotor motor;
        readonly FallMeasurement fall;

        float turnRemaining;
        float launchVx;
        float slowRemaining;
        float slowFactor = 1f;
        float climbRemaining;
        const float ClimbSeconds = 0.35f;
        MovementState state = MovementState.Idle;
        int facing = 1;

        /// <summary>Raised once when a fall ends, with the drop distance in level cells.</summary>
        public event Action<float> FallLanded;

        public DeliverymanStateMachine(IMotor motor, float speed, float turnDuration = 0.12f, float cellSize = 1f)
        {
            if (motor == null) throw new ArgumentNullException(nameof(motor));
            if (speed <= 0f) throw new ArgumentOutOfRangeException(nameof(speed));
            if (turnDuration < 0f) throw new ArgumentOutOfRangeException(nameof(turnDuration));
            if (cellSize <= 0f) throw new ArgumentOutOfRangeException(nameof(cellSize));

            this.motor = motor;
            this.speed = speed;
            this.turnDuration = turnDuration;
            fall = new FallMeasurement(cellSize);
        }

        public MovementState State => state;

        public int Facing => facing;

        public void Tick(float deltaTime, MovementSensorResult sensor)
        {
            motor.ReadPosition(out float x, out float y);
            motor.ReadVelocity(out float vx, out float vy);

            if (slowRemaining > 0f)
            {
                slowRemaining = Math.Max(0f, slowRemaining - deltaTime);
                if (slowRemaining == 0f)
                {
                    slowFactor = 1f;
                    if (state == MovementState.Slowed) state = MovementState.Walking;
                }
            }

            float currentSpeed = speed * slowFactor;

            switch (state)
            {
                case MovementState.Idle:
                    // No prep countdown data yet: begin walking on the first tick.
                    state = MovementState.Walking;
                    motor.SetVelocity(facing * speed, 0f);
                    break;

                case MovementState.Walking:
                case MovementState.Slowed:
                    if (sensor.WallAhead)
                    {
                        state = MovementState.Turning;
                        turnRemaining = turnDuration;
                        motor.SetVelocity(0f, 0f);
                    }
                    else if (sensor.StepAhead)
                    {
                        // A ramp or one-cell step: lift while still moving forward. The physics
                        // world applies gravity on top of this velocity, so the lift outlasts it.
                        state = MovementState.Climbing;
                        climbRemaining = ClimbSeconds;
                        motor.SetVelocity(facing * currentSpeed, currentSpeed * 2f);
                    }
                    else if (!sensor.GroundAhead && !sensor.GroundBelow)
                    {
                        state = MovementState.Falling;
                        fall.Begin(y);
                        motor.SetVelocity(facing * currentSpeed * 0.5f, vy);
                    }
                    else
                    {
                        motor.SetVelocity(facing * currentSpeed, 0f);
                    }
                    break;

                case MovementState.Turning:
                    motor.SetVelocity(0f, 0f);
                    turnRemaining -= deltaTime;
                    if (turnRemaining <= 0f)
                    {
                        facing = -facing;
                        state = MovementState.Walking;
                    }
                    break;

                case MovementState.Climbing:
                    motor.SetVelocity(facing * currentSpeed, currentSpeed * 2f);
                    climbRemaining -= deltaTime;
                    if (climbRemaining <= 0f) state = MovementState.Walking;
                    break;

                case MovementState.Falling:
                    // Keep gravity's vertical velocity; only horizontal motion is controlled here.
                    fall.NoteVertical(y, vy);
                    motor.SetVelocity(facing * speed * 0.5f, vy);
                    TryLand(sensor, vy, y);
                    break;

                case MovementState.Launched:
                    // A spring owns vertical velocity until the launch lands. Walking must not
                    // overwrite the impulse with its constant-speed ground velocity.
                    // FallMeasurement advances the origin to the apex while rising.
                    fall.NoteVertical(y, vy);
                    motor.SetVelocity(launchVx, vy);
                    TryLand(sensor, vy, y);
                    break;

                case MovementState.Delivered:
                    motor.SetVelocity(0f, 0f);
                    break;
            }
        }

        void TryLand(MovementSensorResult sensor, float vy, float y)
        {
            if (!sensor.GroundBelow || vy > 0.01f) return;

            float cells = fall.End(y);
            FallLanded?.Invoke(cells);
            state = MovementState.Walking;
        }

        /// <summary>
        /// Applies a timed speed multiplier. Below 1 is a slow (Bubble Gum), above 1 is a
        /// speed-up (Oil). The caller owns the rule for when the effect is allowed.
        /// </summary>
        public void ApplySpeed(float factor, float duration)
        {
            if (factor <= 0f) throw new ArgumentOutOfRangeException(nameof(factor));
            if (duration <= 0f) throw new ArgumentOutOfRangeException(nameof(duration));
            if (state != MovementState.Walking && state != MovementState.Slowed) return;

            slowFactor = factor;
            slowRemaining = duration;
            state = MovementState.Slowed;
        }

        /// <summary>Echolocation slow-down; kept as the named wrapper over the speed rule.</summary>
        public void ApplySlow(float factor, float duration) => ApplySpeed(factor, duration);

        /// <summary>
        /// Applies a one-shot launch (spring/jumppad). Horizontal speed is held for the whole arc;
        /// vertical speed stays under gravity until the deliveryman lands again.
        /// </summary>
        public void Launch(float vx, float vy)
        {
            if (state == MovementState.Delivered) return;

            motor.ReadPosition(out float x, out float y);
            fall.Begin(y);
            launchVx = vx;
            state = MovementState.Launched;
            motor.SetVelocity(vx, vy);
        }

        /// <summary>Stops the controller at the end point. The crate/delivery event follows elsewhere.</summary>
        public void Deliver()
        {
            slowRemaining = 0f;
            slowFactor = 1f;
            state = MovementState.Delivered;
            motor.SetVelocity(0f, 0f);
        }
    }
}
