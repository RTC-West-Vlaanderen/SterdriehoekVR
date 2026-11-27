using UnityEngine;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Laat het rubberen bandoppervlak van een transportband bewegen door de textuur
    /// te verschuiven. Zo lijkt de band echt te lopen, zonder extra geometrie.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class BeltScroller : MonoBehaviour
    {
        [Tooltip("Snelheid van de band in meter per seconde (zelfde als de motoren erop).")]
        [SerializeField] private float _speed = 0.35f;

        [Tooltip("Lengte van één herhaling van het bandpatroon, in meter.")]
        [SerializeField] private float _patternLength = 0.2f;

        [Tooltip("Richting van de textuurverschuiving (1 of -1), afhankelijk van hoe de UV's liggen.")]
        [SerializeField] private float _direction = -1f;

        private Material _material;
        private float _offset;

        private void Awake()
        {
            // eigen kopie zodat enkel deze band beweegt
            _material = GetComponent<Renderer>().material;
        }

        private void Update()
        {
            if (_material == null || _patternLength <= 0f) return;
            _offset = Mathf.Repeat(_offset + _direction * _speed / _patternLength * Time.deltaTime, 1f);
            _material.SetTextureOffset("_BaseMap", new Vector2(_offset, 0f));
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }
    }
}
