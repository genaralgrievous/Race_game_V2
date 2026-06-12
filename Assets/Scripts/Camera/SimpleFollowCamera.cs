using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// Minimal chase camera so the drift loop can be felt. A real kart cam would add
    /// speed-based FOV/pull-back and (for anti-gravity) tether its up-vector to the
    /// track surface normal — out of scope for the first physics prototype.
    /// </summary>
    public class SimpleFollowCamera : MonoBehaviour
    {
        public Transform target;
        public Vector3 localOffset = new Vector3(0f, 3.2f, -6.5f);
        public float positionLerp = 8f;
        public float rotationLerp = 6f;
        public float lookAhead = 2f;

        void LateUpdate()
        {
            if (target == null) return;

            Vector3 desiredPos = target.TransformPoint(localOffset);
            transform.position = Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-positionLerp * Time.deltaTime));

            Vector3 lookAt = target.position + target.forward * lookAhead + Vector3.up * 1f;
            Quaternion desiredRot = Quaternion.LookRotation(lookAt - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, 1f - Mathf.Exp(-rotationLerp * Time.deltaTime));
        }
    }
}
