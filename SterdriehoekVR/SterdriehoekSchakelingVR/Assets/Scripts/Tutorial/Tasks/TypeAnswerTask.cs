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

        private void Check()
        {
            CheckValue(null);
        }

        private void CheckValue(string submitted)
        {
            if (IsComplete || _inputField == null) return;

            bool correct = _inputField.text.Trim() == _expected
                           || (submitted != null && submitted.Trim() == _expected);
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
