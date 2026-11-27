using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// De productielijn in de tutorialruimte, van begin tot einde:
    /// 1. motoren komen uit de ingang op de lopende band;
    /// 2. onder de camera worden ze geïnspecteerd;
    /// 3. aan het einde neemt de cobot de motor op en zet hem in een doos;
    /// 4. de doos gaat dicht en rijdt naar de verzendopening in de muur.
    /// Puur decor: de leerling hoeft er niets mee te doen.
    /// </summary>
    public class MotorLine : MonoBehaviour
    {
        [Header("Lopende band")]
        [Tooltip("Begin van de band (binnen in de ingang). De Y-waarde is de hoogte van het bandoppervlak.")]
        [SerializeField] private Transform _beltStart;
        [Tooltip("Plaats waar de voorste motor stopt en wacht op de cobot.")]
        [SerializeField] private Transform _pickStop;
        [SerializeField] private GameObject _motorPrefab;
        [SerializeField] private Vector3 _motorEuler = new Vector3(0f, 90f, 0f);
        [SerializeField] private float _speed = 0.35f;
        [SerializeField] private float _spacing = 0.9f;
        [SerializeField] private float _spawnInterval = 5f;
        [SerializeField] private int _poolSize = 6;

        [Header("Inspectie")]
        [SerializeField] private InspectionStation _inspection;
        [Tooltip("Plaats van de camera langs de band.")]
        [SerializeField] private Transform _inspectionPoint;

        [Header("Inpakken")]
        [SerializeField] private CobotArm _cobot;
        [SerializeField] private Transform _cobotRest;
        [SerializeField] private float _gripDepth = 0.06f;
        [SerializeField] private float _approachHeight = 0.22f;
        [SerializeField] private float _moveSeconds = 1.0f;

        [Header("Dozen")]
        [SerializeField] private GameObject _boxPrefab;
        [Tooltip("Plaats in de aanvoeropening waar lege dozen binnenkomen (achter de muur).")]
        [SerializeField] private Transform _boxInfeed;
        [Tooltip("Plaats waar een lege doos klaarstaat. De Y-waarde is de bodem van de doos.")]
        [SerializeField] private Transform _boxSpot;
        [Tooltip("Tussenpunten van de afvoerband, in volgorde. Mag leeg zijn.")]
        [SerializeField] private Transform[] _shipPath = new Transform[0];
        [Tooltip("Plaats in de verzendopening waar de doos verdwijnt.")]
        [SerializeField] private Transform _shipPoint;
        [SerializeField] private float _boxSpeed = 0.45f;
        [SerializeField] private float _boxInnerFloor = 0.02f;
        [Tooltip("Hoogte van de doos; de motor gaat eerst hier ruim boven voor hij zakt.")]
        [SerializeField] private float _boxHeight = 0.40f;
        [Tooltip("Hoe lang het openen of sluiten van één flap duurt.")]
        [SerializeField] private float _flapSeconds = 0.9f;
        [Tooltip("Hoogte van het grijperpunt boven de flaprand.")]
        [SerializeField] private float _flapGripHeight = 0.02f;
        [Tooltip("Hoeveel ruimte er tussen de onderkant van de motor en de doosrand zit voor de cobot zakt.")]
        [SerializeField] private float _boxClearance = 0.30f;

        [Header("Teller op het productiescherm")]
        [SerializeField] private TMP_Text _counter;
        [SerializeField] private int _countStart = 128;
        [SerializeField] private int _countTarget = 150;

        private class Motor
        {
            public Transform t;
            public float s;        // afstand vanaf het begin van de band
            public int id;
            public bool inspected;
        }

        private readonly List<Motor> _onBelt = new List<Motor>();   // [0] = voorste motor
        private readonly Queue<Transform> _freeMotors = new Queue<Transform>();
        private readonly Queue<Transform> _freeBoxes = new Queue<Transform>();
        private Transform _readyBox;
        private float _nextSpawn;
        private int _nextId;
        private int _count;

        private Vector3 _dir;
        private float _stopS;
        private float _inspectS;

        private void Start()
        {
            Vector3 a = _beltStart.position, b = _pickStop.position;
            Vector3 flat = b - a; flat.y = 0f;
            _stopS = flat.magnitude;
            _dir = flat.normalized;
            _inspectS = _inspectionPoint != null ? Vector3.Dot(_inspectionPoint.position - a, _dir) : -1f;

            for (int i = 0; i < _poolSize; i++)
            {
                var m = Instantiate(_motorPrefab, transform);
                m.name = "Motor " + (i + 1);
                m.SetActive(false);
                _freeMotors.Enqueue(m.transform);
            }
            for (int i = 0; i < 4; i++)
            {
                var bx = Instantiate(_boxPrefab, transform);
                bx.name = "Doos " + (i + 1);
                bx.SetActive(false);
                _freeBoxes.Enqueue(bx.transform);
            }

            _count = _countStart;
            _nextId = _countStart + 1;
            UpdateCounter();

            // Meteen een paar motoren op de band zodat de lijn niet leeg begint.
            for (float s = _stopS - 0.05f; s > 0.4f && _freeMotors.Count > 1; s -= _spacing * 1.6f) Spawn(s, s > _inspectS);
            _nextSpawn = Time.time + _spawnInterval;

            StartCoroutine(PrepareBox());
            StartCoroutine(CobotLoop());
        }

        // ---------------- Band ----------------

        private void Spawn(float s, bool alreadyInspected)
        {
            if (_freeMotors.Count == 0) return;
            var t = _freeMotors.Dequeue();
            t.SetParent(transform, true);
            t.gameObject.SetActive(true);
            var m = new Motor { t = t, s = s, id = _nextId++, inspected = alreadyInspected };
            _onBelt.Add(m);
            _onBelt.Sort((x, y) => y.s.CompareTo(x.s));
            Place(m);
        }

        private void Place(Motor m)
        {
            m.t.SetPositionAndRotation(_beltStart.position + _dir * m.s, Quaternion.LookRotation(_dir) * Quaternion.Euler(_motorEuler));
        }

        private void Update()
        {
            float step = _speed * Time.deltaTime;
            for (int i = 0; i < _onBelt.Count; i++)
            {
                var m = _onBelt[i];
                float limit = i == 0 ? _stopS : _onBelt[i - 1].s - _spacing;
                m.s = Mathf.Min(m.s + step, Mathf.Max(m.s, limit));
                Place(m);

                if (!m.inspected && _inspectS > 0f && m.s >= _inspectS)
                {
                    m.inspected = true;
                    if (_inspection != null) _inspection.Scan(m.t, m.id);
                }
            }

            bool roomAtStart = _onBelt.Count == 0 || _onBelt[_onBelt.Count - 1].s > _spacing;
            if (Time.time >= _nextSpawn && roomAtStart && _freeMotors.Count > 0)
            {
                Spawn(0f, false);
                _nextSpawn = Time.time + _spawnInterval;
            }
        }

        // ---------------- Dozen ----------------

        private IEnumerator PrepareBox()
        {
            while (_freeBoxes.Count == 0) yield return null;
            var box = _freeBoxes.Dequeue();
            box.SetParent(transform, true);
            box.localScale = Vector3.one;
            SetFlaps(box, 1f);   // lege dozen komen dicht binnen; de cobot doet ze open

            // Een lege doos komt altijd van dezelfde plek: via de aanvoerband door de muur.
            Vector3 from = _boxInfeed != null ? _boxInfeed.position : _boxSpot.position;
            box.SetPositionAndRotation(from, _boxSpot.rotation);
            box.gameObject.SetActive(true);
            yield return Travel(box, new[] { _boxSpot.position });
            _readyBox = box;
        }

        private IEnumerator ShipBox(Transform box, Transform motor)
        {
            _count = _count >= _countTarget ? _countStart : _count + 1;
            UpdateCounter();

            // Over de afvoerband naar de verzending. Zodra de volle doos van de inpakplaats
            // af is, mag de volgende lege doos binnenkomen.
            var path = new List<Vector3>();
            foreach (var p in _shipPath) if (p != null) path.Add(p.position);
            path.Add(_shipPoint.position);
            Vector3 spot = _boxSpot.position;
            bool nextRequested = false;
            var travel = Travel(box, path.ToArray());
            while (travel.MoveNext())
            {
                if (!nextRequested && Vector3.Distance(box.position, spot) > 0.75f)
                {
                    nextRequested = true;
                    StartCoroutine(PrepareBox());
                }
                yield return travel.Current;
            }
            if (!nextRequested) StartCoroutine(PrepareBox());

            motor.gameObject.SetActive(false);
            motor.SetParent(transform, true);
            _freeMotors.Enqueue(motor);
            box.gameObject.SetActive(false);
            _freeBoxes.Enqueue(box);
        }

        /// <summary>Schuift de doos met bandsnelheid langs de opgegeven punten.</summary>
        private IEnumerator Travel(Transform box, Vector3[] points)
        {
            foreach (var target in points)
            {
                while ((box.position - target).sqrMagnitude > 0.00001f)
                {
                    box.position = Vector3.MoveTowards(box.position, target, _boxSpeed * Time.deltaTime);
                    yield return null;
                }
            }
        }

        private const float FlapOpenAngle = 110f;

        private static void SetFlaps(Transform box, float closed)
        {
            SetFlap(box, true, closed);
            SetFlap(box, false, closed);
        }

        /// <summary>Flappen draaien rond hun lokale Z-as: open = 110 graden naar buiten, dicht = 0.</summary>
        private static void SetFlap(Transform box, bool left, float closed)
        {
            var flap = box.Find(left ? "FlapLeft" : "FlapRight");
            if (flap == null) return;
            float a = Mathf.Lerp(FlapOpenAngle, 0f, closed);
            flap.localRotation = Quaternion.Euler(0f, 0f, left ? a : -a);
        }

        /// <summary>Punt vlak bij de vrije rand van een flap, in wereldcoördinaten.</summary>
        private static Vector3 FlapEdge(Transform box, bool left, float closed)
        {
            var flap = box.Find(left ? "FlapLeft" : "FlapRight");
            if (flap == null) return box.position;
            var plate = flap.Find("Plate");
            float reach = (plate != null ? plate.localScale.x : 0.3f) * 0.85f;
            float a = Mathf.Lerp(FlapOpenAngle, 0f, closed);
            Quaternion r = Quaternion.Euler(0f, 0f, left ? a : -a);
            Vector3 local = flap.localPosition + r * new Vector3(left ? reach : -reach, 0f, 0f);
            return box.TransformPoint(local);
        }

        /// <summary>
        /// De cobot neemt de rand van een flap vast en draait ze open of dicht.
        /// De grijper volgt daarbij de boog van de flap.
        /// </summary>
        private IEnumerator OperateFlap(Transform box, bool left, float from, float to)
        {
            Vector3 lift = Vector3.up * _flapGripHeight;
            Vector3 start = FlapEdge(box, left, from) + lift;

            yield return MoveTip(start + Vector3.up * 0.12f, _moveSeconds * 0.6f);
            yield return MoveTip(start, _moveSeconds * 0.35f);
            yield return Grip(1f);

            for (float t = 0f; t < 1f; t += Time.deltaTime / _flapSeconds)
            {
                float c = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                SetFlap(box, left, c);
                _tipNow = FlapEdge(box, left, c) + lift;
                _cobot.Solve(_tipNow);
                yield return null;
            }
            SetFlap(box, left, to);
            _tipNow = FlapEdge(box, left, to) + lift;
            _cobot.Solve(_tipNow);

            yield return Grip(0f);
            yield return MoveTip(_tipNow + Vector3.up * 0.12f, _moveSeconds * 0.35f);
        }

        private void UpdateCounter()
        {
            if (_counter != null) _counter.text = _count + " / " + _countTarget;
        }

        // ---------------- Cobot ----------------

        private Vector3 _tipNow;
        private Transform _carried;
        private Vector3 _carryOffset;
        private Quaternion _carryRotation;

        private void LateUpdate()
        {
            if (_carried == null || _cobot == null) return;
            _carried.SetPositionAndRotation(_cobot.Tip.position + _carryOffset, _carryRotation);
        }

        private IEnumerator CobotLoop()
        {
            if (_cobot == null) yield break;
            _tipNow = _cobotRest.position;
            _cobot.SetGrip(0f);
            _cobot.Solve(_tipNow);

            while (true)
            {
                // 1. Wachten op een lege (dichte) doos en de flappen opendoen.
                while (_readyBox == null)
                {
                    _cobot.Solve(_tipNow);
                    yield return null;
                }
                Transform box = _readyBox;
                _readyBox = null;

                yield return OperateFlap(box, true, 1f, 0f);
                yield return OperateFlap(box, false, 1f, 0f);
                yield return MoveTip(_cobotRest.position, _moveSeconds * 0.8f);

                // 2. Wachten tot er een motor aan de stop staat.
                while (_onBelt.Count == 0 || _onBelt[0].s < _stopS - 0.01f)
                {
                    _cobot.Solve(_tipNow);
                    yield return null;
                }

                Motor m = _onBelt[0];
                float motorTop = MotorTop(m.t);
                Vector3 grab = new Vector3(m.t.position.x, motorTop - _gripDepth, m.t.position.z);
                Vector3 above = grab + Vector3.up * _approachHeight;

                yield return MoveTip(above, _moveSeconds);
                yield return MoveTip(grab, _moveSeconds * 0.5f);
                yield return Grip(1f);

                _onBelt.RemoveAt(0);
                // De motor hangt aan de grijper maar draait niet mee met de arm,
                // zodat hij in dezelfde richting in de doos komt als op de band.
                Vector3 hang = m.t.position - _cobot.Tip.position;
                _carried = m.t;
                _carryOffset = hang;
                _carryRotation = m.t.rotation;

                Vector3 floor = new Vector3(box.position.x, box.position.y + _boxInnerFloor, box.position.z);
                Vector3 drop = floor - hang;
                // eerst zo hoog dat de onderkant van de motor ruim boven de doosrand zit
                Vector3 overBox = drop + Vector3.up * (_boxHeight + _boxClearance);
                Vector3 lift = new Vector3(above.x, Mathf.Max(above.y, overBox.y), above.z);

                yield return MoveTip(lift, _moveSeconds * 0.6f);
                yield return MoveTip(overBox, _moveSeconds * 1.2f);
                yield return MoveTip(drop, _moveSeconds * 0.8f);
                yield return Grip(0f);

                _carried = null;
                m.t.SetParent(box, true);

                // 3. Omhoog uit de doos, flappen weer dichtdoen en de doos laten vertrekken.
                yield return MoveTip(overBox, _moveSeconds * 0.5f);
                yield return OperateFlap(box, true, 0f, 1f);
                yield return OperateFlap(box, false, 0f, 1f);
                StartCoroutine(ShipBox(box, m.t));

                yield return MoveTip(_cobotRest.position, _moveSeconds);
            }
        }

        private float MotorTop(Transform motor)
        {
            var rs = motor.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return motor.position.y + 0.3f;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b.max.y;
        }

        private IEnumerator MoveTip(Vector3 target, float seconds)
        {
            Vector3 from = _tipNow;
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, seconds))
            {
                _tipNow = Vector3.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t));
                _cobot.Solve(_tipNow);
                yield return null;
            }
            _tipNow = target;
            _cobot.Solve(_tipNow);
        }

        private IEnumerator Grip(float target)
        {
            float from = target > 0.5f ? 0f : 1f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
            {
                _cobot.SetGrip(Mathf.Lerp(from, target, t));
                _cobot.Solve(_tipNow);
                yield return null;
            }
            _cobot.SetGrip(target);
        }
    }
}
