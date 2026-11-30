using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Samples.SpatialKeyboard;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Zorgt dat het virtuele toetsenbord overal in de app goed zichtbaar is:
    /// - het opent iets onder ooghoogte recht voor de leerling (niet laag bij de buik);
    /// - het tekent altijd bovenop alles, zodat geen paneel, tafel of machine het verbergt;
    /// - als de leerling wegkijkt, schuift het opnieuw in beeld.
    /// Hangt naast de GlobalNonNativeKeyboard (het toetsenbordbeheer) in elke scene.
    /// </summary>
    [RequireComponent(typeof(GlobalNonNativeKeyboard))]
    public class KeyboardPresenter : MonoBehaviour
    {
        [Tooltip("Plaats t.o.v. het hoofd: x = opzij, y = omhoog/omlaag, z = vooruit (meter).")]
        [SerializeField] private Vector3 _offset = new Vector3(0f, -0.28f, 0.5f);

        [Tooltip("Hoe ver je mag wegkijken voor het toetsenbord opnieuw voor je geplaatst wordt (cos van de hoek).")]
        [SerializeField] private float _facingThreshold = 0.35f;

        [Tooltip("UI-materiaal dat altijd bovenop tekent. Leeg = Resources/KeyboardOnTopUI.")]
        [SerializeField] private Material _onTopUI;

        [Tooltip("Tekstmateriaal (TextMeshPro overlay) dat altijd bovenop tekent. Leeg = Resources/KeyboardOnTopText.")]
        [SerializeField] private Material _onTopText;

        private GlobalNonNativeKeyboard _manager;
        private XRKeyboard _styled;
        private readonly Dictionary<Material, Material> _textCache = new Dictionary<Material, Material>();

        private void Awake()
        {
            _manager = GetComponent<GlobalNonNativeKeyboard>();
            _manager.keyboardOffset = _offset;
            _manager.repositionOutOfViewKeyboardOnOpen = true;
            _manager.facingKeyboardThreshold = _facingThreshold;
            if (_manager.cameraTransform == null && Camera.main != null) _manager.cameraTransform = Camera.main.transform;

            if (_onTopUI == null) _onTopUI = Resources.Load<Material>("KeyboardOnTopUI");
            if (_onTopText == null) _onTopText = Resources.Load<Material>("KeyboardOnTopText");
        }

        private void LateUpdate()
        {
            var kb = _manager.keyboard;
            if (kb == null) return;
            if (kb != _styled) { MakeAlwaysOnTop(kb); _styled = kb; }
        }

        private void MakeAlwaysOnTop(XRKeyboard kb)
        {
            foreach (var canvas in kb.GetComponentsInChildren<Canvas>(true))
            {
                canvas.overrideSorting = true;
                canvas.sortingOrder = 1000;
            }

            foreach (var g in kb.GetComponentsInChildren<Graphic>(true))
            {
                var tmp = g as TMP_Text;
                if (tmp != null) tmp.fontMaterial = TextOnTop(tmp.fontSharedMaterial);
                else if (_onTopUI != null) g.material = _onTopUI;
            }
        }

        /// <summary>Kopie van het tekstmateriaal met de overlay-variant van de TMP-shader.</summary>
        private Material TextOnTop(Material source)
        {
            if (source == null || _onTopText == null) return source;
            Material m;
            if (_textCache.TryGetValue(source, out m)) return m;
            m = new Material(source) { name = source.name + " (vooraan)" };
            m.shader = _onTopText.shader;
            m.renderQueue = 4001;
            _textCache[source] = m;
            return m;
        }
    }
}
