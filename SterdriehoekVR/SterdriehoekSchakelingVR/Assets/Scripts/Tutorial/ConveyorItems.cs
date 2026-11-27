using UnityEngine;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Laat de kinderen van dit object over een rechte lijn schuiven en zet ze terug
    /// bij het begin. Simuleert een lopende band met dozen erop.
    /// </summary>
    public class ConveyorItems : MonoBehaviour
    {
        [SerializeField] private Vector3 _direction = Vector3.forward;
        [SerializeField] private float _speed = 0.35f;
        [SerializeField] private float _travelDistance = 6f;

        private Transform[] _items;
        private Vector3[] _startPositions;

        private void Start()
        {
            int count = transform.childCount;
            _items = new Transform[count];
            _startPositions = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                _items[i] = transform.GetChild(i);
                _startPositions[i] = _items[i].localPosition;
            }
        }

        private void Update()
        {
            if (_items == null || _travelDistance <= 0.01f) return;

            Vector3 dir = _direction.normalized;
            for (int i = 0; i < _items.Length; i++)
            {
                if (_items[i] == null) continue;
                Vector3 offset = _items[i].localPosition - _startPositions[i];
                float travelled = Vector3.Dot(offset, dir) + _speed * Time.deltaTime;
                if (travelled > _travelDistance) travelled -= _travelDistance;
                _items[i].localPosition = _startPositions[i] + dir * travelled;
            }
        }
    }
}
