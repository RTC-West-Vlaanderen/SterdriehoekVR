using System;
using UnityEngine;
using UnityEngine.Video;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Eén stap in de tutorial: een titel, een uitlegtekst (beide via keys uit
    /// languageData.json), een demonstratievideo en de ingesproken uitleg per taal.
    ///
    /// Video en audio mogen leeg blijven: de tutorial blijft dan gewoon werken,
    /// zodat de scene al gebouwd kan worden vóór de clips bestaan.
    /// </summary>
    [Serializable]
    public class TutorialStep
    {
        [Tooltip("Enkel ter herkenning in de inspector, wordt niet getoond aan de leerling.")]
        public string name = "Nieuwe stap";

        [Tooltip("Uit = deze stap wordt in de tutorial overgeslagen. De uitleg blijft bestaan " +
                 "en kan later getoond worden, op het moment dat de leerling bij die stap zit.")]
        public bool showInTutorial = true;

        [Header("Teksten (keys uit StreamingAssets/languageData.json)")]
        [Tooltip("Key van de titel boven het videopaneel.")]
        public string titleKey;

        [Tooltip("Key van de uitleg / ondertiteling onder het videopaneel.")]
        public string bodyKey;

        [Header("Video")]
        [Tooltip("Demonstratievideo voor deze stap. Mag leeg blijven zolang de clip nog niet bestaat.")]
        public VideoClip videoClip;

        [Header("Voice-over (dezelfde Artlist-stem als de rest van de app)")]
        [Tooltip("Nederlandse voice-over voor deze stap.")]
        public AudioClip voiceNL;

        [Tooltip("Franse voice-over voor deze stap.")]
        public AudioClip voiceFR;

        [Header("Oefening in de tutorialruimte")]
        [Tooltip("Opdracht die de leerling moet uitvoeren voor 'Volgende' beschikbaar wordt. Leeg = geen opdracht.")]
        public TutorialTask task;

        [Tooltip("Key van de opdrachttekst, bv. 'Opdracht: druk op de blauwe knop.'")]
        public string taskKey;

        [Tooltip("Knoppen op de controller die blauw oplichten tijdens deze stap.")]
        public ControllerButtons highlight;

        [Header("Plaats van het tutorialscherm")]
        [Tooltip("Waar het scherm staat tijdens deze stap. Leeg = blijft waar het is.")]
        public Transform panelPose;

        [Tooltip("Waar het scherm naartoe schuift zodra de opdracht van deze stap gelukt is, " +
                 "bv. naar de tafel na het teleporteren. Leeg = niet verplaatsen.")]
        public Transform panelPoseWhenDone;

        [Header("Timing")]
        [Tooltip("Minimale tijd (seconden) voordat 'Volgende' beschikbaar wordt. 0 = meteen.")]
        public float minimumSeconds = 0f;

        public AudioClip GetVoice(bool isFrench)
        {
            return isFrench ? voiceFR : voiceNL;
        }
    }
}
