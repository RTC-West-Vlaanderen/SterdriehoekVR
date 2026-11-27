using UnityEngine;

namespace Sterdriehoek.Tutorial
{
    /// <summary>Draait continu rond een as. Voor ventilatoren, zwaailichten, tandwielen.</summary>
    public class SpinAround : MonoBehaviour
    {
        [SerializeField] private Vector3 _axis = Vector3.up;
        [SerializeField] private float _degreesPerSecond = 90f;

        private void Update()
        {
            transform.Rotate(_axis.normalized, _degreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}
