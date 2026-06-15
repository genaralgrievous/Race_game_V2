using UnityEngine;

namespace RaceGame
{
    /// <summary>Marker on barrier colliders so green shells know what to bounce off.</summary>
    public class Barrier : MonoBehaviour { }

    /// <summary>Dropped hazard. Sits still; spins out the first kart that touches it.</summary>
    public class Banana : MonoBehaviour
    {
        KartController _owner;
        ItemManager _mgr;
        float _life = 25f;

        public void Init(KartController owner, ItemManager mgr) { _owner = owner; _mgr = mgr; }

        void Update()
        {
            _life -= Time.deltaTime;
            if (_life <= 0f) { Destroy(gameObject); return; }
            var hit = _mgr.FirstKartWithin(transform.position, _mgr.bananaHitRadius, _owner);
            if (hit != null) { hit.ApplyHit(_mgr.hitDuration); Destroy(gameObject); }
        }
    }

    /// <summary>Straight projectile that reflects off barriers and spins out karts it hits.</summary>
    public class GreenShell : MonoBehaviour
    {
        KartController _owner;
        ItemManager _mgr;
        Vector3 _dir;
        float _life, _height;

        public void Init(KartController owner, ItemManager mgr, Vector3 dir)
        {
            _owner = owner; _mgr = mgr;
            _dir = Flatten(dir).normalized;
            _life = mgr.shellLife;
            _height = transform.position.y;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _life -= dt;
            if (_life <= 0f) { Destroy(gameObject); return; }

            float step = _mgr.shellSpeed * dt;
            if (Physics.Raycast(transform.position, _dir, out RaycastHit hit, step + 0.5f)
                && hit.collider.GetComponentInParent<Barrier>() != null)
            {
                _dir = Flatten(Vector3.Reflect(_dir, hit.normal)).normalized;
            }

            Vector3 p = transform.position + _dir * step;
            p.y = _height;
            transform.position = p;

            var k = _mgr.FirstKartWithin(transform.position, _mgr.shellHitRadius, _owner);
            if (k != null) { k.ApplyHit(_mgr.hitDuration); Destroy(gameObject); }
        }

        static Vector3 Flatten(Vector3 v) { v.y = 0f; return v; }
    }

    /// <summary>
    /// Homing projectile. Rides the central spline (per the spec, homing items don't
    /// pathfind — they adhere to the track's spine) toward the kart ahead, biasing slightly
    /// toward that kart's actual position for the kill.
    /// </summary>
    public class RedShell : MonoBehaviour
    {
        KartController _owner, _target;
        ItemManager _mgr;
        TrackPath _path;
        float _t, _life, _height;

        public void Init(KartController owner, ItemManager mgr)
        {
            _owner = owner; _mgr = mgr; _path = mgr.path;
            _life = mgr.shellLife;
            _height = transform.position.y;
            _target = mgr.KartAheadOf(owner);
            _t = _path != null && _path.IsValid ? _path.NearestT(transform.position) : 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _life -= dt;
            if (_life <= 0f || _path == null || !_path.IsValid) { Destroy(gameObject); return; }

            _t += (_mgr.shellSpeed * dt) / Mathf.Max(1f, _path.Length());
            Vector3 aim = _path.SamplePosition(_t);
            aim.y = _height;
            if (_target != null)
            {
                Vector3 tp = _target.transform.position; tp.y = _height;
                aim = Vector3.Lerp(aim, tp, 0.35f);
            }
            transform.position = Vector3.MoveTowards(transform.position, aim, _mgr.shellSpeed * dt);

            var k = _mgr.FirstKartWithin(transform.position, _mgr.shellHitRadius, _owner);
            if (k != null) { k.ApplyHit(_mgr.hitDuration); Destroy(gameObject); }
        }
    }

    /// <summary>
    /// "Blue shell": ignores everyone but the race leader. Flies fast along the spline to
    /// the front of the pack, then explodes — spinning out the leader (and anyone caught in
    /// the blast). Re-acquires the leader each frame, so overtakes mid-flight retarget it.
    /// </summary>
    public class SpinyShell : MonoBehaviour
    {
        KartController _owner;
        ItemManager _mgr;
        TrackPath _path;
        float _t, _life, _height;

        public void Init(KartController owner, ItemManager mgr)
        {
            _owner = owner; _mgr = mgr; _path = mgr.path;
            _life = mgr.shellLife * 2f; // it must reach the front, however far
            _height = transform.position.y;
            _t = _path != null && _path.IsValid ? _path.NearestT(transform.position) : 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _life -= dt;
            KartController leader = _mgr.Leader();
            if (_life <= 0f || _path == null || !_path.IsValid || leader == null)
            {
                if (leader != null) Explode(leader.transform.position);
                else Destroy(gameObject);
                return;
            }

            // Fly along the spline toward the leader's parameter, biasing onto its position.
            _t += (_mgr.spinyShellSpeed * dt) / Mathf.Max(1f, _path.Length());
            Vector3 aim = _path.SamplePosition(_t);
            Vector3 lp = leader.transform.position;
            aim = Vector3.Lerp(aim, lp, 0.4f);
            aim.y = _height + 1.2f; // hover above before the dive-bomb
            transform.position = Vector3.MoveTowards(transform.position, aim, _mgr.spinyShellSpeed * dt);

            if ((transform.position - lp).sqrMagnitude < _mgr.spinyShellHitRadius * _mgr.spinyShellHitRadius)
                Explode(lp);
        }

        void Explode(Vector3 center)
        {
            foreach (var k in _mgr.Karts)
                if (k != null && (k.transform.position - center).sqrMagnitude
                    <= _mgr.spinyShellHitRadius * _mgr.spinyShellHitRadius)
                    k.ApplyHit(_mgr.hitDuration * 1.6f); // bigger hit at ground zero
            Destroy(gameObject);
        }
    }
}
