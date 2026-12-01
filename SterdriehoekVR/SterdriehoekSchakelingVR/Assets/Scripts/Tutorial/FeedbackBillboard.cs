using UnityEngine;

namespace Sterdriehoek.Tutorial
{
    /// <summary>Laat een klein merk in de wereld altijd naar de speler kijken.</summary>
    public class FeedbackBillboard : MonoBehaviour
    {
        private Transform _cam;

        private void LateUpdate()
        {
            if (_cam == null && Camera.main != null) _cam = Camera.main.transform;
            if (_cam == null) return;
            Vector3 away = transform.position - _cam.position;
            if (away.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(away, Vector3.up);
        }
    }
}
