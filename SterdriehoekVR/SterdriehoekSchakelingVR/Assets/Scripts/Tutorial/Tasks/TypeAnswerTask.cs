using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Opdracht "antwoorden intypen": typ een waarde met het toetsenbord en bevestig.
    /// Klopt de waarde niet, dan krijgt de leerling de vraag het opnieuw te proberen.
    /// </summary>
    public class TypeAnswerTask : TutorialTask
    {
        [SerializeField] private TMP_InputField _inputField;
        [SerializeField] private Button _confirmButton;

        [Tooltip("De waarde die de leerling moet intypen.")]
        [SerializeField] private string _expected = "400";

        [Tooltip("Key uit languageData.json die getoond wordt bij een fout antwoord.")]
        [SerializeField] private string _wrongKey = "tut_task_retry";

        private UnityEngine.XR.Interaction.Toolkit.Samples.SpatialKeyboard.XRKeyboardDisplay _display;

        protected override void OnBegin()
        {
            if (_confirmButton != null) _confirmButton.onClick.AddListener(Check);
            if (_inputField != null)
            {
                _inputField.onSubmit.AddListener(OnSubmit);

                // Zoals in de oefening: Enter op het toetsenbord bevestigt ook.
                _display = _inputField.GetComponent<UnityEngine.XR.Interaction.Toolkit.Samples.SpatialKeyboard.XRKeyboardDisplay>();
                if (_display != null) _display.onTextSubmitted.AddListener(OnSubmit);
            }
        }

        protected override void OnEnd()
        {
            if (_confirmButton != null) _confirmButton.onClick.RemoveListener(Check);
            if (_inputField != null) _inputField.onSubmit.RemoveListener(OnSubmit);
            if (_display != null) _display.onTextSubmitted.RemoveListener(OnSubmit);

            // Het toetsenbord mag niet blijven zweven als de leerling verder gaat.
            var keyboard = UnityEngine.XR.Interaction.Toolkit.Samples.SpatialKeyboard.GlobalNonNativeKeyboard.instance;
            if (keyboard != null) keyboard.HideKeyboard();
        }

        private void OnSubmit(string value)
        {
            CheckValue(value);
        }

        [Tooltip("Tekst vlak onder de bevestigknop die meteen toont of het antwoord juist is.")]
        [SerializeField] private TMP_Text _feedback;
        [SerializeField] private string _rightKey = "tut_answer_right";
        [SerializeField] private Color _rightColor = new Color(0.40f, 0.90f, 0.45f);
        [SerializeField] private Color _wrongColor = new Color(1f, 0.65f, 0.25f);

        private void Check()
        {
            // Ook wat al op het toetsenbord getypt is meetellen, als de leerling
            // meteen op Bevestigen drukt zonder eerst Enter te geven.
            string typed = null;
            var global = UnityEngine.XR.Interaction.Toolkit.Samples.SpatialKeyboard.GlobalNonNativeKeyboard.instance;
            if (global != null && global.keyboard != null && global.keyboard.isOpen)
            {
                typed = global.keyboard.text;
                if (_inputField != null && !string.IsNullOrEmpty(typed)) _inputField.text = typed;
            }
            CheckValue(typed);
        }

        private void ShowFeedback(bool right)
        {
            if (_feedback == null) return;
            _feedback.gameObject.SetActive(true);
            _feedback.text = Translate(right ? _rightKey : _wrongKey);
            _feedback.color = right ? _rightColor : _wrongColor;
            FeedbackMarks.SetUI(_feedback, right ? FeedbackMarks.Correct : FeedbackMarks.Wrong);
        }

        private static string Translate(string key)
        {
            var lm = LanguageManager.LanguageManagerSingleton;
            return lm != null && lm.IsLoaded ? lm.GetTranslation(key) : key;
        }

        private void CheckValue(string submitted)
        {
            if (IsComplete || _inputField == null) return;

            bool correct = _inputField.text.Trim() == _expected
                           || (submitted != null && submitted.Trim() == _expected);
            ShowFeedback(correct);

            // toetsenbord sluiten: de leerling ziet zo meteen de feedback op het paneel
            var kbm = UnityEngine.XR.Interaction.Toolkit.Samples.SpatialKeyboard.GlobalNonNativeKeyboard.instance;
            if (correct && kbm != null) kbm.HideKeyboard();

            if (correct)
            {
                Complete();
                return;
            }

            StatusKey = _wrongKey;
            RaiseChanged();
        }
    }
}
