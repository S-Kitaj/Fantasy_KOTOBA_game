using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 常に有効なオブジェクトに付ける。表示するPanel自体には付けない。
public class TutorialCompleteUI : MonoBehaviour
{
    [SerializeField] private WordPuzzleManager puzzleManager;
    [SerializeField] private WordPuzzleStageData tutorialStage;
    [SerializeField] private GameObject completePanel;
    [SerializeField] private CanvasGroup panelCanvasGroup;
    [Tooltip("Complete Panel の子に置く、画面全体を覆う Image です。クリア表示より前に描画します。")]
    [SerializeField] private Image dimOverlay;
    [Tooltip("クリア文字とマップへのボタンをまとめた親の RectTransform です。")]
    [SerializeField] private RectTransform clearContent;
    [SerializeField] private string mapSceneName;

    [Header("Clear Animation")]
    [SerializeField, Min(0f)] private float fadeSeconds = 0.45f;
    [SerializeField, Min(0f)] private float dropSeconds = 0.7f;
    [SerializeField, Min(0f)] private float dropDistance = 220f;
    [SerializeField] private Color dimColor = new Color(0.02f, 0.03f, 0.08f, 0.3f);
    [SerializeField] private AudioSource clearAudioSource;
    [SerializeField] private AudioClip clearSound;

    private Coroutine showCoroutine;
    private Vector2 clearRestPosition;

    private void Awake()
    {
        if (clearContent != null)
            clearRestPosition = clearContent.anchoredPosition;

        if (completePanel != null) completePanel.SetActive(false);
    }

    // WordPuzzleManager の On Sequence Completed に登録する。
    public void Show()
    {
        if (puzzleManager == null || tutorialStage == null ||
            puzzleManager.ActiveStage != tutorialStage)
            return;

        if (completePanel == null || panelCanvasGroup == null ||
            dimOverlay == null || clearContent == null)
        {
            Debug.LogError("TutorialCompleteUI: Complete Panel、Panel Canvas Group、Dim Overlay、Clear Content を設定してください。", this);
            return;
        }

        if (showCoroutine != null) StopCoroutine(showCoroutine);
        dimOverlay.color = dimColor;
        dimOverlay.raycastTarget = true;
        dimOverlay.transform.SetAsFirstSibling();
        clearContent.SetAsLastSibling();
        clearContent.anchoredPosition = clearRestPosition + Vector2.up * dropDistance;
        completePanel.SetActive(true);
        panelCanvasGroup.alpha = 0f;
        panelCanvasGroup.interactable = false;
        panelCanvasGroup.blocksRaycasts = true;

        if (clearAudioSource != null && clearAudioSource.isActiveAndEnabled && clearSound != null)
            clearAudioSource.PlayOneShot(clearSound);

        showCoroutine = StartCoroutine(AnimateShow());
    }

    private IEnumerator AnimateShow()
    {
        float elapsed = 0f;
        float duration = Mathf.Max(fadeSeconds, dropSeconds);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            panelCanvasGroup.alpha = fadeSeconds > 0f
                ? Mathf.Clamp01(elapsed / fadeSeconds) : 1f;

            float t = dropSeconds > 0f ? Mathf.Clamp01(elapsed / dropSeconds) : 1f;
            float remaining = t - 1f;
            float eased = 1f + 2.70158f * remaining * remaining * remaining
                + 1.70158f * remaining * remaining;
            clearContent.anchoredPosition = Vector2.LerpUnclamped(
                clearRestPosition + Vector2.up * dropDistance, clearRestPosition, eased);
            yield return null;
        }

        panelCanvasGroup.alpha = 1f;
        clearContent.anchoredPosition = clearRestPosition;
        panelCanvasGroup.interactable = true;
        panelCanvasGroup.blocksRaycasts = true;
        showCoroutine = null;
    }

    // 「マップへ」Button の On Click に登録する。
    public void OpenMap()
    {
        if (string.IsNullOrWhiteSpace(mapSceneName) ||
            !Application.CanStreamedLevelBeLoaded(mapSceneName))
        {
            Debug.LogError("TutorialCompleteUI: Map Scene Name と Build Profiles の Scene List を確認してください。", this);
            return;
        }

        SceneManager.LoadScene(mapSceneName);
    }
}
