using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 鏡をクリックする Button 自身に付ける。
// 指定秒数後に案内を表示し、鏡をクリックしたら非表示にする。
[RequireComponent(typeof(Button))]
public sealed class MirrorClickPrompt : MonoBehaviour
{
    [Header("Prompt Text")]
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private string message = "鏡に触れる";
    [SerializeField, Min(0f)] private float delaySeconds = 2f;

    [Header("Optional Background")]
    [Tooltip("背景用のUI Image。未設定なら文字だけを表示します。")]
    [SerializeField] private Image promptBackground;
    [Tooltip("ON: 文字と背景画像を表示 / OFF: 文字のみ表示")]
    [SerializeField] private bool showBackground = false;

    private Button mirrorButton;
    private float elapsed;
    private bool clicked;
    private bool promptVisible;

    private void Awake()
    {
        mirrorButton = GetComponent<Button>();
        mirrorButton.onClick.AddListener(OnMirrorClicked);

        if (promptText != null)
        {
            promptText.text = message;
            promptText.raycastTarget = false;
        }

        if (promptBackground != null)
            promptBackground.raycastTarget = false;

        HidePrompt();
    }

    private void OnEnable()
    {
        elapsed = 0f;
        clicked = false;
        HidePrompt();
    }

    private void Update()
    {
        if (clicked || promptText == null || mirrorButton == null || !mirrorButton.interactable)
            return;

        elapsed += Time.unscaledDeltaTime;
        if (elapsed < delaySeconds)
            return;

        if (!promptVisible)
        {
            ShowPrompt();
            promptVisible = true;
        }

        // 再生中に Show Background を切り替えた場合にも反映する。
        if (promptBackground != null)
            promptBackground.enabled = showBackground;
    }

    private void ShowPrompt()
    {
        // Image.enabled だけでは、背景オブジェクトが非アクティブの場合に表示されない。
        // 背景がテキストの親であっても「文字だけ表示」を可能にするため、
        // 背景の GameObject はアクティブにし、画像そのものを enabled で切り替える。
        if (promptBackground != null)
        {
            promptBackground.gameObject.SetActive(true);
            promptBackground.enabled = showBackground;
        }

        if (promptText != null)
            promptText.gameObject.SetActive(true);
    }

    private void OnMirrorClicked()
    {
        clicked = true;
        HidePrompt();
    }

    private void OnDisable() => HidePrompt();

    private void OnDestroy()
    {
        if (mirrorButton != null)
            mirrorButton.onClick.RemoveListener(OnMirrorClicked);
    }

    private void HidePrompt()
    {
        promptVisible = false;

        if (promptText != null)
            promptText.gameObject.SetActive(false);

        // 背景 GameObject は無効にせず、Image の描画だけ止める。
        if (promptBackground != null)
            promptBackground.enabled = false;
    }
}
