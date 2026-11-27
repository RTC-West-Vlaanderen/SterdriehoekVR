using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Maakt een voorwerp "zwaar": met één hand glijdt het na een ogenblik uit je grip
    /// (met een stevige trilling in de controller), met twee handen kan je het optillen.
    /// Terwijl je het met twee handen draagt, voel je een lichte trilling en volgt het
    /// voorwerp je handen wat trager, zodat het gewicht voelbaar is.
    ///
    /// De trillingen lopen via XRI (OpenXR), en werken dus op zowel Pico als Meta Quest.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class HeavyTwoHandGrab : MonoBehaviour
    {
        [Header("Eén hand")]
        [Tooltip("Hoe lang (s) je het met één hand kan vasthouden voor het uit je grip glijdt.")]
        [SerializeField] private float _oneHandSlipTime = 0.35f;
        [SerializeField] private float _slipAmplitude = 0.9f;
        [SerializeField] private float _slipDuration = 0.25f;

        [Header("Twee handen")]
        [SerializeField] private float _carryAmplitude = 0.18f;
        [SerializeField] private float _carryInterval = 0.25f;
        [Tooltip("Hoe traag het voorwerp je handen volgt (hoger = lichter).")]
        [SerializeField] private float _heavySmoothing = 4f;

        /// <summary>Wordt afgevuurd als iemand het met één hand probeert op te tillen.</summary>
        public event Action OneHandAttempt;

        /// <summary>True zolang het met twee handen vastgehouden wordt.</summary>
        public bool HeldWithTwoHands { get { return _grab != null && _grab.interactorsSelecting.Count >= 2; } }

        private XRGrabInteractable _grab;
        private float _oneHandSince = -1f;
        private float _nextCarryPulse;

        private void Awake()
        {
            _grab = GetComponent<XRGrabInteractable>();
            _grab.selectMode = InteractableSelectMode.Multiple;   // twee handen tegelijk toelaten
            _grab.smoothPosition = true;
            _grab.smoothPositionAmount = _heavySmoothing;
            _grab.smoothRotation = true;
            _grab.smoothRotationAmount = _heavySmoothing;
        }

        private void OnEnable()
        {
            _grab.selectEntered.AddListener(OnSelectEntered);
            _grab.selectExited.AddListener(OnSelectExited);
        }

        private void OnDisable()
        {
            _grab.selectEntered.RemoveListener(OnSelectEntered);
            _grab.selectExited.RemoveListener(OnSelectExited);
        }

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            int hands = _grab.interactorsSelecting.Count;
            if (hands == 1) _oneHandSince = Time.time;
            else
            {
                _oneHandSince = -1f;
                // stevige "klik" in beide handen: nu heb je hem echt vast
                Pulse(0.5f, 0.12f);
            }
        }

        private void OnSelectExited(SelectExitEventArgs args)
        {
            _oneHandSince = _grab.interactorsSelecting.Count == 1 ? Time.time : -1f;
        }

        private void Update()
        {
            int hands = _grab.interactorsSelecting.Count;

            if (hands == 1 && _oneHandSince >= 0f && Time.time - _oneHandSince >= _oneHandSlipTime)
            {
                // Te zwaar voor één hand: het glijdt uit je grip.
                _oneHandSince = -1f;
                var interactor = _grab.interactorsSelecting[0];
                Pulse(interactor, _slipAmplitude, _slipDuration);
                if (_grab.interactionManager != null)
                    _grab.interactionManager.SelectExit(interactor, _grab);
                if (OneHandAttempt != null) OneHandAttempt();
            }
            else if (hands >= 2 && Time.time >= _nextCarryPulse)
            {
                // Zacht, aanhoudend gewicht voelen tijdens het dragen.
                _nextCarryPulse = Time.time + _carryInterval;
                Pulse(_carryAmplitude, _carryInterval * 0.9f);
            }
        }

        private void Pulse(float amplitude, float duration)
        {
            var list = new List<IXRSelectInteractor>(_grab.interactorsSelecting);
            foreach (var i in list) Pulse(i, amplitude, duration);
        }

        private static void Pulse(IXRSelectInteractor interactor, float amplitude, float duration)
        {
            var input = interactor as XRBaseInputInteractor;
            if (input != null) input.SendHapticImpulse(amplitude, duration);
        }
    }
}
