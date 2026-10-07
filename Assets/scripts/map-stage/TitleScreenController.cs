using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TitleScreenController : MonoBehaviour
{
    [Header("Start Game")]
    [SerializeField] private string tutorialSceneName;
    [SerializeField] private Button playButton;
    [Tooltip("「はじめから」で、クリア済みの記録を消すかどうかです。テスト中に記録を残したい場合はチェックを外します。")]
    [SerializeField] private bool resetProgressOnNewGame = true;

    [Header("Continue")]
    [Tooltip("「続きから」で開くマップのシーン名です。")]
    [SerializeField] private string mapSceneName;
    [Tooltip("セーブデータが無いときは、このボタンを隠します。")]
    [SerializeField] private Button continueButton;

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

        // セーブデータが無いうちは「続きから」を出さない。
        if (continueButton != null)
            continueButton.gameObject.SetActive(GameProgress.HasSaveData);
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

        // 「はじめから」なので、これまでのクリア記録を消す。
        if (resetProgressOnNewGame)
            GameProgress.ResetAll();

        LoadScene(tutorialSceneName);
    }

    // Continue Button の On Click() から呼ぶ。マップから再開する。
    public void ContinueGame()
    {
        if (isLoading) return;

        if (!GameProgress.HasSaveData)
        {
            Debug.LogWarning("TitleScreenController: セーブデータがありません。", this);
            return;
        }

        if (string.IsNullOrWhiteSpace(mapSceneName) ||
            !Application.CanStreamedLevelBeLoaded(mapSceneName))
        {
            Debug.LogError("TitleScreenController: Map Scene Name と Build Profiles の Scene List を確認してください。", this);
            return;
        }

        LoadScene(mapSceneName);
    }

    private void LoadScene(string sceneName)
    {
        isLoading = true;
        if (playButton != null) playButton.interactable = false;
        if (continueButton != null) continueButton.interactable = false;

        if (fadeOverlay == null || fadeSeconds <= 0f)
            SceneManager.LoadScene(sceneName);
        else
            StartCoroutine(FadeAndLoad(sceneName));
    }

    private IEnumerator FadeAndLoad(string sceneName)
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
        SceneManager.LoadScene(sceneName);
    }
}
