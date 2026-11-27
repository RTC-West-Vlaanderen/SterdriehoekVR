using UnityEngine;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Laat een klein lampje knipperen, voor server-LED's en statuslampen.
    /// Elke instantie krijgt een eigen ritme zodat het niet synchroon oogt.
    /// </summary>
    public class BlinkingLight : MonoBehaviour
    {
        [SerializeField] private Color _color = new Color(0.2f, 1f, 0.4f);
        [SerializeField] private float _minInterval = 0.25f;
        [SerializeField] private float _maxInterval = 1.6f;

        private Renderer _renderer;
        private MaterialPropertyBlock _block;
        private float _nextToggle;
        private bool _on = true;

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _block = new MaterialPropertyBlock();
            _nextToggle = Time.time + Random.Range(_minInterval, _maxInterval);
        }

        private void Update()
        {
            if (_renderer == null || Time.time < _nextToggle) return;

            _on = !_on;
            _nextToggle = Time.time + Random.Range(_minInterval, _maxInterval);

            _renderer.GetPropertyBlock(_block);
            _block.SetColor("_BaseColor", _on ? _color : _color * 0.08f);
            _block.SetColor("_EmissionColor", _on ? _color * 2.5f : Color.black);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
