using System.Collections.Generic;
using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// Tracks every <see cref="Racer"/>'s progress along the spline, counts laps by
    /// detecting the start/finish wrap, and ranks live positions. This is the position
    /// system the item probability matrix will later read from for rubber-banding.
    /// </summary>
    public class RaceManager : MonoBehaviour
    {
        public TrackPath path;
        public int totalLaps = 3;

        public IReadOnlyList<Racer> Racers => _racers;
        public Racer Player { get; private set; }
        public float RaceTime { get; private set; }
        public bool RaceFinished { get; private set; }

        readonly List<Racer> _racers = new();

        void Start()
        {
            _racers.Clear();
            _racers.AddRange(Object.FindObjectsByType<Racer>(FindObjectsSortMode.None));
            foreach (var r in _racers)
            {
                if (path != null && path.IsValid) r.t = path.NearestT(r.transform.position);
                r.lap = 0;
                r.progress = r.t;
                if (r.isPlayer) Player = r;
            }
        }

        void FixedUpdate()
        {
            if (path == null || !path.IsValid) return;
            if (!RaceFinished) RaceTime += Time.fixedDeltaTime;

            foreach (var r in _racers)
            {
                if (r.finished) continue;

                float newT = path.NearestT(r.transform.position, 96);

                // Lap line crossing (forward = +1 lap, backward over the line = -1).
                if (r.t > 0.75f && newT < 0.25f) r.lap++;
                else if (r.t < 0.25f && newT > 0.75f) r.lap = Mathf.Max(0, r.lap - 1);
                r.t = newT;
                r.progress = r.lap + newT;

                if (r.lap >= totalLaps && !r.finished)
                {
                    r.finished = true;
                    r.finishTime = RaceTime;
                }
            }

            _racers.Sort((a, b) =>
            {
                if (a.finished != b.finished) return a.finished ? -1 : 1;      // finishers first
                if (a.finished && b.finished) return a.finishTime.CompareTo(b.finishTime);
                return b.progress.CompareTo(a.progress);                        // else by progress
            });
            for (int i = 0; i < _racers.Count; i++) _racers[i].position = i + 1;

            if (Player != null && Player.finished) RaceFinished = true;
        }
    }
}
