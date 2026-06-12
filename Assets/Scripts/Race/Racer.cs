using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// Per-car race state, updated by <see cref="RaceManager"/>. Progress is
    /// <c>lap + t</c>, where t is the car's parameter along the track spline, so sorting
    /// racers by progress yields live positions.
    /// </summary>
    public class Racer : MonoBehaviour
    {
        public string racerName = "Racer";
        public bool isPlayer = false;

        [HideInInspector] public int lap = 0;
        [HideInInspector] public float t = 0f;        // spline parameter [0,1)
        [HideInInspector] public float progress = 0f; // lap + t
        [HideInInspector] public int position = 1;
        [HideInInspector] public bool finished = false;
        [HideInInspector] public float finishTime = 0f;
    }
}
