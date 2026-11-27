using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Toont tijdens de oefening de uitleg van een tutorialstap op het moment dat de
    /// leerling er echt aan toe is. Denk aan het losdraaien van de schroeven of het
    /// aansluiten van de kabels: die uitleg staat niet meer vooraan in de tutorial,
    /// maar verschijnt hier.
    ///
    /// Deze component kijkt enkel naar welke vraagpagina actief wordt. Ze raakt de
    /// GameManager niet aan, zodat de bestaande oefening ongewijzigd blijft werken.
    /// </summary>
    public class StepHintPanel : MonoBehaviour
    {
        [Serializable]
        public class Hint
        {
            [Tooltip("Enkel ter herkenning in de inspector.")]
            public string name = "Nieuwe uitleg";

            [Tooltip("Zodra deze pagina van de oefening actief wordt, verschijnt de uitleg.")]
            public GameObject triggerPage;

            [Tooltip("Keys uit languageData.json, dezelfde als in de tutorial.")]
            public string titleKey;
            public string bodyKey;

            public VideoClip videoClip;
            public AudioClip voiceNL;
            public AudioClip voiceFR;

            [Tooltip("Knoppen op de controller die blauw oplichten zolang deze uitleg open staat.")]
            public ControllerButtons highlight;

            [HideInInspector] public bool alreadyShown;
        }

        [SerializeField] private List<Hint> _hints = new List<Hint>();

        [Header("Paneel")]
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _bodyText;
        [SerializeField] private TMP_Text _closeLabel;
        [SerializeField] private Button _closeButton;

        [Header("Media")]
        [SerializeField] private VideoPlayer _videoPlayer;
        [SerializeField] private GameObject _videoPlaceholder;
        [SerializeField] private AudioSource _voiceSource;

        [Tooltip("Elke uitleg maar één keer tonen per sessie.")]
        [SerializeField] private bool _onlyOnce = true;

        private const string KeyClose = "tut_btn_close";

        private Hint _current;

        private void Awake()
        {
            if (_voiceSource == null) _voiceSource = GetComponent<AudioSource>();
            if (_voiceSource == null) _voiceSource = gameObject.AddComponent<AudioSource>();
            _voiceSource.playOnAwake = false;
            _voiceSource.spatialBlend = 0f;

            if (_panel != null) _panel.SetActive(false);
        }

        private void OnEnable() { LanguageManager.OnLanguageChanged += RefreshTexts; }
        private void OnDisable() { LanguageManager.OnLanguageChanged -= RefreshTexts; }

        private void Update()
        {
            if (_current != null) return;

            foreach (var h in _hints)
            {
                if (h == null || h.triggerPage == null) continue;
                if (_onlyOnce && h.alreadyShown) continue;
                if (!h.triggerPage.activeInHierarchy) continue;

                Show(h);
                return;
            }
        }

        private void Show(Hint h)
        {
            _current = h;
            h.alreadyShown = true;

            if (_panel != null) _panel.SetActive(true);
            RefreshTexts();

            var highlighter = ControllerHighlighter.Instance;
            if (highlighter != null) highlighter.Show(h.highlight);

            if (_videoPlayer != null)
            {
                _videoPlayer.Stop();
                _videoPlayer.clip = h.videoClip;
                _videoPlayer.isLooping = true;
                bool heeftClip = h.videoClip != null;
                if (heeftClip) _videoPlayer.Play();
                if (_videoPlaceholder != null) _videoPlaceholder.SetActive(!heeftClip);
            }

            bool isFrench = LanguageManager.LanguageManagerSingleton != null
                            && LanguageManager.LanguageManagerSingleton.IsFrench;
            AudioClip voice = isFrench ? h.voiceFR : h.voiceNL;
            if (_voiceSource != null)
            {
                _voiceSource.Stop();
                if (voice != null) { _voiceSource.clip = voice; _voiceSource.Play(); }
            }
        }

        /// <summary>Sluit de uitleg; de leerling gaat verder met de oefening.</summary>
        public void Close()
        {
            if (_videoPlayer != null) _videoPlayer.Stop();
            if (_voiceSource != null) _voiceSource.Stop();
            if (_panel != null) _panel.SetActive(false);
            _current = null;

            var highlighter = ControllerHighlighter.Instance;
            if (highlighter != null) highlighter.Clear();
        }

        /// <summary>Speelt de uitleg van deze stap opnieuw af.</summary>
        public void Replay()
        {
            if (_current != null) Show(_current);
        }

        private void RefreshTexts()
        {
            if (_current == null) return;
            if (_titleText != null) _titleText.text = Translate(_current.titleKey);
            if (_bodyText != null) _bodyText.text = Translate(_current.bodyKey);
            if (_closeLabel != null) _closeLabel.text = Translate(KeyClose);
        }

        private static string Translate(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (LanguageManager.LanguageManagerSingleton == null) return key;
            return LanguageManager.LanguageManagerSingleton.GetTranslation(key);
        }
    }
}
