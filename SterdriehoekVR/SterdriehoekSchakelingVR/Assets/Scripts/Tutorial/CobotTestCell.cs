using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Eindcontrole en verpakking van motoren, als decor naast de oefening.
    /// De cobot neemt een motor van de aanvoertafel, test hem op de testtafel
    /// (lampje knippert oranje en wordt groen) en legt de goedgekeurde motor in een
    /// open Motrex-doos. Zit de doos vol, dan sluit de cobot de flappen en schuift de
    /// doos door de opening in de muur naar buiten. Een lege doos komt binnen, de aanvoer
    /// wordt aangevuld en alles gaat gewoon verder.
    /// </summary>
    public class CobotTestCell : MonoBehaviour
    {
        [SerializeField] private CobotArm _arm;
        [Tooltip("Pool van motoren (minstens aanvoerplaatsen + motoren per doos + 1).")]
        [SerializeField] private Transform[] _parts;

        [Header("Aanvoerband")]
        [Tooltip("Punt in de muuropening waar nieuwe motoren de band op komen.")]
        [SerializeField] private Transform _infeedEntry;
        [Tooltip("Einde van de band: hier neemt de cobot de motor.")]
        [SerializeField] private Transform _infeedPick;
        [SerializeField] private float _beltSpeed = 0.22f;
        [SerializeField] private float _queueSpacing = 0.24f;
        [SerializeField] private int _queueLength = 3;

        [Header("Plaatsen")]
        [SerializeField] private Transform _testSpot;

        [Header("Doos")]
        [SerializeField] private Transform[] _boxes;
        [Tooltip("Plaats van de doos op de afvoertafel.")]
        [SerializeField] private Transform _boxSpot;
        [Tooltip("Punt in de muuropening waar dozen binnenkomen en weer vertrekken.")]
        [SerializeField] private Transform _wallPoint;
        [SerializeField] private float _boxSlideSeconds = 2.5f;
        [SerializeField] private float _boxHeight = 0.40f;
        [SerializeField] private float[] _slotOffsets = { -0.18f, 0f, 0.18f };

        [Header("Beweging")]
        [SerializeField] private float _partHeight = 0.16f;
        [SerializeField] private float _clearance = 0.20f;
        [SerializeField] private float _moveSeconds = 1.4f;
        [SerializeField] private float _testSeconds = 3f;
        [SerializeField] private float _flapSeconds = 0.9f;

        [Header("Testlampje en teller")]
        [SerializeField] private Renderer _statusLight;
        [SerializeField] private Color _idle = new Color(0.30f, 0.85f, 0.94f);
        [SerializeField] private Color _busy = new Color(1f, 0.6f, 0.1f);
        [SerializeField] private Color _ok = new Color(0.3f, 1f, 0.4f);
        [SerializeField] private TMP_Text _counter;
        [SerializeField] private string _counterKey = "cell_tested";

        private const float FlapOpenAngle = 110f;

        private Vector3 _tipTarget;
        private Transform _carried;
        private Quaternion _partRotation;
        private MaterialPropertyBlock _mpb;
        private int _tested;

        private readonly Queue<Transform> _pool = new Queue<Transform>();
        private readonly List<Transform> _onBelt = new List<Transform>();
        private Transform _box;
        private int _boxIndex;
        private readonly List<Transform> _inBox = new List<Transform>();

        private void Start()
        {
            if (_arm == null || _parts == null || _parts.Length == 0 || _testSpot == null || _infeedEntry == null || _infeedPick == null
                || _boxes == null || _boxes.Length == 0 || _boxSpot == null || _wallPoint == null) { enabled = false; return; }

            _partRotation = _parts[0].rotation;
            foreach (var p in _parts) { p.gameObject.SetActive(false); _pool.Enqueue(p); }
            // bij de start staat de band al vol, zodat er meteen iets te doen is
            for (int i = 0; i < _queueLength; i++) { var p = Spawn(QueueSlot(i)); if (p != null) _onBelt.Add(p); }

            foreach (var b in _boxes) b.gameObject.SetActive(false);
            _box = _boxes[0];
            _box.SetPositionAndRotation(_boxSpot.position, _boxSpot.rotation);
            SetFlaps(_box, 0f);
            _box.gameObject.SetActive(true);

            _tipTarget = Above(_testSpot.position, _clearance + 0.15f);
            _arm.SetGrip(0f);
            SetLight(_idle);
            UpdateCounter();
            StartCoroutine(Loop());
        }

        private void OnEnable() { LanguageManager.OnLanguageChanged += UpdateCounter; }
        private void OnDisable() { LanguageManager.OnLanguageChanged -= UpdateCounter; }

        private Transform Spawn(Vector3 at)
        {
            if (_pool.Count == 0) return null;
            var p = _pool.Dequeue();
            p.SetParent(transform, true);
            p.SetPositionAndRotation(at, _partRotation);
            p.gameObject.SetActive(true);
            return p;
        }

        private Vector3 Grip(Vector3 spot) { return spot + Vector3.up * (_partHeight * 0.5f); }
        private Vector3 Above(Vector3 spot, float extra) { return spot + Vector3.up * (_partHeight + extra); }
        private Vector3 BoxSlot(int i) { return _box.TransformPoint(new Vector3(_slotOffsets[i], 0.012f, 0f)); }
        private float BoxTop { get { return _box.position.y + _boxHeight; } }

        private IEnumerator Loop()
        {
            int slot = 0;
            while (true)
            {
                // wachten tot de voorste motor aan het einde van de band staat
                while (_onBelt.Count == 0 || (_onBelt[0].position - _infeedPick.position).sqrMagnitude > 0.0001f)
                    yield return null;

                var part = _onBelt[0];
                yield return MoveTo(Above(_infeedPick.position, _clearance));
                yield return MoveTo(Grip(_infeedPick.position));
                yield return Gripper(1f);
                _onBelt.RemoveAt(0);               // de band schuift nu door
                _carried = part;
                yield return MoveTo(Above(_infeedPick.position, _clearance));
                yield return MoveTo(Above(_testSpot.position, _clearance));
                yield return MoveTo(Grip(_testSpot.position));
                _carried = null;
                part.SetPositionAndRotation(_testSpot.position, _partRotation);
                yield return Gripper(0f);
                yield return MoveTo(Above(_testSpot.position, _clearance));

                // testen
                for (float t = 0f; t < _testSeconds; t += Time.deltaTime)
                {
                    SetLight(Mathf.Repeat(t, 0.5f) < 0.25f ? _busy : Color.black);
                    yield return null;
                }
                SetLight(_ok);
                _tested++;
                UpdateCounter();
                yield return new WaitForSeconds(0.6f);

                // in de doos leggen (hoog genoeg boven de rand)
                float extra = BoxTop - _testSpot.position.y + 0.06f;
                yield return Transfer(part, _testSpot.position, BoxSlot(slot), Mathf.Max(_clearance, extra));
                part.SetParent(_box, true);
                _inBox.Add(part);
                SetLight(_idle);
                slot++;

                if (slot >= _slotOffsets.Length)
                {
                    yield return CloseAndShip();
                    slot = 0;
                }
            }
        }

        /// <summary>Plaats i in de wachtrij: 0 = grijpplaats, verder richting muur.</summary>
        private Vector3 QueueSlot(int i)
        {
            Vector3 dir = (_infeedPick.position - _infeedEntry.position).normalized;
            return _infeedPick.position - dir * (_queueSpacing * i);
        }

        /// <summary>
        /// De aanvoerband: motoren rijden aan een vaste snelheid naar hun plaats in de wachtrij.
        /// Is er achteraan plaats, dan komt er een nieuwe motor door de muuropening binnen.
        /// </summary>
        private void UpdateBelt()
        {
            float step = _beltSpeed * Time.deltaTime;
            for (int i = 0; i < _onBelt.Count; i++)
            {
                var p = _onBelt[i];
                p.position = Vector3.MoveTowards(p.position, QueueSlot(i), step);
            }

            if (_onBelt.Count < _queueLength && _pool.Count > 0)
            {
                bool entryFree = _onBelt.Count == 0
                    || Vector3.Distance(_onBelt[_onBelt.Count - 1].position, _infeedEntry.position) > _queueSpacing;
                if (entryFree) { var p = Spawn(_infeedEntry.position); if (p != null) _onBelt.Add(p); }
            }
        }

        private IEnumerator CloseAndShip()
        {
            yield return OperateFlap(true);
            yield return OperateFlap(false);
            yield return MoveTo(Above(_testSpot.position, _clearance + 0.15f));

            // volle doos naar buiten
            var full = _box;
            yield return Slide(full, _boxSpot.position, _wallPoint.position);
            full.gameObject.SetActive(false);
            foreach (var p in _inBox) { p.gameObject.SetActive(false); p.SetParent(transform, true); _pool.Enqueue(p); }
            _inBox.Clear();

            // lege doos komt open binnen
            _boxIndex = (_boxIndex + 1) % _boxes.Length;
            _box = _boxes[_boxIndex];
            SetFlaps(_box, 0f);
            _box.SetPositionAndRotation(_wallPoint.position, _boxSpot.rotation);
            _box.gameObject.SetActive(true);
            yield return Slide(_box, _wallPoint.position, _boxSpot.position);
        }

        private IEnumerator Slide(Transform box, Vector3 from, Vector3 to)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / _boxSlideSeconds)
            {
                box.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            box.position = to;
        }

        private IEnumerator OperateFlap(bool left)
        {
            Vector3 lift = Vector3.up * 0.03f;
            Vector3 start = FlapEdge(left, 0f) + lift;
            yield return MoveTo(start + Vector3.up * 0.12f);
            yield return MoveTo(start);
            yield return Gripper(1f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / _flapSeconds)
            {
                float c = Mathf.SmoothStep(0f, 1f, t);
                SetFlap(_box, left, c);
                _tipTarget = FlapEdge(left, c) + lift;
                yield return null;
            }
            SetFlap(_box, left, 1f);
            _tipTarget = FlapEdge(left, 1f) + lift;
            yield return Gripper(0f);
            yield return MoveTo(_tipTarget + Vector3.up * 0.12f);
        }

        /// <summary>Flappen draaien rond hun lokale Z-as: open = 110 graden naar buiten, dicht = 0.</summary>
        private static void SetFlap(Transform box, bool left, float closed)
        {
            var flap = box.Find(left ? "FlapLeft" : "FlapRight");
            if (flap == null) return;
            float a = Mathf.Lerp(FlapOpenAngle, 0f, closed);
            flap.localRotation = Quaternion.Euler(0f, 0f, left ? a : -a);
        }

        private static void SetFlaps(Transform box, float closed) { SetFlap(box, true, closed); SetFlap(box, false, closed); }

        private Vector3 FlapEdge(bool left, float closed)
        {
            var flap = _box.Find(left ? "FlapLeft" : "FlapRight");
            if (flap == null) return _box.position;
            var plate = flap.Find("Plate");
            float reach = (plate != null ? plate.localScale.x : 0.3f) * 0.85f;
            float a = Mathf.Lerp(FlapOpenAngle, 0f, closed);
            Vector3 local = flap.localPosition + Quaternion.Euler(0f, 0f, left ? a : -a) * new Vector3(left ? reach : -reach, 0f, 0f);
            return _box.TransformPoint(local);
        }

        private IEnumerator Transfer(Transform part, Vector3 from, Vector3 to, float clearance)
        {
            float hop = Mathf.Max(from.y, to.y) - from.y;
            yield return MoveTo(Above(from, _clearance));
            yield return MoveTo(Grip(from));
            yield return Gripper(1f);
            _carried = part;
            yield return MoveTo(Above(from, Mathf.Max(_clearance, hop + clearance)));
            yield return MoveTo(Above(new Vector3(to.x, Mathf.Max(from.y, to.y), to.z), clearance));
            yield return MoveTo(Grip(to));
            _carried = null;
            part.SetPositionAndRotation(to, _partRotation);
            yield return Gripper(0f);
            yield return MoveTo(Above(new Vector3(to.x, Mathf.Max(from.y, to.y), to.z), clearance));
        }

        private IEnumerator MoveTo(Vector3 target)
        {
            Vector3 start = _tipTarget;
            float dur = Mathf.Max(0.35f, _moveSeconds * Mathf.Clamp01(Vector3.Distance(start, target) / 0.9f));
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                _tipTarget = Vector3.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / dur));
                yield return null;
            }
            _tipTarget = target;
            yield return null;
        }

        private IEnumerator Gripper(float to)
        {
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                _arm.SetGrip(to > 0.5f ? t / 0.4f : 1f - t / 0.4f);
                yield return null;
            }
            _arm.SetGrip(to);
        }

        private void Update() { UpdateBelt(); }

        private void LateUpdate()
        {
            _arm.Solve(_tipTarget);
            if (_carried != null)
                _carried.SetPositionAndRotation(_arm.Tip.position - Vector3.up * (_partHeight * 0.5f), _partRotation);
        }

        private void UpdateCounter()
        {
            if (_counter == null) return;
            var lm = LanguageManager.LanguageManagerSingleton;
            string label = lm != null && lm.IsLoaded ? lm.GetTranslation(_counterKey) : "Getest";
            _counter.text = label + "\n<size=150%>" + _tested + "</size>";
        }

        private void SetLight(Color c)
        {
            if (_statusLight == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _statusLight.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", c);
            _mpb.SetColor("_EmissionColor", c * 2f);
            _statusLight.SetPropertyBlock(_mpb);
        }
    }
}
