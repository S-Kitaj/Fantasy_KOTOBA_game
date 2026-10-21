using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WordCreation.SwapCrossword
{
    [RequireComponent(typeof(Image))]
    public sealed class SwapCrosswordCell : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] TMP_Text letterText;
        [Tooltip("任意。マスの左上に置く小さな番号表示です。")]
        [SerializeField] TMP_Text numberText;
        Image background;
        SwapCrosswordManager owner;
        int index;

        public void Setup(SwapCrosswordManager manager, int cellIndex, string letter, int number)
        {
            owner = manager;
            index = cellIndex;
            background = GetComponent<Image>();
            background.raycastTarget = true;
            if (letterText == null) letterText = GetComponentInChildren<TMP_Text>(true);
            SetLetter(letter);
            if (numberText != null)
            {
                numberText.text = number > 0 ? number.ToString() : "";
                numberText.raycastTarget = false;
            }
        }

        public void SetLetter(string letter)
        {
            if (letterText == null) return;
            letterText.text = letter;
            letterText.raycastTarget = false;
        }

        public void SetAppearance(Color fill, Color textColor)
        {
            if (background == null) background = GetComponent<Image>();
            background.color = fill;
            if (letterText != null) letterText.color = textColor;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && owner != null)
                owner.SelectCell(index);
        }
    }
}
