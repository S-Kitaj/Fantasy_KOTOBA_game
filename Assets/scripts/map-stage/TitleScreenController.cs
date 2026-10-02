using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TitleScreenController : MonoBehaviour
{
    [Header("Start Game")]
    [SerializeField] private string tutorialSceneName;
    [SerializeField] private Button playButton;

    [Header("Optional Fade")]
    [Tooltip("画面全体を覆う黒いImageに付けたCanvasGroup。未設定ならすぐにシーンを切り替えます。")]
    [SerializeField] private CanvasGroup fadeOverlay;
    [SerializeField, Min(0f)] private float fadeSeconds = 0.4f;

    private bool isLoading;

    private void Awake()
    {
        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.alpha = 0f;
            fadeOverlay.interactable = false;
            fadeOverlay.blocksRaycasts = false;
        }
    }

    // Play Button の On Click() から呼ぶ。
    public void PlayGame()
    {
        if (isLoading) return;

        if (string.IsNullOrWhiteSpace(tutorialSceneName) ||
            !Application.CanStreamedLevelBeLoaded(tutorialSceneName))
        {
            Debug.LogError("TitleScreenController: Tutorial Scene Name と Build Profiles の Scene List を確認してください。", this);
            return;
        }

        isLoading = true;
        if (playButton != null) playButton.interactable = false;

        if (fadeOverlay == null || fadeSeconds <= 0f)
            SceneManager.LoadScene(tutorialSceneName);
        else
            StartCoroutine(FadeAndLoad());
    }

    private IEnumerator FadeAndLoad()
    {
        fadeOverlay.blocksRaycasts = true;
        float elapsed = 0f;

        while (elapsed < fadeSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeOverlay.alpha = Mathf.Clamp01(elapsed / fadeSeconds);
            yield return null;
        }

        fadeOverlay.alpha = 1f;
        SceneManager.LoadScene(tutorialSceneName);
    }
}
