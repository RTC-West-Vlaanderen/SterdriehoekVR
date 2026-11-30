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

        [Header("Plaatsen")]
        [SerializeField] private Transform[] _infeedSpots;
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
        private Transform[] _onInfeed;
        private Transform _box;
        private int _boxIndex;
        private readonly List<Transform> _inBox = new List<Transform>();

        private void Start()
        {
            if (_arm == null || _parts == null || _parts.Length == 0 || _testSpot == null || _infeedSpots == null
                || _boxes == null || _boxes.Length == 0 || _boxSpot == null || _wallPoint == null) { enabled = false; return; }

            _partRotation = _parts[0].rotation;
            foreach (var p in _parts) { p.gameObject.SetActive(false); _pool.Enqueue(p); }
            _onInfeed = new Transform[_infeedSpots.Length];
            for (int i = 0; i < _infeedSpots.Length; i++) _onInfeed[i] = Spawn(_infeedSpots[i].position);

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
                // volgende motor van de aanvoer
                int from = -1;
                for (int i = 0; i < _onInfeed.Length; i++) if (_onInfeed[i] != null) { from = i; break; }
                if (from < 0) { yield return new WaitForSeconds(0.5f); continue; }

                var part = _onInfeed[from];
                _onInfeed[from] = null;
                yield return Transfer(part, _infeedSpots[from].position, _testSpot.position, _clearance);
                StartCoroutine(Refill(from));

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

        private IEnumerator Refill(int index)
        {
            yield return new WaitForSeconds(2.5f);
            var p = Spawn(_infeedSpots[index].position);
            if (p == null) yield break;
            // nieuwe motor schuift zacht in beeld
            Vector3 full = p.localScale;
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { p.localScale = full * Mathf.SmoothStep(0.2f, 1f, t / 0.5f); yield return null; }
            p.localScale = full;
            _onInfeed[index] = p;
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
