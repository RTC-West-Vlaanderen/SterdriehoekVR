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

            [Tooltip("Seconden dat de vraagpagina al open moet staan voor deze uitleg verschijnt, " +
                     "zodat de leerling eerst de vraag kan lezen en beluisteren.")]
            public float delay = 10f;

            [Tooltip("Optioneel: hier verschijnt het paneel voor deze uitleg (positie en draaiing). Leeg = vaste plek.")]
            public Transform anchor;

            [Tooltip("Optioneel: deze uitleg enkel tonen als de leerling met deze schroeven nog (bijna) niets gedaan heeft.")]
            public XRScrewUnscrew[] onlyIfScrewsUntouched;

            [Tooltip("Gemiddelde voortgang van die schroeven waarboven de uitleg niet meer nodig is (0..1).")]
            [Range(0f, 1f)] public float untouchedBelow = 0.15f;

            [Tooltip("Optioneel: tekst op de sluitknop voor deze uitleg (key). Leeg = \"Begrepen\".")]
            public string closeKey;

            [HideInInspector] public bool alreadyShown;
        }

        [SerializeField] private List<Hint> _hints = new List<Hint>();

        [Header("Paneel")]
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _bodyText;
        [SerializeField] private TMP_Text _closeLabel;
        [SerializeField] private Button _closeButton;
        [Tooltip("Knop \"Toon opnieuw\": speelt video en stem van deze uitleg opnieuw af.")]
        [SerializeField] private TMP_Text _replayLabel;

        [Header("Media")]
        [SerializeField] private VideoPlayer _videoPlayer;
        [SerializeField] private GameObject _videoPlaceholder;
        [SerializeField] private AudioSource _voiceSource;

        [Tooltip("Elke uitleg maar één keer tonen per sessie.")]
        [SerializeField] private bool _onlyOnce = true;

        [Tooltip("Andere stemmen (bv. de vragen op het bord). De uitleg wacht tot die zwijgen " +
                 "en pauzeert haar eigen stem als er toch een begint. Leeg = audio van de GameManager.")]
        [SerializeField] private AudioSource[] _otherVoices;

        private const string KeyClose = "tut_btn_close";
        private const string KeyReplay = "hint_btn_replay";

        private Hint _current;
        private Transform _homePose;
        private bool _pausedForOther;
        private bool _shownInFrench;
        private readonly Dictionary<Hint, float> _pageActiveSince = new Dictionary<Hint, float>();

        private void Awake()
        {
            if (_voiceSource == null) _voiceSource = GetComponent<AudioSource>();
            if (_voiceSource == null) _voiceSource = gameObject.AddComponent<AudioSource>();
            _voiceSource.playOnAwake = false;
            _voiceSource.spatialBlend = 0f;

            if (_otherVoices == null || _otherVoices.Length == 0)
            {
                var gm = FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
                if (gm != null) _otherVoices = gm.GetComponents<AudioSource>();
            }

            if (_panel != null) _panel.SetActive(false);
        }

        private void OnEnable() { LanguageManager.OnLanguageChanged += OnLanguageChangedHandler; }
        private void OnDisable() { LanguageManager.OnLanguageChanged -= OnLanguageChangedHandler; }

        private bool OtherVoiceSpeaking()
        {
            if (_otherVoices == null) return false;
            foreach (var s in _otherVoices)
                if (s != null && s != _voiceSource && s.isPlaying) return true;
            return false;
        }

        private void Update()
        {
            if (_current != null)
            {
                // Nooit samen praten: begint het bord te spreken, dan wacht de uitleg even.
                if (_voiceSource == null) return;
                bool other = OtherVoiceSpeaking();
                if (other && _voiceSource.isPlaying) { _voiceSource.Pause(); _pausedForOther = true; }
                else if (!other && _pausedForOther) { _voiceSource.UnPause(); _pausedForOther = false; }
                return;
            }

            // Wachten tot LanguageManager het taalbestand en de bewaarde keuze geladen heeft,
            // zodat een hint met delay 0 niet op frame 1 al in de standaardtaal afspeelt.
            var lm = LanguageManager.LanguageManagerSingleton;
            if (lm != null && !lm.IsLoaded) return;

            foreach (var h in _hints)
            {
                if (h == null || h.triggerPage == null) continue;
                if (_onlyOnce && h.alreadyShown) continue;
                if (!h.triggerPage.activeInHierarchy) { _pageActiveSince.Remove(h); continue; }

                // Eerst de vraag laten lezen en uitspreken, pas daarna de uitleg tonen.
                float since;
                if (!_pageActiveSince.TryGetValue(h, out since)) { since = Time.time; _pageActiveSince[h] = since; }
                if (Time.time - since < h.delay) continue;
                if (OtherVoiceSpeaking()) continue;

                // Is de leerling al goed bezig met de schroeven? Dan is deze uitleg overbodig.
                if (h.onlyIfScrewsUntouched != null && h.onlyIfScrewsUntouched.Length > 0
                    && ScrewProgress(h.onlyIfScrewsUntouched) >= h.untouchedBelow)
                {
                    h.alreadyShown = true;
                    continue;
                }

                Show(h);
                return;
            }
        }

        private static float ScrewProgress(XRScrewUnscrew[] screws)
        {
            float sum = 0f; int n = 0;
            foreach (var s in screws) if (s != null) { sum += s.Progress; n++; }
            return n == 0 ? 0f : sum / n;
        }

        private void Show(Hint h)
        {
            _current = h;
            h.alreadyShown = true;

            if (_panel != null)
            {
                if (_homePose == null) { _homePose = new GameObject("HintPanelHome").transform; _homePose.SetPositionAndRotation(_panel.transform.position, _panel.transform.rotation); }
                var pose = h.anchor != null ? h.anchor : _homePose;
                _panel.transform.SetPositionAndRotation(pose.position, pose.rotation);
                _panel.SetActive(true);
            }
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

            _shownInFrench = IsFrench();
            PlayVoice(_shownInFrench ? h.voiceFR : h.voiceNL);
        }

        private static bool IsFrench()
        {
            return LanguageManager.LanguageManagerSingleton != null
                   && LanguageManager.LanguageManagerSingleton.IsFrench;
        }

        private void PlayVoice(AudioClip voice)
        {
            _pausedForOther = false;
            if (_voiceSource == null) return;
            _voiceSource.Stop();
            if (voice != null) { _voiceSource.clip = voice; _voiceSource.Play(); }
        }

        private void OnLanguageChangedHandler()
        {
            RefreshTexts();
            if (_current == null) return;
            bool isFrench = IsFrench();
            if (isFrench != _shownInFrench)
            {
                _shownInFrench = isFrench;
                PlayVoice(isFrench ? _current.voiceFR : _current.voiceNL);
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
            if (_closeLabel != null) _closeLabel.text = Translate(string.IsNullOrEmpty(_current.closeKey) ? KeyClose : _current.closeKey);
            if (_replayLabel != null) _replayLabel.text = Translate(KeyReplay);
        }

        private static string Translate(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (LanguageManager.LanguageManagerSingleton == null) return key;
            return LanguageManager.LanguageManagerSingleton.GetTranslation(key);
        }
    }
}
