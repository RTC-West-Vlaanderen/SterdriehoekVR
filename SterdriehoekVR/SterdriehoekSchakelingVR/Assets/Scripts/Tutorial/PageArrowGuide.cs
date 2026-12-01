using UnityEngine;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Wijst de leerling de weg naar een plek (bv. de zekeringskast) zolang een bepaalde
    /// vraagpagina open staat en de leerling er nog niet geweest is:
    /// - een pijl die boven het doel op en neer beweegt;
    /// - een pijl vlak voor de leerling die de richting aanwijst zolang het doel niet in beeld is.
    /// </summary>
    public class PageArrowGuide : MonoBehaviour
    {
        [SerializeField] private GameObject _triggerPage;
        [SerializeField] private Transform _target;
        [Tooltip("Klaar zodra de leerling hier is (zelfde trigger als in de GameManager).")]
        [SerializeField] private FuseBoxCheckTrigger _reached;
        [Tooltip("Pas tonen nadat de leerling hier geweest is (bv. de werkbank).")]
        [SerializeField] private WorkBenchTriggerScript _onlyAfter;
        [Tooltip("Optioneel: de pijl verdwijnt zodra de leerling bij deze werkbank is.")]
        [SerializeField] private WorkBenchTriggerScript _reachedBench;
        private bool _afterSeen;

        [SerializeField] private Transform _worldArrow;
        [SerializeField] private Transform _viewArrow;
        [SerializeField] private float _bobHeight = 0.08f;
        [SerializeField] private float _bobSpeed = 2.5f;
        [Tooltip("Binnen deze hoek (graden) staat het doel in beeld en verdwijnt de richtingspijl.")]
        [SerializeField] private float _inViewAngle = 28f;
        [SerializeField] private Vector3 _viewOffset = new Vector3(0f, -0.12f, 0.75f);

        private Vector3 _worldStart;
        private Transform _cam;

        private void Start()
        {
            if (_worldArrow != null) _worldStart = _worldArrow.position;
            Show(false, false);
        }

        private void LateUpdate()
        {
            if (_cam == null && Camera.main != null) _cam = Camera.main.transform;
            if (_onlyAfter == null || _onlyAfter.IsTriggerd) _afterSeen = true;
            bool active = _afterSeen && _triggerPage != null && _triggerPage.activeInHierarchy
                          && _target != null && (_reached == null || !_reached.IsTriggerd)
                          && (_reachedBench == null || !_reachedBench.IsTriggerd);
            if (!active || _cam == null) { Show(false, false); return; }

            // pijl boven het doel
            if (_worldArrow != null)
            {
                _worldArrow.position = _worldStart + Vector3.up * (Mathf.Sin(Time.time * _bobSpeed) * _bobHeight);
                Vector3 toCam = _cam.position - _worldArrow.position; toCam.y = 0f;
                if (toCam.sqrMagnitude > 0.001f) _worldArrow.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);
            }

            // richtingspijl voor de leerling
            Vector3 dir = _target.position - _cam.position;
            bool inView = Vector3.Angle(_cam.forward, dir) < _inViewAngle;
            if (_viewArrow != null && !inView)
            {
                _viewArrow.position = _cam.position + _cam.right * _viewOffset.x + _cam.up * _viewOffset.y + _cam.forward * _viewOffset.z;
                // richting van het doel, geprojecteerd op het beeldvlak; de pijl kijkt naar de leerling
                Vector3 onScreen = Vector3.ProjectOnPlane(dir, _cam.forward);
                if (onScreen.sqrMagnitude < 0.0001f) onScreen = _cam.right;
                _viewArrow.rotation = Quaternion.LookRotation(onScreen.normalized, -_cam.forward);
            }
            Show(true, !inView);
        }

        private void Show(bool world, bool view)
        {
            if (_worldArrow != null && _worldArrow.gameObject.activeSelf != world) _worldArrow.gameObject.SetActive(world);
            if (_viewArrow != null && _viewArrow.gameObject.activeSelf != view) _viewArrow.gameObject.SetActive(view);
        }
    }
}
