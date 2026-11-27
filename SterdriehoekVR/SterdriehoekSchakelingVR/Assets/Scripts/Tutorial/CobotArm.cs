using UnityEngine;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Stuurt een cobot met vier draaiende delen (voet, bovenarm, onderarm, pols) zodat
    /// de grijper op een opgegeven punt komt, met de vingers recht naar beneden.
    ///
    /// Werkt vanuit de rustpose van het model zoals het geïmporteerd is: bij het opstarten
    /// meet het script de lengtes en hoeken van de armdelen, en daarna draait het elk
    /// gewricht enkel rond zijn eigen as. Zo hoeft het model niet in een rechte
    /// beginhouding te staan.
    /// </summary>
    public class CobotArm : MonoBehaviour
    {
        [Header("Gewrichten (van voet naar pols)")]
        [SerializeField] private Transform _yaw;
        [SerializeField] private Transform _shoulder;
        [SerializeField] private Transform _elbow;
        [SerializeField] private Transform _wrist;
        [Tooltip("Punt tussen de vingers van de grijper.")]
        [SerializeField] private Transform _tip;

        [Header("Grijper")]
        [SerializeField] private Transform _fingerLeft;
        [SerializeField] private Transform _fingerRight;
        [SerializeField] private float _fingerOpen = 0.075f;
        [SerializeField] private float _fingerClosed = 0.045f;

        public Transform Tip { get { return _tip; } }

        // Gemeten rustpose
        private bool _ready;
        private Quaternion _yawRest, _shoulderRest, _elbowRest, _wristRest;
        private Vector3 _axis;          // buigas van de arm, in lokale coördinaten van elk gewricht
        private float _sign = 1f;       // richting waarin een positieve hoek de arm naar voren buigt
        private float _l1, _l2;         // bovenarm en onderarm in het vlak van de arm
        private float _toolLength;      // pols -> grijperpunt
        private float _a2Rest, _a3Rest, _a5Rest;   // absolute hoeken t.o.v. verticaal in rust
        private float _toolOffsetAngle;            // hoek tussen grijperlijn en polsrichting
        private Vector3 _forwardLocal;              // "vooruit" in het lokale vlak van het draaiende voetdeel
        private float _shoulderForward;             // hoe ver de schouder voor de draaias zit

        private void Awake() { Calibrate(); }

        private void Calibrate()
        {
            if (_ready || _yaw == null || _shoulder == null || _elbow == null || _wrist == null || _tip == null) return;

            _yawRest = _yaw.localRotation;
            _shoulderRest = _shoulder.localRotation;
            _elbowRest = _elbow.localRotation;
            _wristRest = _wrist.localRotation;

            // Alles meten in het assenstelsel van het draaiende voetdeel.
            Vector3 p2 = _yaw.InverseTransformPoint(_shoulder.position);
            Vector3 p3 = _yaw.InverseTransformPoint(_elbow.position);
            Vector3 p5 = _yaw.InverseTransformPoint(_wrist.position);
            Vector3 pt = _yaw.InverseTransformPoint(_tip.position);

            Vector3 axisInYaw = _yaw.InverseTransformDirection(_shoulder.TransformDirection(Vector3.right));
            axisInYaw.y = 0f; axisInYaw.Normalize();
            _axis = Vector3.right;

            // "Vooruit" = richting in het horizontale vlak, loodrecht op de buigas, naar de grijper toe.
            Vector3 fwd = Vector3.Cross(axisInYaw, Vector3.up).normalized;
            Vector3 toTip = pt - p2; toTip.y = 0f;
            if (Vector3.Dot(fwd, toTip) < 0f) fwd = -fwd;
            _forwardLocal = fwd;

            System.Func<Vector3, Vector2> plane = p => new Vector2(Vector3.Dot(p, fwd), p.y);
            Vector2 s2 = plane(p2), s3 = plane(p3), s5 = plane(p5), st = plane(pt);
            _shoulderForward = s2.x;

            _l1 = (s3 - s2).magnitude;
            _l2 = (s5 - s3).magnitude;
            _a2Rest = Angle(s3 - s2);
            _a3Rest = Angle(s5 - s3);
            _a5Rest = Angle(st - s5);
            _toolLength = (st - s5).magnitude;

            // De grijper staat niet exact in het verlengde van de lijn pols-grijperpunt.
            // Onthoud het hoekverschil, zodat de grijper zelf recht naar beneden komt.
            Vector3 gripUp = _yaw.InverseTransformDirection(_tip.parent != null ? _tip.parent.up : _tip.up);
            _toolOffsetAngle = Angle(new Vector2(Vector3.Dot(gripUp, fwd), gripUp.y)) - _a5Rest;

            // Welke draairichting buigt naar voren? Even testen op de schouder.
            Vector3 up = Vector3.up;
            Vector3 tilted = Quaternion.AngleAxis(10f, _axis) * up;
            Vector3 tiltedInYaw = _yaw.InverseTransformDirection(_shoulder.parent.TransformDirection(_shoulderRest * tilted));
            Vector3 upInYaw = _yaw.InverseTransformDirection(_shoulder.parent.TransformDirection(_shoulderRest * up));
            _sign = Vector3.Dot(tiltedInYaw - upInYaw, fwd) >= 0f ? 1f : -1f;

            _ready = true;
        }

        private static float Angle(Vector2 v)
        {
            // hoek t.o.v. verticaal, positief naar voren
            return Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg;
        }

        /// <summary>Zet de grijper op dit punt in de wereld, vingers naar beneden.</summary>
        public void Solve(Vector3 tipWorld)
        {
            Calibrate();
            if (!_ready) return;

            // De armdelen staan een beetje naast het armvlak. Eén keer oplossen, de
            // zijwaartse afwijking meten en het doel daarmee bijsturen is ruim voldoende.
            SolveOnce(tipWorld);
            Vector3 error = _tip.position - tipWorld;
            error.y = 0f;
            if (error.sqrMagnitude > 0.000001f) SolveOnce(tipWorld - error);
        }

        private void SolveOnce(Vector3 tipWorld)
        {
            // 1. Voet draaien zodat het armvlak naar het doel wijst.
            Vector3 basePos = _yaw.position;
            Vector3 flat = tipWorld - basePos; flat.y = 0f;
            if (flat.sqrMagnitude > 0.0001f)
            {
                Quaternion parentRot = _yaw.parent != null ? _yaw.parent.rotation : Quaternion.identity;
                // rustrichting van "vooruit" in de wereld (met de voet in rust)
                Vector3 restFwdWorld = parentRot * (_yawRest * _forwardLocal);
                restFwdWorld.y = 0f;
                float delta = Vector3.SignedAngle(restFwdWorld, flat, Vector3.up);
                _yaw.localRotation = Quaternion.AngleAxis(delta, Quaternion.Inverse(parentRot) * Vector3.up) * _yawRest;
            }

            // 2. Doel in het armvlak uitdrukken (vooruit, omhoog) t.o.v. de schouder.
            Vector3 local = _yaw.InverseTransformPoint(tipWorld);
            Vector2 target = new Vector2(Vector3.Dot(local, _forwardLocal), local.y);
            Vector3 s2l = _yaw.InverseTransformPoint(_shoulder.position);
            Vector2 s2 = new Vector2(Vector3.Dot(s2l, _forwardLocal), s2l.y);

            // Lijn pols -> grijperpunt zo kiezen dat de grijper zelf verticaal staat.
            float a5 = 180f - _toolOffsetAngle;
            Vector2 tool = new Vector2(Mathf.Sin(a5 * Mathf.Deg2Rad), Mathf.Cos(a5 * Mathf.Deg2Rad)) * _toolLength;
            Vector2 wristTarget = target - tool - s2;     // pols ten opzichte van de schouder
            float d = Mathf.Clamp(wristTarget.magnitude, Mathf.Abs(_l1 - _l2) + 0.001f, _l1 + _l2 - 0.001f);
            float phi = Angle(wristTarget);
            float alpha = Mathf.Acos(Mathf.Clamp((_l1 * _l1 + d * d - _l2 * _l2) / (2f * _l1 * d), -1f, 1f)) * Mathf.Rad2Deg;
            float inner = Mathf.Acos(Mathf.Clamp((_l1 * _l1 + _l2 * _l2 - d * d) / (2f * _l1 * _l2), -1f, 1f)) * Mathf.Rad2Deg;

            float a2 = phi - alpha;              // elleboog omhoog
            float a3 = a2 + (180f - inner);

            _shoulder.localRotation = _shoulderRest * Quaternion.AngleAxis(_sign * (a2 - _a2Rest), _axis);
            _elbow.localRotation = _elbowRest * Quaternion.AngleAxis(_sign * ((a3 - a2) - (_a3Rest - _a2Rest)), _axis);
            _wrist.localRotation = _wristRest * Quaternion.AngleAxis(_sign * ((a5 - a3) - (_a5Rest - _a3Rest)), _axis);
        }

        /// <summary>0 = grijper open, 1 = dicht.</summary>
        public void SetGrip(float closed)
        {
            float x = Mathf.Lerp(_fingerOpen, _fingerClosed, Mathf.Clamp01(closed));
            if (_fingerLeft != null) { var p = _fingerLeft.localPosition; p.x = -x; _fingerLeft.localPosition = p; }
            if (_fingerRight != null) { var p = _fingerRight.localPosition; p.x = x; _fingerRight.localPosition = p; }
        }
    }
}
