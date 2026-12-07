using Unity.XR.CoreUtils;
using UnityEngine;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Houdt de speler binnen een zone op de vloer. Werkt voor elke manier van bewegen
    /// (joystick, teleporteren, fysiek rondlopen): staat het hoofd buiten de zone, dan
    /// schuift de hele XR-rig terug tot het hoofd op de rand staat.
    /// De zone is de vereniging van enkele rechthoeken (bv. de vloer plus een strook boven
    /// de tafel om over de tafel te kunnen leunen).
    /// Geen onzichtbare muren, zodat de wijsstraal naar de schermen nooit geblokkeerd wordt.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class PlayAreaLimiter : MonoBehaviour
    {
        [System.Serializable]
        public struct Area
        {
            [Tooltip("Hoek met de kleinste x en z (wereldcoördinaten, in meter).")]
            public Vector2 min;
            [Tooltip("Hoek met de grootste x en z (wereldcoördinaten, in meter).")]
            public Vector2 max;
        }

        [SerializeField] private XROrigin _origin;

        [Tooltip("Toegelaten rechthoeken voor het hoofd van de speler.")]
        [SerializeField] private Area[] _areas =
        {
            new Area { min = new Vector2(-2.3f, -1.0f), max = new Vector2(3.0f, 1.25f) },
        };

        private CharacterController _controller;

        private void Awake()
        {
            if (_origin == null) _origin = FindFirstObjectByType<XROrigin>();
            if (_origin != null) _controller = _origin.GetComponent<CharacterController>();
        }

        private void LateUpdate()
        {
            if (_origin == null || _origin.Camera == null || _areas == null || _areas.Length == 0) return;

            Vector3 head = _origin.Camera.transform.position;
            Vector2 p = new Vector2(head.x, head.z);

            // dichtstbijzijnde toegelaten punt
            Vector2 best = p;
            float bestDist = float.MaxValue;
            foreach (var a in _areas)
            {
                Vector2 q = new Vector2(Mathf.Clamp(p.x, a.min.x, a.max.x), Mathf.Clamp(p.y, a.min.y, a.max.y));
                float d = (q - p).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = q; }
            }
            if (bestDist < 1e-8f) return;

            // De CharacterController zou een rechtstreekse verplaatsing anders terugzetten.
            bool cc = _controller != null && _controller.enabled;
            if (cc) _controller.enabled = false;
            _origin.transform.position += new Vector3(best.x - p.x, 0f, best.y - p.y);
            if (cc) _controller.enabled = true;
        }

        private void OnDrawGizmosSelected()
        {
            if (_areas == null) return;
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.8f);
            foreach (var a in _areas)
            {
                Vector3 c = new Vector3((a.min.x + a.max.x) * 0.5f, 0.05f, (a.min.y + a.max.y) * 0.5f);
                Gizmos.DrawWireCube(c, new Vector3(a.max.x - a.min.x, 0.1f, a.max.y - a.min.y));
            }
        }
    }
}
