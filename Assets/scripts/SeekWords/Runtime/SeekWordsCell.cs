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
        Image background;
        public SeekWordsManager Owner { get; private set; }
        public int Index { get; private set; }

        public void Setup(SeekWordsManager owner, int index, string letter)
        {
            Owner = owner; Index = index;
            background = GetComponent<Image>();
            background.raycastTarget = true;
            if (letterText == null) letterText = GetComponentInChildren<TMP_Text>(true);
            if (letterText != null)
            { letterText.text = letter; letterText.raycastTarget = false; }
        }

        public void SetAppearance(Color fill, Color textColor)
        {
            if (background == null) background = GetComponent<Image>();
            background.color = fill;
            if (letterText != null) letterText.color = textColor;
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
