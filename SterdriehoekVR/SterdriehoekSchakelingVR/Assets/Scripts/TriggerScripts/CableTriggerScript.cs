using UnityEngine;

/// <summary>
/// Controleert of de juiste kabel in deze klem zit.
/// - Juiste kabel : klem kleurt kort groen, bout verschijnt, klem telt mee voor de stap.
/// - Foute kabel  : klem kleurt rood en telt niet mee. Zodra de kabel eruit gehaald wordt,
///                  herstelt alles en kan de leerling het opnieuw proberen.
/// </summary>
public class CableTriggerScript : MonoBehaviour
{
    [SerializeField] private MeshRenderer _meshRenderer;
    [SerializeField] private Material _materialFault;
    [SerializeField] private Material _materialCorrect;
    [SerializeField] private string _NeededCableName;

    [SerializeField] private GameObject _Bolt;
    [SerializeField] private float _greenFlashSeconds = 1.5f;

    private bool _IsTriggerd = false;
    private bool _locked = false;
    private bool _initialised = false;
    private Material _originalMaterial;
    private bool _originalBoltActive;
    private bool _originalMeshEnabled = true;

    public bool IsTriggerd
    {
        get { return _IsTriggerd; }
        set
        {
            if (value != _IsTriggerd)
            {
                _IsTriggerd = value;
                if (_IsTriggerd) Debug.Log("CableTriggerScript: Triggered");
            }
        }
    }

    public bool isCorrect = false;

    private void Init()
    {
        if (_initialised) return;
        _initialised = true;
        if (_meshRenderer != null)
        {
            _originalMaterial = _meshRenderer.sharedMaterial;
            _originalMeshEnabled = _meshRenderer.enabled;
        }
        if (_Bolt != null) _originalBoltActive = _Bolt.activeSelf;
    }

    private void Awake()
    {
        Init();
    }

    private static bool IsRope(Collider other)
    {
        return other.gameObject.tag.EndsWith("Rope");
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_locked) return;
        Init();

        if (other.gameObject.CompareTag(_NeededCableName))
        {
            // Juiste kabel: groen + bout zichtbaar
            _IsTriggerd = true;
            Debug.Log("CableTriggerScript: Triggered " + _NeededCableName);
            CancelInvoke(nameof(HideMarker));
            if (_meshRenderer != null)
            {
                if (_materialCorrect != null) _meshRenderer.material = _materialCorrect;
                _meshRenderer.enabled = true;
                Invoke(nameof(HideMarker), _greenFlashSeconds);
            }
            if (_Bolt != null) _Bolt.SetActive(true);
        }
        else if (IsRope(other))
        {
            // Foute kabel: rood, telt niet mee. De leerling mag opnieuw proberen.
            _IsTriggerd = false;
            CancelInvoke(nameof(HideMarker));
            if (_meshRenderer != null)
            {
                _meshRenderer.material = _materialFault;
                _meshRenderer.enabled = true;
            }
            if (_Bolt != null) _Bolt.SetActive(_originalBoltActive);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (_locked) return;
        if (IsRope(other)) ResetState();
    }

    private void OnDisable()
    {
        // De klem-trigger wordt uitgeschakeld zodra de kabel uit de klem gehaald wordt.
        if (_locked) return;
        ResetState();
    }

    private void HideMarker()
    {
        if (_meshRenderer != null) _meshRenderer.enabled = false;
    }

    private void ResetState()
    {
        if (!_initialised) return;
        CancelInvoke(nameof(HideMarker));
        _IsTriggerd = false;
        if (_meshRenderer != null)
        {
            _meshRenderer.sharedMaterial = _originalMaterial;
            _meshRenderer.enabled = _originalMeshEnabled;
        }
        if (_Bolt != null) _Bolt.SetActive(_originalBoltActive);
    }

    /// <summary>Wordt door de GameManager aangeroepen als alle kabels juist zitten.</summary>
    public void Lock()
    {
        _locked = true;
        _IsTriggerd = true;
    }
}
