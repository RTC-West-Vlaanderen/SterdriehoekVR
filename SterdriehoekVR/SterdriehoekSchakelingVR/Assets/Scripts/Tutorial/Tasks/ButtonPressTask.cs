using UnityEngine;
using UnityEngine.UI;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Opdracht "knoppen bedienen": druk op de blauwe knop op het oefenpaneel,
    /// met de straal en de trekker of door de knop aan te raken.
    /// </summary>
    public class ButtonPressTask : TutorialTask
    {
        [SerializeField] private Button _button;

        protected override void OnBegin()
        {
            if (_button != null) _button.onClick.AddListener(Complete);
        }

        protected override void OnEnd()
        {
            if (_button != null) _button.onClick.RemoveListener(Complete);
        }
    }
}
