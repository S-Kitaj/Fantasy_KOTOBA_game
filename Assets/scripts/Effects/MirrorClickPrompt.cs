using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 鏡をクリックする Button 自身に付ける。
// Button が有効になってから待ち、クリックされたら案内を消す。
[RequireComponent(typeof(Button))]
public sealed class MirrorClickPrompt : MonoBehaviour
{
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private string message = "鏡に触れる";
    [SerializeField, Min(0f)] private float delaySeconds = 2f;

    private Button mirrorButton;
    private float elapsed;
    private bool clicked;

    private void Awake()
    {
        mirrorButton = GetComponent<Button>();
        mirrorButton.onClick.AddListener(OnMirrorClicked);

        if (promptText != null)
        {
            promptText.text = message;
            promptText.raycastTarget = false;
            promptText.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        elapsed = 0f;
        clicked = false;
        HideText();
    }

    private void Update()
    {
        if (clicked || promptText == null || mirrorButton == null || !mirrorButton.interactable)
            return;

        elapsed += Time.unscaledDeltaTime;
        if (elapsed >= delaySeconds && !promptText.gameObject.activeSelf)
            promptText.gameObject.SetActive(true);
    }

    private void OnMirrorClicked()
    {
        clicked = true;
        HideText();
    }

    private void OnDisable() => HideText();

    private void OnDestroy()
    {
        if (mirrorButton != null)
            mirrorButton.onClick.RemoveListener(OnMirrorClicked);
    }

    private void HideText()
    {
        if (promptText != null)
            promptText.gameObject.SetActive(false);
    }
}
