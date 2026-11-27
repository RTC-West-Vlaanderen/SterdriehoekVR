using UnityEngine;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Opdracht "bewegen": stap naar de blauwe cirkel en draai minstens één keer.
    /// Het draaien wordt gemeten op de XR-rig zelf, dus enkel draaien met de
    /// joystick telt (je hoofd draaien niet).
    /// </summary>
    public class MoveAndTurnTask : TutorialTask
    {
        [Tooltip("Midden van de cirkel waar de leerling naartoe moet.")]
        [SerializeField] private Transform _target;

        [Tooltip("Hoe dicht (in meter) het hoofd bij het midden moet komen.")]
        [SerializeField] private float _radius = 0.6f;

        [Tooltip("Ook minstens één keer met de joystick draaien?")]
        [SerializeField] private bool _requireTurn = true;

        [Tooltip("Hoeveel graden de rig gedraaid moet zijn om als draai te tellen.")]
        [SerializeField] private float _minTurnDegrees = 20f;

        private Transform _rig;
        private Transform _head;
        private float _startYaw;
        private bool _reached;
        private bool _turned;

        protected override void OnBegin()
        {
            var origin = FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
            if (origin != null)
            {
                _rig = origin.transform;
                if (origin.Camera != null) _head = origin.Camera.transform;
            }
            if (_head == null && Camera.main != null) _head = Camera.main.transform;
            if (_rig != null) _startYaw = _rig.eulerAngles.y;
        }

        private void Update()
        {
            if (!IsRunning || IsComplete) return;

            if (!_reached && _target != null && _head != null)
            {
                Vector3 d = _head.position - _target.position;
                d.y = 0f;
                if (d.magnitude <= _radius) _reached = true;
            }

            if (!_turned && _rig != null)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(_startYaw, _rig.eulerAngles.y)) >= _minTurnDegrees) _turned = true;
            }

            if ((_reached || _target == null) && (_turned || !_requireTurn)) Complete();
        }
    }
}
