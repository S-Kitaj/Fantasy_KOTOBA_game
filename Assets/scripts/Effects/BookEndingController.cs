using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Revision 02: AwakeではSource Imageを変更せず、閉じる演出中だけ連番を設定する。
// 常に有効な EndingDirector に付ける。PuzzleUI の子には置かない。
// SeekWordsStageSequence.On Stage Completed から BeginEnding() を呼ぶ。
public sealed class BookEndingController : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Image bookImage;
    [SerializeField] private CanvasGroup puzzleUI;
    [SerializeField] private CanvasGroup finGroup;
    [Tooltip("最前面・全画面の黒い Image。最初から有効にしておきます。")]
    [SerializeField] private Image blackOverlay;

    [Header("Book Frames")]
    [Tooltip("全コマ480x270。0=開いた本、最後=FIN.の文字がない裏表紙。")]
    [SerializeField] private Sprite[] closeFrames;
    [SerializeField, Min(1f)] private float framesPerSecond = 10f;

    [Header("Timing (seconds)")]
    [SerializeField, Min(0f)] private float solvedHoldSeconds = 0.4f;
    [SerializeField, Min(0f)] private float puzzleFadeSeconds = 0.3f;
    [SerializeField, Min(0f)] private float closedHoldSeconds = 0.5f;
    [SerializeField, Min(0f)] private float finFadeSeconds = 1.2f;
    [SerializeField, Min(0f)] private float finHoldSeconds = 2.5f;
    [SerializeField, Min(0f)] private float blackoutSeconds = 1.2f;
    [SerializeField, Min(0f)] private float blackHoldSeconds = 0.3f;

    [Header("Sound (optional)")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip pageMoveSound;
    [SerializeField] private AudioClip bookClosedSound;
    [Tooltip("暗転時にフェードアウトする BGM。Sfx Source とは別にします。")]
    [SerializeField] private AudioSource bgmSource;

    [Header("Clear and Credits")]
    [SerializeField] private string creditsSceneName = "credit";
    [Tooltip("独立したゲーム全体のクリア記録。既存のセーブだけを使うなら空欄にします。")]
    [SerializeField] private string clearedPlayerPrefsKey = "SeekWords.GameCleared";
    [Tooltip("入力停止など。ここにシーン移動は登録しません。")]
    [SerializeField] private UnityEvent onEndingStarted = new UnityEvent();
    [Tooltip("FIN.の表示完了時。StageClearRecorder.RecordSeekWords 等を登録できます。")]
    [SerializeField] private UnityEvent onGameCleared = new UnityEvent();

    public bool IsPlaying { get; private set; }

    private void Awake()
    {
        if (bookImage != null)
        {
            bookImage.enabled = true;
            bookImage.raycastTarget = false;
            // InspectorのSource Image（Ehon1_0等）をそのまま使う。
            // Close Framesの画像は、追加パズル完了後のPlayEndingでのみ適用する。
        }
        if (finGroup != null)
        {
            finGroup.gameObject.SetActive(true);
            finGroup.alpha = 0f;
            finGroup.interactable = false;
            finGroup.blocksRaycasts = false;
        }
        if (blackOverlay != null)
        {
            blackOverlay.gameObject.SetActive(true);
            blackOverlay.enabled = true;
            blackOverlay.color = new Color(0f, 0f, 0f, 0f);
            blackOverlay.raycastTarget = false;
        }
    }

    public void BeginEnding()
    {
        if (IsPlaying || !isActiveAndEnabled) return;
        if (!ValidateSetup()) return;
        IsPlaying = true; // イベントが重複しても1回だけ再生する。

        // 透明でも全画面の Image でポインター入力を遮断する。
        // キーボード直読みの入力は On Ending Started から別途止める。
        blackOverlay.raycastTarget = true;
        puzzleUI.interactable = false;
        puzzleUI.blocksRaycasts = false;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        onEndingStarted.Invoke();
        StartCoroutine(PlayEnding());
    }

    private bool ValidateSetup()
    {
        if (bookImage == null || puzzleUI == null || finGroup == null || blackOverlay == null)
            return SetupError("Book Image / Puzzle UI / Fin Group / Black Overlay を設定してください。");
        if (!bookImage.gameObject.activeInHierarchy || !finGroup.gameObject.activeInHierarchy ||
            !blackOverlay.gameObject.activeInHierarchy)
            return SetupError("Book Image / Fin Group / Black Overlay とその親を有効にしてください。");
        if (transform.IsChildOf(puzzleUI.transform) || bookImage.transform.IsChildOf(puzzleUI.transform) ||
            finGroup.transform.IsChildOf(puzzleUI.transform) || blackOverlay.transform.IsChildOf(puzzleUI.transform))
            return SetupError("EndingDirector / BookImage / FinGroup / BlackOverlay を PuzzleUI の外に置いてください。");
        if (closeFrames == null || closeFrames.Length < 2)
            return SetupError("Close Frames に開いた本から裏表紙までの連番画像を2枚以上設定してください。");
        for (int i = 0; i < closeFrames.Length; i++)
            if (closeFrames[i] == null)
                return SetupError("Close Frames の Element " + i + " が空です。");
        if (string.IsNullOrWhiteSpace(creditsSceneName) ||
            !Application.CanStreamedLevelBeLoaded(creditsSceneName))
            return SetupError("クレジットのシーン名と、Build Profiles の有効な Scene List を確認してください。");
        return true;
    }

    private bool SetupError(string message)
    {
        Debug.LogError("BookEndingController: " + message, this);
        return false;
    }

    private IEnumerator PlayEnding()
    {
        yield return Pause(solvedHoldSeconds);
        yield return FadeGroup(puzzleUI, 0f, puzzleFadeSeconds);

        PlaySound(pageMoveSound);
        for (int i = 0; i < closeFrames.Length; i++)
        {
            bookImage.sprite = closeFrames[i];
            // SetNativeSize は呼ばない。全フレームの位置と大きさを固定する。
            if (i == closeFrames.Length - 1) PlaySound(bookClosedSound);
            yield return new WaitForSecondsRealtime(1f / Mathf.Max(1f, framesPerSecond));
        }

        yield return Pause(closedHoldSeconds);
        yield return FadeGroup(finGroup, 1f, finFadeSeconds);

        if (!string.IsNullOrWhiteSpace(clearedPlayerPrefsKey))
        {
            PlayerPrefs.SetInt(clearedPlayerPrefsKey, 1);
            PlayerPrefs.Save();
        }
        onGameCleared.Invoke();

        yield return Pause(finHoldSeconds);
        yield return FadeToBlack();
        yield return Pause(blackHoldSeconds);

        // 前の画面がポーズ中でも次のシーンを通常速度で開始する。
        Time.timeScale = 1f;
        AsyncOperation loading = SceneManager.LoadSceneAsync(creditsSceneName, LoadSceneMode.Single);
        if (loading != null)
            while (!loading.isDone) yield return null;
    }

    private IEnumerator FadeToBlack()
    {
        float initialVolume = bgmSource != null ? bgmSource.volume : 0f;
        float elapsed = 0f;
        while (elapsed < blackoutSeconds)
        {
            float t = Mathf.Clamp01(elapsed / blackoutSeconds);
            blackOverlay.color = new Color(0f, 0f, 0f, t);
            if (bgmSource != null) bgmSource.volume = Mathf.Lerp(initialVolume, 0f, t);
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
        blackOverlay.color = Color.black;
        if (bgmSource != null)
        {
            bgmSource.Stop();
            // DontDestroyOnLoad の音源を次のシーンで再利用するときに備える。
            bgmSource.volume = initialVolume;
        }
    }

    private static IEnumerator FadeGroup(CanvasGroup group, float target, float duration)
    {
        float start = group.alpha;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            group.alpha = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / duration));
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
        group.alpha = target;
    }

    private static IEnumerator Pause(float duration)
    {
        if (duration > 0f) yield return new WaitForSecondsRealtime(duration);
    }

    private void PlaySound(AudioClip clip)
    {
        if (sfxSource != null && sfxSource.isActiveAndEnabled && clip != null)
            sfxSource.PlayOneShot(clip);
    }
}
