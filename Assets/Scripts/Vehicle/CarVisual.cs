using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// Cosmetic only: rolls all wheels by speed, steers the front wheels, and leans the
    /// body into turns/drifts. The physics live entirely on <see cref="KartController"/>;
    /// this just makes the multi-part car rig read as a car. Swapping in a real imported
    /// model later means replacing these child transforms and re-pointing the references.
    /// </summary>
    public class CarVisual : MonoBehaviour
    {
        public KartController controller;

        [Tooltip("Front wheel pivots (yaw to steer).")]
        public Transform[] steeredWheels;
        [Tooltip("Wheel meshes that roll (all four).")]
        public Transform[] rollingWheels;
        [Tooltip("Body container that leans into turns.")]
        public Transform body;

        public float wheelRadius = 0.35f;
        public float maxSteerAngle = 26f;
        public float maxLean = 6f;
        public float responsiveness = 10f;

        // Cylinders are authored lying on their side (base roll of 90° about Z); rolling
        // then spins them about their own axle (their local up).
        static readonly Quaternion WheelBase = Quaternion.Euler(0f, 0f, 90f);

        float _spin;
        float _steerSmoothed;
        float _leanSmoothed;

        void Awake() { if (controller == null) controller = GetComponent<KartController>(); }

        void Update()
        {
            if (controller == null) return;
            float dt = Time.deltaTime;
            float k = 1f - Mathf.Exp(-responsiveness * dt);

            // Roll.
            float circumference = 2f * Mathf.PI * Mathf.Max(0.01f, wheelRadius);
            _spin += (controller.Speed / circumference) * 360f * dt;
            if (rollingWheels != null)
                foreach (var w in rollingWheels)
                    if (w != null) w.localRotation = WheelBase * Quaternion.AngleAxis(_spin, Vector3.up);

            // Steer (front pivots).
            _steerSmoothed = Mathf.Lerp(_steerSmoothed, controller.LastSteer * maxSteerAngle, k);
            if (steeredWheels != null)
                foreach (var p in steeredWheels)
                    if (p != null) p.localRotation = Quaternion.Euler(0f, _steerSmoothed, 0f);

            // Body lean: roll away from the turn, more while drifting.
            float leanTarget = -controller.LastSteer * maxLean * (controller.IsDrifting ? 1.6f : 1f);
            _leanSmoothed = Mathf.Lerp(_leanSmoothed, leanTarget, k);
            if (body != null) body.localRotation = Quaternion.Euler(0f, 0f, _leanSmoothed);
        }
    }
}
