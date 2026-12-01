using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sterdriehoek.Tutorial
{
    /// <summary>
    /// Vinkje en kruis bij correct/niet correct, zodat de feedback niet enkel op kleur
    /// steunt. De lettertypes hebben geen ✓/✕, daarom zijn het afbeeldingen
    /// (Resources/Feedback/mark_correct en mark_wrong).
    /// </summary>
    public static class FeedbackMarks
    {
        public const int None = 0;
        public const int Correct = 1;
        public const int Wrong = -1;

        private const string MarkName = "FeedbackMark";
        private static Sprite _correct, _wrong;

        public static Sprite CorrectSprite { get { if (_correct == null) _correct = Resources.Load<Sprite>("Feedback/mark_correct"); return _correct; } }
        public static Sprite WrongSprite { get { if (_wrong == null) _wrong = Resources.Load<Sprite>("Feedback/mark_wrong"); return _wrong; } }

        /// <summary>Zet een vinkje of kruis links naast de tekst (of verbergt het bij None).</summary>
        public static void SetUI(TMP_Text text, int state)
        {
            if (text == null) return;
            Transform existing = text.transform.Find(MarkName);
            Image mark = existing != null ? existing.GetComponent<Image>() : null;

            bool show = state != None && text.gameObject.activeInHierarchy && !string.IsNullOrEmpty(text.text);
            if (!show)
            {
                if (mark != null) mark.gameObject.SetActive(false);
                return;
            }

            if (mark == null)
            {
                var go = new GameObject(MarkName, typeof(RectTransform), typeof(Image));
                go.layer = text.gameObject.layer;
                go.transform.SetParent(text.transform, false);
                mark = go.GetComponent<Image>();
                mark.raycastTarget = false;
                mark.preserveAspect = true;
            }

            mark.sprite = state == Correct ? CorrectSprite : WrongSprite;
            mark.gameObject.SetActive(true);

            // links van de zichtbare tekst, verticaal gecentreerd op de eerste regel
            text.ForceMeshUpdate();
            Bounds b = text.textBounds;
            float size = text.fontSize * 1.25f;
            var rt = (RectTransform)mark.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            Vector2 pivotOffset = new Vector2((0.5f - text.rectTransform.pivot.x) * text.rectTransform.rect.width,
                                              (0.5f - text.rectTransform.pivot.y) * text.rectTransform.rect.height);
            float y = text.textInfo.lineCount > 0 ? (text.textInfo.lineInfo[0].ascender + text.textInfo.lineInfo[0].descender) * 0.5f : b.center.y;
            rt.anchoredPosition = new Vector2(b.min.x - size * 0.25f, y) - pivotOffset;
        }

        /// <summary>
        /// Zet een vinkje of kruis rechts naast een UI-element (bv. een invulvak), buiten
        /// eventuele maskers van de tekst zelf.
        /// </summary>
        public static void SetBeside(RectTransform target, int state)
        {
            if (target == null) return;
            Transform existing = target.Find(MarkName);
            Image mark = existing != null ? existing.GetComponent<Image>() : null;
            if (state == None)
            {
                if (mark != null) mark.gameObject.SetActive(false);
                return;
            }
            if (mark == null)
            {
                var go = new GameObject(MarkName, typeof(RectTransform), typeof(Image));
                go.layer = target.gameObject.layer;
                go.transform.SetParent(target, false);
                mark = go.GetComponent<Image>();
                mark.raycastTarget = false;
                mark.preserveAspect = true;
            }
            mark.sprite = state == Correct ? CorrectSprite : WrongSprite;
            float size = Mathf.Max(24f, target.rect.height * 0.8f);
            var rt = (RectTransform)mark.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = new Vector2(size * 0.2f, 0f);
            mark.gameObject.SetActive(true);
        }

        /// <summary>
        /// Toont een vinkje of kruis boven een plek in de wereld (bv. een klem). Het merk
        /// draait mee naar de speler. Geeft het (hergebruikte) merk terug.
        /// </summary>
        public static GameObject ShowWorld(Transform anchor, bool correct, GameObject mark, Vector3 offset, float sizeMeters = 0.045f)
        {
            if (anchor == null) return mark;
            if (mark == null)
            {
                mark = new GameObject(MarkName, typeof(RectTransform), typeof(Canvas), typeof(FeedbackBillboard));
                var canvas = mark.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.sortingOrder = 50;
                var rt = (RectTransform)mark.transform;
                rt.sizeDelta = new Vector2(100f, 100f);
                var img = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                img.transform.SetParent(mark.transform, false);
                var irt = (RectTransform)img.transform;
                irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one; irt.offsetMin = irt.offsetMax = Vector2.zero;
                var image = img.GetComponent<Image>();
                image.raycastTarget = false;
                image.preserveAspect = true;
            }
            mark.transform.SetParent(anchor, false);
            mark.transform.localScale = Vector3.one;
            Vector3 world = anchor.position + offset;
            mark.transform.SetParent(null, true);
            mark.transform.position = world;
            mark.transform.localScale = Vector3.one * (sizeMeters / 100f);
            mark.GetComponentInChildren<Image>().sprite = correct ? CorrectSprite : WrongSprite;
            mark.SetActive(true);
            return mark;
        }

        public static void HideWorld(GameObject mark)
        {
            if (mark != null) mark.SetActive(false);
        }
    }
}
