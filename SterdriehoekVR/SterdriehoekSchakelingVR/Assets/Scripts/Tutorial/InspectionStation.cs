using System.Collections;
using TMPro;
using UnityEngine;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Slimme camera boven de lopende band. Elke motor die eronder passeert wordt
    /// "geanalyseerd": er verschijnt een cyaan kader rond de motor, de scanstraal
    /// licht op en het scherm toont het resultaat. Puur decor voor de tutorialruimte.
    /// </summary>
    public class InspectionStation : MonoBehaviour
    {
        [Header("Uitzicht")]
        [Tooltip("Materiaal voor het kader rond de gescande motor.")]
        [SerializeField] private Material _frameMaterial;
        [SerializeField] private float _frameThickness = 0.012f;
        [SerializeField] private float _frameSeconds = 1.1f;

        [Tooltip("De lichtstraal onder de camera; wordt feller tijdens een scan.")]
        [SerializeField] private Renderer _beam;
        [SerializeField] private Color _beamIdle = new Color(0.10f, 0.35f, 0.40f, 1f);
        [SerializeField] private Color _beamScan = new Color(0.35f, 0.95f, 1.00f, 1f);

        [Header("Scherm")]
        [SerializeField] private TMP_Text _motorLine;
        [SerializeField] private TMP_Text _resultLine;
        [SerializeField] private TMP_Text _countLine;

        [Header("Teksten (keys uit languageData.json)")]
        [SerializeField] private string _keyMotor = "insp_motor";
        [SerializeField] private string _keyScanning = "insp_scanning";
        [SerializeField] private string _keyResult = "insp_result_ok";
        [SerializeField] private string _keyCount = "insp_count";

        private Transform[] _edges;
        private int _lastId;
        private int _checked;
        private bool _scanning;
        private MaterialPropertyBlock _block;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            BuildFrame();
            SetBeam(_beamIdle);
        }

        private void OnEnable() { LanguageManager.OnLanguageChanged += Refresh; Refresh(); }
        private void OnDisable() { LanguageManager.OnLanguageChanged -= Refresh; }

        /// <summary>Wordt opgeroepen door de productielijn als een motor onder de camera komt.</summary>
        public void Scan(Transform motor, int motorId)
        {
            if (motor == null) return;
            _lastId = motorId;
            _checked++;
            StopAllCoroutines();
            StartCoroutine(ScanRoutine(motor));
        }

        private IEnumerator ScanRoutine(Transform motor)
        {
            _scanning = true;
            Refresh();
            SetBeam(_beamScan);
            SetFrameVisible(true);

            float t = 0f;
            while (t < _frameSeconds && motor != null && motor.gameObject.activeInHierarchy)
            {
                FitFrame(motor);
                t += Time.deltaTime;
                yield return null;
            }

            SetFrameVisible(false);
            SetBeam(_beamIdle);
            _scanning = false;
            Refresh();
        }

        private void Refresh()
        {
            if (_motorLine != null) _motorLine.text = _lastId > 0 ? Format(_keyMotor, _lastId) : "";
            if (_resultLine != null) _resultLine.text = _lastId > 0 ? Translate(_scanning ? _keyScanning : _keyResult) : "";
            if (_countLine != null) _countLine.text = Format(_keyCount, _checked);
        }

        private static string Translate(string key)
        {
            var lm = LanguageManager.LanguageManagerSingleton;
            if (lm == null || !lm.IsLoaded) return key;
            return lm.GetTranslation(key);
        }

        private static string Format(string key, int value)
        {
            return Translate(key).Replace("{0}", value.ToString());
        }

        private void SetBeam(Color c)
        {
            if (_beam == null) return;
            _beam.GetPropertyBlock(_block);
            _block.SetColor("_BaseColor", c);
            _beam.SetPropertyBlock(_block);
        }

        // ---- Kader rond de motor: twaalf dunne ribben ----

        private void BuildFrame()
        {
            _edges = new Transform[12];
            for (int i = 0; i < 12; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name = "ScanEdge";
                Destroy(g.GetComponent<Collider>());
                var r = g.GetComponent<Renderer>();
                if (_frameMaterial != null) r.sharedMaterial = _frameMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                g.transform.SetParent(transform, false);
                g.SetActive(false);
                _edges[i] = g.transform;
            }
        }

        private void SetFrameVisible(bool on)
        {
            if (_edges == null) return;
            foreach (var e in _edges) if (e != null) e.gameObject.SetActive(on);
        }

        private void FitFrame(Transform motor)
        {
            var renderers = motor.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            b.Expand(0.04f);

            Vector3 c = b.center, e = b.extents;
            float th = _frameThickness;
            int k = 0;
            // 4 ribben langs X, 4 langs Y, 4 langs Z
            for (int sy = -1; sy <= 1; sy += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    Place(k++, c + new Vector3(0, sy * e.y, sz * e.z), new Vector3(b.size.x + th, th, th));
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    Place(k++, c + new Vector3(sx * e.x, 0, sz * e.z), new Vector3(th, b.size.y + th, th));
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    Place(k++, c + new Vector3(sx * e.x, sy * e.y, 0), new Vector3(th, th, b.size.z + th));
        }

        private void Place(int i, Vector3 pos, Vector3 size)
        {
            var t = _edges[i];
            t.SetPositionAndRotation(pos, Quaternion.identity);
            Vector3 ps = t.parent != null ? t.parent.lossyScale : Vector3.one;
            t.localScale = new Vector3(size.x / ps.x, size.y / ps.y, size.z / ps.z);
        }
    }
}
