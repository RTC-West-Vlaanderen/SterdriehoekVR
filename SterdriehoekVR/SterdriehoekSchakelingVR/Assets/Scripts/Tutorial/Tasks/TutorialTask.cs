using System;
using UnityEngine;
using UnityEngine.UI;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Een kleine opdracht die de leerling in de tutorialruimte uitvoert voor hij
    /// naar de volgende stap mag. Elke soort opdracht is een afgeleide klasse; de
    /// TutorialManager start ze en wacht tot ze voltooid zijn.
    /// </summary>
    public abstract class TutorialTask : MonoBehaviour
    {
        [Header("Zichtbaarheid")]
        [Tooltip("Objecten die enkel zichtbaar zijn zolang deze opdracht loopt.")]
        [SerializeField] private GameObject[] _showWhileActive = new GameObject[0];

        [Header("Blauw pinken")]
        [Tooltip("Renderers die blauw pinken tot de opdracht voltooid is.")]
        [SerializeField] private Renderer[] _blinkRenderers = new Renderer[0];

        [Tooltip("UI-onderdelen (knoppen, invulvakken) die blauw pinken tot de opdracht voltooid is.")]
        [SerializeField] private Graphic[] _blinkGraphics = new Graphic[0];

        [Tooltip("Materiaal voor de pinkende objecten. Leeg = Resources/TutorialBlueBlink.")]
        [SerializeField] private Material _blinkMaterial;

        [Tooltip("Materiaal voor UI-onderdelen. Leeg = Resources/TutorialBlueBlinkUI.")]
        [SerializeField] private Material _blinkMaterialUI;

        [Tooltip("Materiaal zodra de opdracht gelukt is (bv. groen). Leeg = Resources/TutorialDone.")]
        [SerializeField] private Material _doneMaterial;

        [Tooltip("Aan = na het lukken krijgen de objecten hun gewone uitzicht terug in plaats van groen te kleuren " +
                 "(handig voor echte voorwerpen zoals een motor).")]
        [SerializeField] private bool _restoreOriginalWhenDone;

        /// <summary>True zodra de leerling de opdracht uitgevoerd heeft.</summary>
        public bool IsComplete { get; private set; }

        /// <summary>
        /// Optionele key uit languageData.json die tijdelijk de opdrachttekst vervangt,
        /// bijvoorbeeld "probeer opnieuw". Null = de gewone opdrachttekst.
        /// </summary>
        public string StatusKey { get; protected set; }

        /// <summary>Wordt afgevuurd als de opdracht voltooid is of de status verandert.</summary>
        public event Action Changed;

        public bool IsRunning { get; private set; }

        private Material[][] _originalRenderers;
        private Material[] _originalGraphics;

        public void Begin()
        {
            IsRunning = true;
            foreach (var go in _showWhileActive) if (go != null) go.SetActive(true);
            if (!IsComplete) ApplyBlink();
            OnBegin();
        }

        /// <summary>Stopt de opdracht en verbergt haar objecten. Mag ook aangeroepen worden als ze nog niet liep.</summary>
        public void End()
        {
            if (IsRunning)
            {
                IsRunning = false;
                OnEnd();
            }
            foreach (var go in _showWhileActive) if (go != null) go.SetActive(false);
        }

        protected virtual void OnBegin() { }
        protected virtual void OnEnd() { }

        /// <summary>Roep dit aan vanuit de afgeleide klasse als de opdracht gelukt is.</summary>
        protected void Complete()
        {
            if (IsComplete) return;
            IsComplete = true;
            StatusKey = null;
            ApplyDone();
            RaiseChanged();
        }

        protected void RaiseChanged()
        {
            if (Changed != null) Changed();
        }

        private void ApplyBlink()
        {
            if (_blinkMaterial == null) _blinkMaterial = Resources.Load<Material>("TutorialBlueBlink");
            if (_blinkMaterialUI == null) _blinkMaterialUI = Resources.Load<Material>("TutorialBlueBlinkUI");

            if (_originalRenderers == null)
            {
                _originalRenderers = new Material[_blinkRenderers.Length][];
                for (int i = 0; i < _blinkRenderers.Length; i++)
                    if (_blinkRenderers[i] != null) _originalRenderers[i] = _blinkRenderers[i].sharedMaterials;
            }
            if (_originalGraphics == null)
            {
                _originalGraphics = new Material[_blinkGraphics.Length];
                for (int i = 0; i < _blinkGraphics.Length; i++)
                    if (_blinkGraphics[i] != null) _originalGraphics[i] = _blinkGraphics[i].material;
            }

            foreach (var r in _blinkRenderers) SetAll(r, _blinkMaterial);
            if (_blinkMaterialUI != null)
                foreach (var g in _blinkGraphics) if (g != null) g.material = _blinkMaterialUI;
        }

        private void ApplyDone()
        {
            if (_doneMaterial == null && !_restoreOriginalWhenDone) _doneMaterial = Resources.Load<Material>("TutorialDone");

            for (int i = 0; i < _blinkRenderers.Length; i++)
            {
                var r = _blinkRenderers[i];
                if (r == null) continue;
                if (_doneMaterial != null && !_restoreOriginalWhenDone) SetAll(r, _doneMaterial);
                else if (_originalRenderers != null && _originalRenderers[i] != null) r.sharedMaterials = _originalRenderers[i];
            }
            for (int i = 0; i < _blinkGraphics.Length; i++)
            {
                var g = _blinkGraphics[i];
                if (g == null) continue;
                g.material = _originalGraphics != null ? _originalGraphics[i] : null;
            }
        }

        private static void SetAll(Renderer r, Material m)
        {
            if (r == null || m == null) return;
            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = m;
            r.sharedMaterials = mats;
        }
    }
}
