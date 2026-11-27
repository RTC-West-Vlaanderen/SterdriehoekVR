using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Zorgt dat een object dat de leerling wegwerpt (van de tafel gegooid, door de vloer gevallen,
/// ver weggelegd) automatisch terugkeert naar de werktafel. Zo kan het spel altijd afgerond worden.
/// Het object wordt nooit teruggezet zolang het vastgehouden wordt of in een socket zit.
/// </summary>
[DisallowMultipleComponent]
public class RespawnWhenLost : MonoBehaviour
{
    [Tooltip("Waar het object terugkeert. Leeg = de plaats waar het object bij de start stond.")]
    [SerializeField] private Transform _respawnPoint;

    [Tooltip("Onder deze hoogte (wereld-Y, in meter) en niet vastgehouden = verloren. Werkbank-blad ligt op ca. 0,81 m.")]
    [SerializeField] private float _minHeight = 0.6f;

    [Tooltip("Verder dan dit (horizontaal, in meter) van het respawn-punt en niet vastgehouden = verloren.")]
    [SerializeField] private float _maxDistance = 1.5f;

    [Tooltip("Hoe vaak (seconden) gecontroleerd wordt.")]
    [SerializeField] private float _checkInterval = 0.5f;

    private XRGrabInteractable _grab;
    private Rigidbody _rb;
    private Vector3 _startPosition;
    private Quaternion _startRotation;
    private float _timer;

    private void Awake()
    {
        _grab = GetComponent<XRGrabInteractable>();
        _rb = GetComponent<Rigidbody>();
        _startPosition = transform.position;
        _startRotation = transform.rotation;
    }

    private void Update()
    {
        _timer += Time.deltaTime;
        if (_timer < _checkInterval) return;
        _timer = 0f;

        // Vastgehouden door een hand of in een socket: nooit terugzetten
        if (_grab != null && _grab.isSelected) return;

        Vector3 anchor = _respawnPoint != null ? _respawnPoint.position : _startPosition;
        Vector3 flat = transform.position - anchor;
        flat.y = 0f;

        if (transform.position.y < _minHeight || flat.magnitude > _maxDistance)
        {
            Respawn();
        }
    }

    public void Respawn()
    {
        Vector3 pos = _respawnPoint != null ? _respawnPoint.position : _startPosition;
        Quaternion rot = _respawnPoint != null ? _respawnPoint.rotation : _startRotation;

        if (_rb != null && !_rb.isKinematic)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }

        transform.SetPositionAndRotation(pos, rot);

        if (_rb != null) _rb.position = pos;
        Debug.Log("RespawnWhenLost: " + name + " is terug op de werktafel gezet.");
    }
}
