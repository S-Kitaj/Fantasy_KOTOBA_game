using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class WordTile : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("References")]
    [SerializeField] private TMP_Text tokenText;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image hoverFillImage;

    [Header("Appearance")]
    [SerializeField] private Sprite normalFrameSprite;
    [SerializeField] private Sprite selectedFrameSprite;
    [SerializeField] private Sprite disabledFrameSprite;
    [SerializeField] private Color hoverFillColor = new Color(0.18f, 0.1f, 0.35f, 0.7f);
    [SerializeField] private Color selectedFillColor = new Color(0.25f, 0.45f, 0.85f, 0.55f);
    [SerializeField] private Color disabledColor = new Color(0.7f, 0.7f, 0.7f, 1f);

    private WordPuzzleManager owner;
    private bool isSelected;
    private bool isInteractable = true;
    private bool isHovered;

    public string Token { get; private set; }

    private void Awake()
    {
        if (backgroundImage == null)
            backgroundImage = GetComponent<Image>();

        if (tokenText == null)
            tokenText = GetComponentInChildren<TMP_Text>(true);

        if (hoverFillImage != null)
            hoverFillImage.raycastTarget = false;

        RefreshVisual();
    }

    public void Initialize(string token, WordPuzzleManager newOwner)
    {
        Token = token;
        owner = newOwner;
        isSelected = false;
        isInteractable = true;
        isHovered = false;

        if (tokenText == null)
            tokenText = GetComponentInChildren<TMP_Text>(true);

        if (tokenText != null)
            tokenText.text = token;
        else
            Debug.LogError("WordTile: 表示用のTMP_Textが見つかりません。", this);

        RefreshVisual();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!isInteractable || owner == null)
            return;

        owner.OnTileClicked(this);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isInteractable)
            return;

        isHovered = true;
        RefreshVisual();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        RefreshVisual();
    }

    public void SetSelected(bool value)
    {
        isSelected = value;
        RefreshVisual();
    }

    public void SetInteractable(bool value)
    {
        isInteractable = value;

        if (!value)
        {
            isSelected = false;
            isHovered = false;
        }

        RefreshVisual();
    }

    private void RefreshVisual()
    {
        if (backgroundImage == null)
            return;

        if (!isInteractable)
        {
            if (disabledFrameSprite != null)
                backgroundImage.sprite = disabledFrameSprite;
            else if (normalFrameSprite != null)
                backgroundImage.sprite = normalFrameSprite;

            backgroundImage.color = disabledColor;
        }
        else
        {
            Sprite frameSprite = isSelected ? selectedFrameSprite : normalFrameSprite;

            if (frameSprite != null)
                backgroundImage.sprite = frameSprite;

            backgroundImage.color = Color.white;
        }

        if (hoverFillImage == null)
            return;

        bool showFill = isInteractable && (isHovered || isSelected);
        hoverFillImage.enabled = showFill;

        if (showFill)
            hoverFillImage.color = isSelected ? selectedFillColor : hoverFillColor;
    }
}
