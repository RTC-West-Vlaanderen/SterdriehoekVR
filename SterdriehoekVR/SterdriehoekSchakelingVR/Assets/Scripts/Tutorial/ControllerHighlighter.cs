using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sterdriehoek.Tutorial
{
    /// <summary>De knoppen op de controllers die kunnen oplichten.</summary>
    [Flags]
    public enum ControllerButtons
    {
        None = 0,
        LeftTrigger = 1 << 0,
        RightTrigger = 1 << 1,
        LeftGrip = 1 << 2,
        RightGrip = 1 << 3,
        LeftStick = 1 << 4,
        RightStick = 1 << 5,
    }

    /// <summary>
    /// Laat de knop die uitgelegd wordt blauw pinken op het controllermodel,
    /// bijvoorbeeld de trekker terwijl de tutorial zegt "druk de trekker in".
    ///
    /// Werkt met het standaard controllermodel van de XR-rig (UniversalController),
    /// waarvan elke knop een apart onderdeel is. De onderdelen worden op naam gezocht,
    /// zodat er in de scene niets ingesteld hoeft te worden.
    /// </summary>
    public class ControllerHighlighter : MonoBehaviour
    {
        private const string ResourceMaterial = "TutorialBlueBlink";

        [Tooltip("Materiaal voor de oplichtende knop. Leeg = Resources/TutorialBlueBlink.")]
        [SerializeField] private Material _highlightMaterial;

        // Per knop: de renderers en hun oorspronkelijke materialen.
        private readonly Dictionary<ControllerButtons, Renderer[]> _parts = new Dictionary<ControllerButtons, Renderer[]>();
        private readonly Dictionary<Renderer, Material[]> _original = new Dictionary<Renderer, Material[]>();
        private ControllerButtons _current = ControllerButtons.None;
        private bool _initialized;

        private static ControllerHighlighter _instance;

        /// <summary>
        /// Geeft de highlighter van de scene terug en maakt er één aan op de XR-rig
        /// als die nog niet bestaat. Zo werkt het ook in scenes waar niets ingesteld is.
        /// </summary>
        public static ControllerHighlighter Instance
        {
            get
            {
                if (_instance != null) return _instance;
                _instance = FindFirstObjectByType<ControllerHighlighter>();
                if (_instance != null) return _instance;

                var origin = FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
                if (origin == null) return null;
                _instance = origin.gameObject.AddComponent<ControllerHighlighter>();
                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance == null) _instance = this;
            Initialize();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void Initialize()
        {
            if (_initialized) return;
            _initialized = true;

            if (_highlightMaterial == null) _highlightMaterial = Resources.Load<Material>(ResourceMaterial);

            Transform left = FindChild(transform, "Left Controller");
            Transform right = FindChild(transform, "Right Controller");

            _parts[ControllerButtons.LeftTrigger] = FindRenderers(left, "Trigger");
            _parts[ControllerButtons.RightTrigger] = FindRenderers(right, "Trigger");
            _parts[ControllerButtons.LeftGrip] = FindRenderers(left, "Bumper");
            _parts[ControllerButtons.RightGrip] = FindRenderers(right, "Bumper");
            _parts[ControllerButtons.LeftStick] = FindRenderers(left, "ThumbStick", "ThumbStick_Base");
            _parts[ControllerButtons.RightStick] = FindRenderers(right, "ThumbStick", "ThumbStick_Base");
        }

        private static Transform FindChild(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        private static Renderer[] FindRenderers(Transform root, params string[] names)
        {
            var list = new List<Renderer>();
            if (root == null) return list.ToArray();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                // Enkel het controllermodel zelf, niet de stralen of tooltips.
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                if (r.GetComponentInParent<Canvas>(true) != null) continue;
                foreach (var n in names)
                {
                    if (r.name == n) { list.Add(r); break; }
                }
            }
            return list.ToArray();
        }

        /// <summary>Laat precies deze knoppen oplichten; alle andere worden weer normaal.</summary>
        public void Show(ControllerButtons buttons)
        {
            Initialize();
            if (buttons == _current) return;
            _current = buttons;

            foreach (var pair in _parts)
            {
                bool on = (buttons & pair.Key) != 0;
                foreach (var r in pair.Value)
                {
                    if (r == null) continue;
                    if (on) Highlight(r);
                    else Restore(r);
                }
            }
        }

        /// <summary>Zet alle knoppen terug naar hun gewone kleur.</summary>
        public void Clear()
        {
            Show(ControllerButtons.None);
        }

        private void Highlight(Renderer r)
        {
            if (_highlightMaterial == null) return;
            if (!_original.ContainsKey(r)) _original[r] = r.sharedMaterials;

            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = _highlightMaterial;
            r.sharedMaterials = mats;
        }

        private void Restore(Renderer r)
        {
            Material[] mats;
            if (_original.TryGetValue(r, out mats))
            {
                r.sharedMaterials = mats;
                _original.Remove(r);
            }
        }
    }
}
