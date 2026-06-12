namespace RaceGame
{
    /// <summary>
    /// One frame's worth of intent, normalized and hardware-agnostic.
    /// The controller only ever sees this struct, never a keyboard or a gamepad.
    /// That decoupling is what later lets us drive a kart from three sources with
    /// zero changes to the physics: a human (<see cref="PlayerKartInput"/>), an AI
    /// following the track spline, or a recorded Time-Trial ghost replaying its log.
    /// </summary>
    public struct KartInputState
    {
        /// <summary>Steering, -1 (full left) .. +1 (full right).</summary>
        public float Steer;

        /// <summary>Accelerate, 0 .. 1 (the "A" button, held).</summary>
        public float Throttle;

        /// <summary>Brake / reverse, 0 .. 1 (the "B" button, held).</summary>
        public float Brake;

        /// <summary>Hop / drift held this step (the "R" shoulder). Press and release
        /// EDGES are derived by the controller from changes in this value, so input
        /// sources don't need framerate-perfect edge detection.</summary>
        public bool DriftHeld;

        /// <summary>Item button held this step (the "L" shoulder). Tap = use,
        /// hold = drag a defensive item behind the kart.</summary>
        public bool ItemHeld;
    }

    /// <summary>
    /// Anything that can produce a kart's intent for the current physics step.
    /// </summary>
    public interface IKartInput
    {
        KartInputState Read();
    }
}
