using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// Human input source. Reads keyboard + any connected joystick through Unity's
    /// built-in Input Manager so the project runs the moment it's opened, with zero
    /// package setup. (We deliberately keep this behind <see cref="IKartInput"/> so the
    /// jump to the new Input System / rebinding / local multiplayer is a one-file swap
    /// later — see README "Input" note.)
    ///
    /// Keyboard test layout:
    ///   W / Up .......... accelerate
    ///   S / Down ........ brake / reverse
    ///   A / D, Left/Right steer
    ///   Space / RShift .. hop, then hold + steer to drift
    ///   LeftCtrl ........ item
    /// Gamepad: left stick steers, button0 accelerates, button1 brakes,
    ///   R-shoulder (button5) drifts, L-shoulder (button4) item.
    /// </summary>
    public class PlayerKartInput : MonoBehaviour, IKartInput
    {
        public KartInputState Read()
        {
            var s = new KartInputState();

            // --- Steering: keyboard axis OR raw stick, whichever is larger in magnitude ---
            float keySteer = (Key(KeyCode.D) || Key(KeyCode.RightArrow) ? 1f : 0f)
                           - (Key(KeyCode.A) || Key(KeyCode.LeftArrow) ? 1f : 0f);
            float stickSteer = SafeAxis("Horizontal");
            s.Steer = Mathf.Clamp(Mathf.Abs(stickSteer) > Mathf.Abs(keySteer) ? stickSteer : keySteer, -1f, 1f);

            // --- Throttle / brake ---
            bool accel = Key(KeyCode.W) || Key(KeyCode.UpArrow) || Joy(0);
            bool brake = Key(KeyCode.S) || Key(KeyCode.DownArrow) || Joy(1);
            float vertical = SafeAxis("Vertical"); // stick forward = accelerate, back = brake
            s.Throttle = Mathf.Clamp01((accel ? 1f : 0f) + Mathf.Max(0f, vertical));
            s.Brake = Mathf.Clamp01((brake ? 1f : 0f) + Mathf.Max(0f, -vertical));

            // --- Hop / drift (R) ---
            s.DriftHeld = Key(KeyCode.Space) || Key(KeyCode.RightShift) || Joy(5);

            // --- Item (L) ---
            s.ItemHeld = Key(KeyCode.LeftControl) || Key(KeyCode.RightControl) || Joy(4);

            return s;
        }

        static bool Key(KeyCode k) => Input.GetKey(k);
        static bool Joy(int button) => Input.GetKey(KeyCode.JoystickButton0 + button);

        // GetAxis throws if the axis isn't defined in a stripped Input Manager; stay safe.
        static float SafeAxis(string name)
        {
            try { return Input.GetAxisRaw(name); }
            catch { return 0f; }
        }
    }
}
