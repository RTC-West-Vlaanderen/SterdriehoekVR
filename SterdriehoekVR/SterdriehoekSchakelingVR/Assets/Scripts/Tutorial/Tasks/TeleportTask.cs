using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Opdracht "teleporteren": teleporteer naar de blauwe teleportcirkel.
    /// Gelukt zodra er een teleport naar die cirkel gebeurt.
    /// </summary>
    public class TeleportTask : TutorialTask
    {
        [Tooltip("De teleportcirkel waar de leerling naartoe moet.")]
        [SerializeField] private BaseTeleportationInteractable _anchor;

        protected override void OnBegin()
        {
            if (_anchor != null) _anchor.teleporting.AddListener(OnTeleporting);
        }

        protected override void OnEnd()
        {
            if (_anchor != null) _anchor.teleporting.RemoveListener(OnTeleporting);
        }

        private void OnTeleporting(TeleportingEventArgs args)
        {
            Complete();
        }
    }
}
