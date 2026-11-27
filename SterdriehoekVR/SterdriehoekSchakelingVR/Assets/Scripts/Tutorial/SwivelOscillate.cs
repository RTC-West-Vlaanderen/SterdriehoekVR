using UnityEngine;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Zwenkt heen en weer rond een as, met een trage beweging aan de uiteinden.
    /// Gebruikt voor de cobots, zodat die rustig hun werkgebied afgaan.
    /// </summary>
    public class SwivelOscillate : MonoBehaviour
    {
        [SerializeField] private Vector3 _axis = Vector3.up;
        [SerializeField] private float _amplitudeDegrees = 35f;
        [SerializeField] private float _period = 9f;
        [SerializeField] private float _phase = 0f;

        private Quaternion _start;

        private void Awake()
        {
            _start = transform.localRotation;
        }

        private void Update()
        {
            if (_period <= 0.01f) return;
            float t = Mathf.Sin((Time.time / _period + _phase) * 2f * Mathf.PI);
            float eased = t * (1.5f - 0.5f * t * t);
            transform.localRotation = _start * Quaternion.AngleAxis(eased * _amplitudeDegrees, _axis.normalized);
        }
    }
}
