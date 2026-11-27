using UnityEngine;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Zelfrijdend wagentje (AGV) dat langs een reeks punten heen en weer rijdt,
    /// aan elk eindpunt even stopt en in de rijrichting draait. Decor voor de hal.
    /// </summary>
    public class AgvShuttle : MonoBehaviour
    {
        [SerializeField] private Transform[] _waypoints = new Transform[0];
        [SerializeField] private float _speed = 0.5f;
        [SerializeField] private float _turnSpeed = 90f;
        [SerializeField] private float _pauseAtEnds = 2.5f;

        private int _index;
        private int _step = 1;
        private float _waitUntil;

        private void Start()
        {
            if (_waypoints.Length > 0 && _waypoints[0] != null)
                transform.position = Flat(_waypoints[0].position);
            _index = Mathf.Min(1, _waypoints.Length - 1);
        }

        private Vector3 Flat(Vector3 p) { p.y = transform.position.y; return p; }

        private void Update()
        {
            if (_waypoints.Length < 2 || Time.time < _waitUntil) return;
            Transform wp = _waypoints[_index];
            if (wp == null) return;

            Vector3 target = Flat(wp.position);
            Vector3 to = target - transform.position;

            // eerst draaien naar het doel, dan rijden
            if (to.sqrMagnitude > 0.0004f)
            {
                Quaternion look = Quaternion.LookRotation(to.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, look, _turnSpeed * Time.deltaTime);
                if (Quaternion.Angle(transform.rotation, look) < 5f)
                    transform.position = Vector3.MoveTowards(transform.position, target, _speed * Time.deltaTime);
                return;
            }

            // aangekomen: volgende punt, aan de uiteinden even wachten en omkeren
            if (_index == _waypoints.Length - 1 || _index == 0)
            {
                _waitUntil = Time.time + _pauseAtEnds;
                if (_index == _waypoints.Length - 1) _step = -1;
                else _step = 1;
            }
            _index += _step;
        }
    }
}
