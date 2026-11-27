using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Opdracht "voorwerpen vastnemen": neem het blauwe blokje vast en zet het
    /// op het blauwe vak. Gelukt zodra het blokje losgelaten is boven het vak.
    /// Valt het blokje van de tafel, dan komt het vanzelf terug.
    /// </summary>
    public class GrabPlaceTask : TutorialTask
    {
        [SerializeField] private XRGrabInteractable _item;

        [Tooltip("Het vak waar het blokje op moet. De grootte van de collider bepaalt het doelgebied.")]
        [SerializeField] private Collider _targetZone;

        [Tooltip("Onder deze hoogte (in meter) wordt het blokje teruggezet.")]
        [SerializeField] private float _resetBelowY = 0.2f;

        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private bool _homeStored;

        private void Awake()
        {
            StoreHome();
        }

        private void StoreHome()
        {
            if (_homeStored || _item == null) return;
            _homePosition = _item.transform.position;
            _homeRotation = _item.transform.rotation;
            _homeStored = true;
        }

        [Tooltip("Key uit languageData.json die verschijnt als het voorwerp met één hand opgetild wordt.")]
        [SerializeField] private string _twoHandsKey = "tut_task_twohands";

        private HeavyTwoHandGrab _heavy;

        protected override void OnBegin()
        {
            StoreHome();
            _heavy = _item != null ? _item.GetComponent<HeavyTwoHandGrab>() : null;
            if (_heavy != null) _heavy.OneHandAttempt += OnOneHand;
        }

        protected override void OnEnd()
        {
            if (_heavy != null) _heavy.OneHandAttempt -= OnOneHand;
        }

        private void OnOneHand()
        {
            if (IsComplete) return;
            StatusKey = _twoHandsKey;
            RaiseChanged();
        }

        private void Update()
        {
            if (!IsRunning || _item == null) return;

            if (!_item.isSelected && _item.transform.position.y < _resetBelowY) ResetItem();
            if (IsComplete || _targetZone == null) return;

            // Zodra de leerling het met twee handen vasthoudt, verdwijnt de waarschuwing weer.
            if (StatusKey != null && _heavy != null && _heavy.HeldWithTwoHands)
            {
                StatusKey = null;
                RaiseChanged();
            }

            if (!_item.isSelected && IsAboveZone(_item.transform.position)) Complete();
        }

        private bool IsAboveZone(Vector3 p)
        {
            Bounds b = _targetZone.bounds;
            // Hoogte ruim nemen: het blokje mag gewoon op of net boven het vak liggen.
            return p.x >= b.min.x && p.x <= b.max.x
                && p.z >= b.min.z && p.z <= b.max.z
                && p.y >= b.min.y - 0.05f && p.y <= b.max.y + 0.25f;
        }

        private void ResetItem()
        {
            // Via de rigidbody verplaatsen: met interpolatie zou een gewone
            // transform-wijziging meteen weer overschreven worden.
            var rb = _item.GetComponent<Rigidbody>();
            if (rb != null)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.position = _homePosition;
                rb.rotation = _homeRotation;
            }
            _item.transform.SetPositionAndRotation(_homePosition, _homeRotation);
        }
    }
}
