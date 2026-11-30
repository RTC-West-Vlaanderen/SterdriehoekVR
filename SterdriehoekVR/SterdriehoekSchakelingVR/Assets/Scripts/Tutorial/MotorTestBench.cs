using TMPro;
using UnityEngine;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Motortestbank als decor: de motor draait aan via de koppeling tegen de remmotor
    /// (dynamometer). Het scherm van de bedieningskast toont live spanning, stroom,
    /// toerental en koppel. Elke testcyclus loopt op, draait even stabiel en stopt.
    /// </summary>
    public class MotorTestBench : MonoBehaviour
    {
        [Tooltip("Onderdelen die met de motoras meedraaien (koppeling, as, rotor van de rem).")]
        [SerializeField] private Transform[] _spinning;
        [Tooltip("Draaias van de motoras in wereldcoördinaten.")]
        [SerializeField] private Vector3 _axis = Vector3.right;
        [SerializeField] private TMP_Text _screen;
        [SerializeField] private Renderer _runLamp;

        [Header("Nominale waarden (motor in driehoek)")]
        [SerializeField] private float _voltage = 400f;
        [SerializeField] private float _current = 1.92f;
        [SerializeField] private float _rpm = 1420f;
        [SerializeField] private float _torque = 2.5f;

        [Header("Cyclus (s)")]
        [SerializeField] private float _rampUp = 4f;
        [SerializeField] private float _run = 12f;
        [SerializeField] private float _rampDown = 3f;
        [SerializeField] private float _pause = 5f;
        [SerializeField] private float _phase;

        [SerializeField] private string _titleKey = "bench_title";
        [SerializeField] private string _okKey = "bench_ok";
        [SerializeField] private string _runKey = "bench_running";

        private float _angle;
        private float _nextText;
        private MaterialPropertyBlock _mpb;
        private Quaternion[] _startRot;

        private void Start()
        {
            _startRot = new Quaternion[_spinning != null ? _spinning.Length : 0];
            for (int i = 0; i < _startRot.Length; i++) if (_spinning[i] != null) _startRot[i] = _spinning[i].rotation;
        }

        private void Update()
        {
            float cycle = _rampUp + _run + _rampDown + _pause;
            float t = Mathf.Repeat(Time.time + _phase, cycle);
            float speed; // 0..1
            if (t < _rampUp) speed = Mathf.SmoothStep(0f, 1f, t / _rampUp);
            else if (t < _rampUp + _run) speed = 1f;
            else if (t < _rampUp + _run + _rampDown) speed = 1f - Mathf.SmoothStep(0f, 1f, (t - _rampUp - _run) / _rampDown);
            else speed = 0f;

            // zichtbaar draaien: echte 1420 tr/min zou een waas zijn, dus trager tonen
            _angle += speed * 720f * Time.deltaTime;
            for (int k = 0; k < _startRot.Length; k++)
                if (_spinning[k] != null) _spinning[k].rotation = Quaternion.AngleAxis(_angle, _axis) * _startRot[k];

            if (_runLamp != null)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                var c = speed > 0.01f ? new Color(0.3f, 1f, 0.4f) : new Color(0.05f, 0.15f, 0.05f);
                _runLamp.GetPropertyBlock(_mpb); _mpb.SetColor("_BaseColor", c); _mpb.SetColor("_EmissionColor", c * 1.5f); _runLamp.SetPropertyBlock(_mpb);
            }

            if (_screen != null && Time.time >= _nextText)
            {
                _nextText = Time.time + 0.25f;
                float noise = speed > 0.01f ? 1f + Random.Range(-0.008f, 0.008f) : 1f;
                float u = speed > 0.01f ? _voltage * noise : 0f;
                float i = _current * (0.35f + 0.65f * speed) * speed * noise;
                float n = _rpm * speed * noise;
                float m = _torque * speed * speed * noise;
                bool steady = t >= _rampUp && t < _rampUp + _run;
                _screen.text = Translate(_titleKey, "MOTORTEST") + "\n"
                    + "<color=#7fe9ff>U</color>  " + u.ToString("0") + " V  D\n"
                    + "<color=#7fe9ff>I</color>  " + i.ToString("0.00") + " A\n"
                    + "<color=#7fe9ff>n</color>  " + n.ToString("0") + " rpm\n"
                    + "<color=#7fe9ff>M</color>  " + m.ToString("0.0") + " Nm\n"
                    + (steady ? "<color=#66ff77>" + Translate(_okKey, "STATUS: OK") + "</color>"
                              : (speed > 0.01f ? "<color=#ffb030>" + Translate(_runKey, "TEST BEZIG") + "</color>" : "—"));
            }
        }

        private static string Translate(string key, string fallback)
        {
            var lm = LanguageManager.LanguageManagerSingleton;
            return lm != null && lm.IsLoaded ? lm.GetTranslation(key) : fallback;
        }
    }
}
