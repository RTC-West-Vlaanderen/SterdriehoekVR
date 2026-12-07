using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Stuurt de tutorial-scene aan: eerst een taalkeuze (NL/FR), daarna stap voor stap
    /// een videopaneel met uitleg over de besturing, met gesproken uitleg in de gekozen taal.
    ///
    /// Alle teksten komen uit StreamingAssets/languageData.json via de bestaande
    /// LanguageManager, net als in de rest van de app.
    ///
    /// De tutorial is op elk moment overslaanbaar en gaat daarna door naar de oefening.
    /// </summary>
    public class TutorialManager : MonoBehaviour
    {
        [Header("Stappen")]
        [SerializeField] private List<TutorialStep> _steps = new List<TutorialStep>();

        /// <summary>
        /// De stappen die de leerling echt te zien krijgt. Stappen met showInTutorial
        /// uit blijven in de lijst staan, maar worden overgeslagen en tellen niet mee
        /// in de stapteller.
        /// </summary>
        private readonly List<TutorialStep> _activeSteps = new List<TutorialStep>();

        private void BuildActiveSteps()
        {
            _activeSteps.Clear();
            foreach (var s in _steps)
                if (s != null && s.showInTutorial) _activeSteps.Add(s);

            int overgeslagen = _steps.Count - _activeSteps.Count;
            if (overgeslagen > 0)
                Debug.Log("[TutorialManager] " + _activeSteps.Count + " stappen actief, "
                    + overgeslagen + " overgeslagen.");
        }

        [Header("Panelen")]
        [Tooltip("Tweetalig uitlegpaneel dat als allereerste verschijnt en toont hoe je een knop indrukt.")]
        [SerializeField] private GameObject _helpPanel;

        [Tooltip("Demonstratievideo voor het uitlegpaneel: richten met de straal en de trekker indrukken.")]
        [SerializeField] private VideoClip _helpVideoClip;

        [Tooltip("Wordt getoond zolang er voor het uitlegpaneel nog geen videoclip is ingesteld.")]
        [SerializeField] private GameObject _helpVideoPlaceholder;

        [Tooltip("Ingesproken uitleg van het uitlegpaneel. De taal is dan nog niet gekozen: eerst NL, daarna FR.")]
        [SerializeField] private AudioClip _helpVoiceNL;
        [SerializeField] private AudioClip _helpVoiceFR;
        [Tooltip("Pauze tussen de Nederlandse en de Franse uitleg (s).")]
        [SerializeField] private float _helpVoicePauseNLtoFR = 2f;
        [Tooltip("Pauze na de Franse uitleg, voor de herhaling begint (s). De uitleg herhaalt tot de knop ingedrukt wordt.")]
        [SerializeField] private float _helpVoicePause = 5f;

        private Coroutine _helpVoice;

        [Tooltip("Paneel met de NL/FR-knoppen, verschijnt na het uitlegpaneel.")]
        [SerializeField] private GameObject _languagePanel;

        [Tooltip("Paneel met video, tekst en navigatieknoppen.")]
        [SerializeField] private GameObject _tutorialPanel;

        [Header("Video")]
        [SerializeField] private VideoPlayer _videoPlayer;

        [Tooltip("Wordt getoond zolang er voor deze stap nog geen videoclip is ingesteld.")]
        [SerializeField] private GameObject _videoPlaceholder;

        [Header("Audio")]
        [Tooltip("AudioSource voor de gesproken uitleg.")]
        [SerializeField] private AudioSource _voiceSource;

        [Header("Teksten")]
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _bodyText;
        [SerializeField] private TMP_Text _stepCounterText;

        [Tooltip("Regel onder de uitleg met de opdracht van deze stap en of ze al gelukt is.")]
        [SerializeField] private TMP_Text _taskText;

        [Header("Opdrachten")]
        [SerializeField] private Color _taskPendingColor = new Color(0.45f, 0.80f, 1f);
        [SerializeField] private Color _taskDoneColor = new Color(0.40f, 0.90f, 0.45f);
        [SerializeField] private Color _taskRetryColor = new Color(1f, 0.65f, 0.25f);

        [Tooltip("Knoppen die oplichten zolang het uitleg- en taalpaneel open staan (de trekker).")]
        [SerializeField] private ControllerButtons _introHighlight = ControllerButtons.LeftTrigger | ControllerButtons.RightTrigger;

        [Header("Meebewegend scherm")]
        [Tooltip("Het object dat verplaatst wordt (het canvas met alle tutorialpanelen).")]
        [SerializeField] private Transform _panelRoot;

        [Tooltip("Hoe lang het verschuiven duurt, in seconden.")]
        [SerializeField] private float _panelMoveSeconds = 0.8f;

        [Header("Knoppen")]
        [SerializeField] private Button _previousButton;
        [SerializeField] private Button _nextButton;
        [SerializeField] private Button _replayButton;
        [SerializeField] private Button _skipButton;

        [Header("Knoplabels")]
        [SerializeField] private TMP_Text _previousLabel;
        [SerializeField] private TMP_Text _nextLabel;
        [SerializeField] private TMP_Text _replayLabel;
        [SerializeField] private TMP_Text _skipLabel;

        [Header("Doorgaan naar de oefening")]
        [Tooltip("Naam van de scene met de eigenlijke oefening.")]
        [SerializeField] private string _nextSceneName = "MainScene";

        // Keys in languageData.json voor de vaste labels.
        private const string KeyPrevious = "tut_btn_previous";
        private const string KeyNext = "tut_btn_next";
        private const string KeyStart = "tut_btn_start";
        private const string KeyReplay = "tut_btn_replay";
        private const string KeySkip = "tut_btn_skip";
        private const string KeyBegin = "tut_btn_begin";
        private const string KeyKnowVR = "tut_btn_knowvr";
        private const string KeyCounter = "tut_step_counter";
        private const string KeyTaskDone = "tut_task_done";

        private int _currentIndex = -1;
        private TutorialTask _activeTask;
        private float _stepStartTime;
        private bool _finished;

        private void Awake()
        {
            BuildActiveSteps();

            if (_voiceSource == null) _voiceSource = GetComponent<AudioSource>();
            if (_voiceSource == null) _voiceSource = gameObject.AddComponent<AudioSource>();
            _voiceSource.playOnAwake = false;
            _voiceSource.spatialBlend = 0f;

            if (_tutorialPanel != null) _tutorialPanel.SetActive(false);

            // Het scherm begint altijd op de plaats van de eerste stap (vooraan in de ruimte),
            // ook het uitleg- en taalpaneel. Pas na het teleporteren schuift het naar de tafel.
            if (_panelRoot != null && _activeSteps.Count > 0 && _activeSteps[0].panelPose != null)
            {
                _panelRoot.SetPositionAndRotation(_activeSteps[0].panelPose.position, _activeSteps[0].panelPose.rotation);
                _panelTarget = _activeSteps[0].panelPose;
            }

            // Alle oefeningen staan klaar maar zijn nog verborgen tot hun stap begint.
            foreach (var s in _steps)
                if (s != null && s.task != null) s.task.End();

            // Eerst uitleggen hoe je een knop indrukt, daarna pas de taalkeuze.
            bool hasHelp = _helpPanel != null;
            if (hasHelp) _helpPanel.SetActive(true);
            if (_languagePanel != null) _languagePanel.SetActive(!hasHelp);
        }

        private void Start()
        {
            // De uitlegvideo draait al terwijl de leerling leest.
            if (_helpPanel != null && _helpPanel.activeSelf) { PlayHelpVideo(); PlayHelpVoice(); }

            // Uitleg- en taalpaneel bedien je met de trekker: die licht alvast op.
            Highlight(_introHighlight);
        }

        private static void Highlight(ControllerButtons buttons)
        {
            var h = ControllerHighlighter.Instance;
            if (h != null) h.Show(buttons);
        }

        private void PlayHelpVideo()
        {
            bool hasClip = _helpVideoClip != null;
            if (_helpVideoPlaceholder != null) _helpVideoPlaceholder.SetActive(!hasClip);
            if (_videoPlayer == null || !hasClip) return;

            _videoPlayer.Stop();
            _videoPlayer.clip = _helpVideoClip;
            _videoPlayer.isLooping = true;
            _videoPlayer.Play();
        }

        private void PlayHelpVoice()
        {
            if (_voiceSource == null || (_helpVoiceNL == null && _helpVoiceFR == null)) return;
            if (_helpVoice != null) StopCoroutine(_helpVoice);
            _helpVoice = StartCoroutine(HelpVoiceRoutine());
        }

        private IEnumerator HelpVoiceRoutine()
        {
            // Even wachten tot de headset en het beeld klaar zijn.
            yield return new WaitForSeconds(0.8f);
            var clips = new[] { _helpVoiceNL, _helpVoiceFR };
            // Blijft herhalen (NL, pauze, FR, pauze, ...) tot de leerling op de knop drukt.
            while (_helpPanel != null && _helpPanel.activeInHierarchy)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    if (clips[i] == null) continue;
                    _voiceSource.Stop();
                    _voiceSource.clip = clips[i];
                    _voiceSource.Play();
                    yield return new WaitForSeconds(clips[i].length + (i == 0 ? _helpVoicePauseNLtoFR : _helpVoicePause));
                    if (_helpPanel == null || !_helpPanel.activeInHierarchy) break;
                }
            }
            _helpVoice = null;
        }

        private void StopHelpVoice()
        {
            if (_helpVoice != null) { StopCoroutine(_helpVoice); _helpVoice = null; }
            if (_voiceSource != null && (_voiceSource.clip == _helpVoiceNL || _voiceSource.clip == _helpVoiceFR)) _voiceSource.Stop();
        }

        /// <summary>
        /// Aangeroepen door de knop op het uitlegpaneel. Dat de leerling deze knop
        /// kan indrukken, is meteen het bewijs dat de uitleg gelukt is.
        /// </summary>
        public void ContinueFromHelp()
        {
            StopHelpVoice();
            if (_helpPanel != null) _helpPanel.SetActive(false);
            if (_languagePanel != null) _languagePanel.SetActive(true);
            if (_videoPlayer != null) _videoPlayer.Stop();
        }

        private void OnEnable()
        {
            LanguageManager.OnLanguageChanged += RefreshTexts;
        }

        private void OnDisable()
        {
            LanguageManager.OnLanguageChanged -= RefreshTexts;
        }

        private void Update()
        {
            // "Volgende" pas vrijgeven als de minimale kijktijd van deze stap voorbij is.
            if (_nextButton != null && _currentIndex >= 0 && _currentIndex < _activeSteps.Count)
            {
                TutorialStep step = _activeSteps[_currentIndex];
                float minimum = step.minimumSeconds;
                bool ready = minimum <= 0f || Time.time - _stepStartTime >= minimum;

                // Pas verder als de oefening van deze stap gelukt is.
                if (step.task != null && !step.task.IsComplete) ready = false;
                if (_nextButton.interactable != ready) _nextButton.interactable = ready;
            }
        }

        /// <summary>
        /// Aangeroepen door de NL- en FR-knop op het taalpaneel.
        /// Slaat de keuze ook op zodat de oefening dezelfde taal overneemt.
        /// </summary>
        public void PickLanguage(bool isFrench)
        {
            if (LanguageManager.LanguageManagerSingleton == null)
            {
                Debug.LogError("[TutorialManager] Geen LanguageManager in de scene gevonden.");
                return;
            }

            LanguageManager.LanguageManagerSingleton.LanguageButton(isFrench);
            LanguageManager.SaveLanguagePreference(isFrench);

            if (_languagePanel != null) _languagePanel.SetActive(false);
            if (_tutorialPanel != null) _tutorialPanel.SetActive(true);

            StartCoroutine(StartTutorialWhenReady());
        }

        private IEnumerator StartTutorialWhenReady()
        {
            // De LanguageManager leest het JSON-bestand asynchroon in (op Pico via
            // UnityWebRequest), dus wachten we tot de vertalingen beschikbaar zijn.
            float timeout = Time.time + 5f;
            while (LanguageManager.LanguageManagerSingleton != null
                   && !LanguageManager.LanguageManagerSingleton.IsLoaded
                   && Time.time < timeout)
            {
                yield return null;
            }

            ShowStep(0);
        }

        public void Next()
        {
            // Niet verder zolang de oefening van deze stap niet gelukt is.
            if (_currentIndex >= 0 && _currentIndex < _activeSteps.Count)
            {
                TutorialTask task = _activeSteps[_currentIndex].task;
                if (task != null && !task.IsComplete) return;
            }

            if (_currentIndex >= _activeSteps.Count - 1)
            {
                FinishTutorial();
                return;
            }

            ShowStep(_currentIndex + 1);
        }

        public void Previous()
        {
            if (_currentIndex < 0) return;

            // Op de eerste stap brengt "vorige" je terug naar de taalkeuze,
            // voor wie per ongeluk de verkeerde taal koos.
            if (_currentIndex == 0)
            {
                BackToLanguage();
                return;
            }
            ShowStep(_currentIndex - 1);
        }

        private void BackToLanguage()
        {
            if (_celebrate != null) { StopCoroutine(_celebrate); _celebrate = null; }
            StartTask(null);
            if (_voiceSource != null) _voiceSource.Stop();
            if (_videoPlayer != null) _videoPlayer.Stop();
            _currentIndex = -1;
            if (_tutorialPanel != null) _tutorialPanel.SetActive(false);
            if (_languagePanel != null) _languagePanel.SetActive(true);
            Highlight(_introHighlight);
        }

        [Header("Gelukt!")]
        [Tooltip("Confetti die ontploft zodra een opdracht gelukt is.")]
        [SerializeField] private ParticleSystem[] _confetti = new ParticleSystem[0];
        [Tooltip("Even genieten van de confetti, daarna automatisch naar de volgende stap.")]
        [SerializeField] private float _autoNextDelay = 1.8f;
        [SerializeField] private AudioClip _successSound;

        private Coroutine _celebrate;

        private IEnumerator Celebrate(int stepIndex)
        {
            foreach (var c in _confetti) if (c != null) { c.Clear(); c.Play(); }
            if (_successSound != null && _voiceSource != null) _voiceSource.PlayOneShot(_successSound);
            yield return new WaitForSeconds(_autoNextDelay);
            _celebrate = null;
            if (_currentIndex == stepIndex && !_finished) Next();
        }

        /// <summary>Speelt video en voice-over van de huidige stap opnieuw af.</summary>
        public void Replay()
        {
            if (_currentIndex < 0 || _currentIndex >= _activeSteps.Count) return;
            PlayStepMedia(_activeSteps[_currentIndex]);
        }

        /// <summary>Slaat de rest van de tutorial over en gaat naar de oefening.</summary>
        public void Skip()
        {
            FinishTutorial();
        }

        private void ShowStep(int index)
        {
            if (_activeSteps.Count == 0)
            {
                Debug.LogWarning("[TutorialManager] Er zijn geen stappen ingesteld.");
                return;
            }

            if (_celebrate != null) { StopCoroutine(_celebrate); _celebrate = null; }
            _currentIndex = Mathf.Clamp(index, 0, _activeSteps.Count - 1);
            _stepStartTime = Time.time;

            TutorialStep step = _activeSteps[_currentIndex];

            StartTask(step.task);
            Highlight(step.highlight);
            UpdatePanelPose();

            RefreshTexts();
            PlayStepMedia(step);

            // ook op stap 1 actief: dan gaat het terug naar de taalkeuze
            if (_previousButton != null)
                _previousButton.interactable = true;
        }

        private void StartTask(TutorialTask task)
        {
            if (_activeTask == task) return;

            if (_activeTask != null)
            {
                _activeTask.Changed -= OnTaskChanged;
                _activeTask.End();
            }

            _activeTask = task;

            if (_activeTask != null)
            {
                _activeTask.Changed += OnTaskChanged;
                _activeTask.Begin();
            }
        }

        private void OnTaskChanged()
        {
            RefreshTexts();
            UpdatePanelPose();

            // Opdracht gelukt: confetti en vanzelf door naar de volgende stap.
            if (_activeTask != null && _activeTask.IsComplete && _celebrate == null)
                _celebrate = StartCoroutine(Celebrate(_currentIndex));
        }

        private Transform _panelTarget;
        private Coroutine _panelMove;

        /// <summary>
        /// Schuift het scherm naar de plaats die bij deze stap hoort, zodat de leerling
        /// het na het teleporteren gewoon voor zich heeft en niet opzij moet kijken.
        /// </summary>
        private void UpdatePanelPose()
        {
            if (_panelRoot == null || _currentIndex < 0 || _currentIndex >= _activeSteps.Count) return;

            TutorialStep step = _activeSteps[_currentIndex];
            Transform target = step.panelPose;
            if (step.panelPoseWhenDone != null && step.task != null && step.task.IsComplete)
                target = step.panelPoseWhenDone;
            if (target == null || target == _panelTarget) return;

            _panelTarget = target;
            if (_panelMove != null) StopCoroutine(_panelMove);
            _panelMove = StartCoroutine(MovePanel(target));
        }

        private IEnumerator MovePanel(Transform target)
        {
            Vector3 fromPos = _panelRoot.position;
            Quaternion fromRot = _panelRoot.rotation;
            float duration = Mathf.Max(0.01f, _panelMoveSeconds);

            for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                _panelRoot.SetPositionAndRotation(Vector3.Lerp(fromPos, target.position, k),
                                                  Quaternion.Slerp(fromRot, target.rotation, k));
                yield return null;
            }

            _panelRoot.SetPositionAndRotation(target.position, target.rotation);
            _panelMove = null;
        }

        private void PlayStepMedia(TutorialStep step)
        {
            // Video
            if (_videoPlayer != null)
            {
                _videoPlayer.Stop();
                _videoPlayer.clip = step.videoClip;
                _videoPlayer.isLooping = true;

                bool hasClip = step.videoClip != null;
                if (hasClip) _videoPlayer.Play();
                if (_videoPlaceholder != null) _videoPlaceholder.SetActive(!hasClip);
            }

            // Voice-over in de gekozen taal
            bool isFrench = LanguageManager.LanguageManagerSingleton != null
                            && LanguageManager.LanguageManagerSingleton.IsFrench;

            AudioClip voice = step.GetVoice(isFrench);
            if (_voiceSource != null)
            {
                _voiceSource.Stop();
                if (voice != null)
                {
                    _voiceSource.clip = voice;
                    _voiceSource.Play();
                }
                else
                {
                    Debug.LogWarning(
                        $"[TutorialManager] Geen voice-over ingesteld voor stap '{step.name}' ({(isFrench ? "FR" : "NL")}).");
                }
            }
        }

        /// <summary>Zet alle zichtbare tekst in de huidige taal.</summary>
        private void RefreshTexts()
        {
            if (_currentIndex < 0 || _currentIndex >= _activeSteps.Count) return;

            TutorialStep step = _activeSteps[_currentIndex];

            if (_titleText != null) _titleText.text = Translate(step.titleKey);
            if (_bodyText != null) _bodyText.text = Translate(step.bodyKey);

            if (_taskText != null)
            {
                bool hasTask = step.task != null && !string.IsNullOrEmpty(step.taskKey);
                _taskText.gameObject.SetActive(hasTask);
                int mark = FeedbackMarks.None;
                if (hasTask)
                {
                    if (step.task.IsComplete)
                    {
                        _taskText.text = Translate(KeyTaskDone);
                        _taskText.color = _taskDoneColor;
                        mark = FeedbackMarks.Correct;
                    }
                    else if (!string.IsNullOrEmpty(step.task.StatusKey))
                    {
                        _taskText.text = Translate(step.task.StatusKey);
                        _taskText.color = _taskRetryColor;
                        mark = FeedbackMarks.Wrong;
                    }
                    else
                    {
                        _taskText.text = Translate(step.taskKey);
                        _taskText.color = _taskPendingColor;
                    }
                }
                // correct/niet correct: kleur én symbool
                FeedbackMarks.SetUI(_taskText, mark);
            }

            // enkel getallen, bv. "2/7"
            if (_stepCounterText != null)
                _stepCounterText.text = (_currentIndex + 1) + "/" + _activeSteps.Count;

            // zichtbare tekstlabels bij de knoppen; op de eerste en laatste stap zeggen ze wat er gebeurt
            bool isFirstStep = _currentIndex == 0;
            bool isLastStep = _currentIndex >= _activeSteps.Count - 1;
            if (_previousLabel != null) _previousLabel.text = Translate(KeyPrevious);
            if (_nextLabel != null) _nextLabel.text = Translate(isLastStep ? KeyStart : (isFirstStep ? KeyBegin : KeyNext));
            if (_replayLabel != null) _replayLabel.text = Translate(KeyReplay);
            if (_skipLabel != null) _skipLabel.text = Translate(isFirstStep ? KeyKnowVR : KeySkip);
        }

        private static string Translate(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (LanguageManager.LanguageManagerSingleton == null) return key;
            return LanguageManager.LanguageManagerSingleton.GetTranslation(key);
        }

        private void FinishTutorial()
        {
            if (_finished) return;
            _finished = true;

            if (_voiceSource != null) _voiceSource.Stop();
            if (_videoPlayer != null) _videoPlayer.Stop();

            StartTask(null);
            Highlight(ControllerButtons.None);

            if (string.IsNullOrEmpty(_nextSceneName))
            {
                Debug.LogError("[TutorialManager] Geen scenenaam ingesteld om naar door te gaan.");
                return;
            }

            SceneManager.LoadScene(_nextSceneName);
        }
    }
}
