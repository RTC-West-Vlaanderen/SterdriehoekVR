using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class ConnectorScript : MonoBehaviour
{
    [SerializeField] private MeshRenderer _meshRenderer;
    [SerializeField] private Material _material;
    [SerializeField] private string _NeededName = "connector";
    [SerializeField] private GameObject _Bolt;
    [SerializeField] private bool _WrongConnector = false;

    // This script checks if the player has entered the fuse box area
    private bool _IsTriggerd = false;
    private XRGrabInteractable _grabInteractable;
    private bool _connectorInTrigger = false;
    private Material _originalMaterial;
    private bool _locked = false;

    private XRSocketInteractor _socket;

    [Tooltip("Hoogte van het vinkje/kruis boven de klem (m).")]
    [SerializeField] private float _markHeight = 0.06f;
    private GameObject _mark;

    private void Awake()
    {
        if (_meshRenderer != null) _originalMaterial = _meshRenderer.sharedMaterial;

        // De trigger is zelf een XR-socket die de brug vastklikt. Zodra de socket de brug
        // vastheeft, kleurt de socket groen (juist) of rood (fout).
        _socket = GetComponent<XRSocketInteractor>();
        if (_socket != null)
        {
            _socket.selectEntered.AddListener(OnSocketSelected);
            _socket.selectExited.AddListener(OnSocketReleased);
        }
    }

    private void OnSocketSelected(SelectEnterEventArgs args)
    {
        var go = (args.interactableObject as Component)?.gameObject;
        if (go == null || !go.CompareTag(_NeededName)) return;
        if (!_IsTriggerd) ActivateConnector();
    }

    private void OnSocketReleased(SelectExitEventArgs args)
    {
        if (_locked || !_IsTriggerd) return;
        _IsTriggerd = false;
        if (_meshRenderer != null && _originalMaterial != null)
            _meshRenderer.sharedMaterial = _originalMaterial;
        Sterdriehoek.Tutorial.FeedbackMarks.HideWorld(_mark);
    }

    /// <summary>Wordt de brug vastgehouden door een hand (niet door deze socket)?</summary>
    private bool HeldByHand(XRGrabInteractable grab)
    {
        if (grab == null || !grab.isSelected) return false;
        foreach (var i in grab.interactorsSelecting)
            if (!(i is XRSocketInteractor)) return true;
        return false;
    }

    /// <summary>Wordt door de GameManager aangeroepen als alle bruggen juist zitten (resetten niet meer mogelijk).</summary>
    public void Lock()
    {
        _locked = true;
    }


    public bool IsTriggerd
    {
        get { return _IsTriggerd; }
        set
        {
            if (value != _IsTriggerd)
            {
                _IsTriggerd = value;
                if (_IsTriggerd)
                    Debug.Log("CableTriggerScript: Triggered");
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag(_NeededName))
        {
            _connectorInTrigger = true;
            
            // Get the XRGrabInteractable component
            if (_grabInteractable == null)
            {
                _grabInteractable = other.GetComponent<XRGrabInteractable>();
                
                if (_grabInteractable == null)
                {
                    _grabInteractable = other.GetComponentInParent<XRGrabInteractable>();
                }
            }

            // Subscribe to selection events if we found the component
            if (_grabInteractable != null)
            {
                _grabInteractable.selectExited.AddListener(OnConnectorReleased);
            }

            Debug.Log("Connector entered trigger zone: " + _NeededName);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.gameObject.CompareTag(_NeededName) && !_IsTriggerd)
        {
            // Check if connector is not being grabbed
            bool isBeingGrabbed = HeldByHand(_grabInteractable);

            if (!isBeingGrabbed)
            {
                ActivateConnector();
            }
        }
    }

private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.CompareTag(_NeededName))
        {
            _connectorInTrigger = false;
            
            // Unsubscribe from events
            if (_grabInteractable != null)
            {
                _grabInteractable.selectExited.RemoveListener(OnConnectorReleased);
                _grabInteractable = null;
            }

            // Brug weggehaald: feedback (rood/groen) en telling terugzetten zodat de leerling opnieuw kan proberen.
            // Zit de brug nog vast in deze socket, dan is ze niet weggehaald.
            bool stillInSocket = _socket != null && _socket.hasSelection;
            if (!_locked && _IsTriggerd && !stillInSocket)
            {
                _IsTriggerd = false;
                if (_meshRenderer != null && _originalMaterial != null)
                    _meshRenderer.sharedMaterial = _originalMaterial;
        Sterdriehoek.Tutorial.FeedbackMarks.HideWorld(_mark);
            }

            Debug.Log("Connector exited trigger zone");
        }
    }

    private void OnConnectorReleased(SelectExitEventArgs args)
    {
        // Check if connector is still in trigger when released
        if (_connectorInTrigger && !_IsTriggerd)
        {
            Debug.Log("Connector released in trigger zone");
            ActivateConnector();
        }
    }

    private void ActivateConnector()
    {
        _IsTriggerd = true;
        Debug.Log("CableTriggerScript: Activated " + _NeededName + " | Wrong: " + _WrongConnector);
        
        if (_meshRenderer != null && _material != null)
        {
            _meshRenderer.sharedMaterial = _material;
            _meshRenderer.enabled = true;
        }
        if (_Bolt != null) _Bolt.SetActive(true);

        // naast de kleur ook een symbool: vinkje = correct, kruis = niet correct
        _mark = Sterdriehoek.Tutorial.FeedbackMarks.ShowWorld(transform, !_WrongConnector, _mark, Vector3.up * _markHeight);
    }

    private void OnDestroy()
    {
        if (_mark != null) Destroy(_mark);
        // Clean up event listeners
        if (_grabInteractable != null)
        {
            _grabInteractable.selectExited.RemoveListener(OnConnectorReleased);
        }
    }
}