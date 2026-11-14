using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WordCreation.SeekWords
{
    [RequireComponent(typeof(Image))]
    public sealed class SeekWordsCell : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] TMP_Text letterText;

        [Header("Remaining Use Marks")]
        [Tooltip("2回マスの文字上部に自動表示する四角いマークの幅・高さ。Canvas上の単位です。色は文字と同じになります。")]
        [SerializeField] Vector2 useMarkSize = new Vector2(2f, 2f);
        [Tooltip("2個のマークの間隔。")]
        [SerializeField, Min(0f)] float useMarkGap = 2f;
        [Tooltip("マスの上端からマークまでの余白。")]
        [SerializeField, Min(0f)] float useMarkTopPadding = 2f;
        [Tooltip("マークの下に確保する、文字との間の余白。")]
        [SerializeField, Min(0f)] float useMarkTextGap = 1f;

        Image background;
        readonly Image[] useMarks = new Image[2];
        RectTransform useMarksRoot;
        TMP_Text marginText;
        Vector4 originalTextMargin;
        public SeekWordsManager Owner { get; private set; }
        public int Index { get; private set; }

        public void Setup(SeekWordsManager owner, int index, string letter)
        {
            Owner = owner; Index = index;
            background = GetComponent<Image>();
            background.raycastTarget = true;
            if (letterText == null) letterText = GetComponentInChildren<TMP_Text>(true);
            if (letterText != null)
            {
                letterText.text = letter; letterText.raycastTarget = false;
                // Setupを繰り返しても、マーク用の上余白を重ねて加算しない。
                if (marginText != letterText)
                { marginText = letterText; originalTextMargin = letterText.margin; }
            }
            RefreshUseMarks(letterText != null ? letterText.color : Color.white);
        }

        public void SetAppearance(Color fill, Color textColor)
        {
            if (background == null) background = GetComponent<Image>();
            background.color = fill;
            if (letterText != null) letterText.color = textColor;
            RefreshUseMarks(textColor);
        }

        void RefreshUseMarks(Color color)
        {
            SeekWordsState state = Owner != null ? Owner.State : null;
            bool doubleUse = state != null && state.IsDoubleUse(Index);
            float width = Mathf.Max(0.5f, useMarkSize.x);
            float height = Mathf.Max(0.5f, useMarkSize.y);
            float top = Mathf.Max(0f, useMarkTopPadding);
            float gap = Mathf.Max(0f, useMarkGap);

            if (letterText != null && marginText == letterText)
            {
                // 文字と重ならないよう上部を空ける。使い切った後も文字位置は維持する。
                Vector4 margin = originalTextMargin;
                if (doubleUse) margin.y += top + height + Mathf.Max(0f, useMarkTextGap);
                if (letterText.margin != margin) letterText.margin = margin;
            }

            int remaining = doubleUse ? Mathf.Clamp(2 - state.UseCountAt(Index), 0, 2) : 0;
            if (remaining == 0)
            {
                if (useMarksRoot != null && useMarksRoot.gameObject.activeSelf)
                    useMarksRoot.gameObject.SetActive(false);
                return;
            }

            EnsureUseMarks();
            useMarksRoot.anchoredPosition = new Vector2(0f, -top);
            useMarksRoot.sizeDelta = new Vector2(remaining * width + (remaining - 1) * gap, height);
            for (int i = 0; i < useMarks.Length; i++)
            {
                Image mark = useMarks[i];
                bool visible = i < remaining;
                if (mark.gameObject.activeSelf != visible) mark.gameObject.SetActive(visible);
                if (!visible) continue;
                mark.color = color;
                mark.rectTransform.sizeDelta = new Vector2(width, height);
                // 残り1個になったら、文字の真上の中央に置く。
                mark.rectTransform.anchoredPosition = new Vector2(
                    (i - (remaining - 1) * 0.5f) * (width + gap), 0f);
            }
            if (!useMarksRoot.gameObject.activeSelf) useMarksRoot.gameObject.SetActive(true);
        }

        void EnsureUseMarks()
        {
            if (useMarksRoot != null) return;
            var group = new GameObject("RemainingUseMarks", typeof(RectTransform), typeof(LayoutElement));
            group.layer = gameObject.layer;
            group.GetComponent<LayoutElement>().ignoreLayout = true;
            useMarksRoot = (RectTransform)group.transform;
            useMarksRoot.SetParent(transform, false);
            useMarksRoot.anchorMin = useMarksRoot.anchorMax = useMarksRoot.pivot = new Vector2(0.5f, 1f);
            for (int i = 0; i < useMarks.Length; i++)
            {
                var obj = new GameObject("UseMark_" + (i + 1), typeof(RectTransform),
                    typeof(CanvasRenderer), typeof(Image));
                obj.layer = gameObject.layer;
                obj.transform.SetParent(useMarksRoot, false);
                Image mark = obj.GetComponent<Image>();
                mark.raycastTarget = false;
                RectTransform rect = mark.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                useMarks[i] = mark;
            }
        }

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;
        public void OnPointerDown(PointerEventData eventData)
        { if (Owner != null) Owner.BeginDrag(this, eventData); }
        public void OnBeginDrag(PointerEventData eventData)
        { if (Owner != null) Owner.MoveDrag(eventData); }
        public void OnDrag(PointerEventData eventData)
        { if (Owner != null) Owner.MoveDrag(eventData); }
        public void OnPointerUp(PointerEventData eventData)
        { if (Owner != null) Owner.EndDrag(eventData); }
        public void OnEndDrag(PointerEventData eventData)
        { if (Owner != null) Owner.EndDrag(eventData); }
    }
}
