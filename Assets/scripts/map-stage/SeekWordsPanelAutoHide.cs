using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WordCreation.SeekWords;

// 盤面を全部解いたら、パズルのパネルを薄く消して、できあがった景色を見せる。
// 次の盤面へ進むとパネルはまた現れる。ステージ最後の盤面は消したままクリア画面へ進む。
// ゲーム開始時とシーンを開くたびに、SeekWordsStageSequence へ自動で付く。各シーンや Prefab に置く必要はない。
// チュートリアルの盤面（解いた後もパネルで練習がある）では消さない。
[DisallowMultipleComponent]
public class SeekWordsPanelAutoHide : MonoBehaviour
{
    [Tooltip("全部見つけてから、パネルを消し始めるまでの秒数です。最後の言葉の絵が出るのを待ちます。")]
    [SerializeField, Min(0f)] private float hideDelay = 0.6f;
    [Tooltip("パネルが消える・現れるのにかける秒数です。")]
    [SerializeField, Min(0f)] private float fadeSeconds = 0.4f;
    [Tooltip("自動で次へ進む盤面で、パネルが消えてから景色を眺められる秒数です。")]
    [SerializeField, Min(0f)] private float viewSeconds = 2.0f;

    private SeekWordsStageSequence sequence;
    private SeekWordsManager manager;
    private CanvasGroup panelGroup;
    private SeekWordsData solvedPuzzle;
    private Coroutine fade;

    // 最初のシーンと、その後に開くシーンの両方に付ける。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterAttacher()
    {
        AttachAll();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AttachAll();
    }

    private static void AttachAll()
    {
        SeekWordsStageSequence[] sequences =
            FindObjectsByType<SeekWordsStageSequence>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (SeekWordsStageSequence found in sequences)
        {
            if (found.GetComponent<SeekWordsPanelAutoHide>() == null)
                found.gameObject.AddComponent<SeekWordsPanelAutoHide>();
        }
    }

    private void Awake()
    {
        sequence = GetComponent<SeekWordsStageSequence>();
        manager = sequence != null && sequence.manager != null ? sequence.manager : GetComponent<SeekWordsManager>();

        if (manager == null)
        {
            Debug.LogError("SeekWordsPanelAutoHide: SeekWordsManager が見つかりません。", this);
            enabled = false;
            return;
        }

        panelGroup = manager.GetComponent<CanvasGroup>();
        if (panelGroup == null)
            panelGroup = manager.gameObject.AddComponent<CanvasGroup>();

        // 「次へ」のボタンや矢印は、パネルの中に置かれていても、パネルを消した後に見えて押せるようにする。
        // （stage3 の右上の矢印 allow などは SeekWordsPanel の子になっている）
        KeepVisible(manager.continueButton);
        if (sequence != null && sequence.advanceButtons != null)
        {
            foreach (Button button in sequence.advanceButtons)
                KeepVisible(button);
        }

        // 自動で次へ進む盤面でも、消えたパネルの後ろの景色を眺められるようにする。
        if (sequence != null)
            sequence.nextPuzzleDelay = Mathf.Max(sequence.nextPuzzleDelay, hideDelay + fadeSeconds + viewSeconds);

        manager.onBoardSolved.AddListener(OnBoardSolved);
        manager.onBoardUnsolved.AddListener(OnBoardUnsolved);
        manager.onBoardConfirmed.AddListener(OnBoardConfirmed);
    }

    private void OnDestroy()
    {
        if (manager == null)
            return;

        manager.onBoardSolved.RemoveListener(OnBoardSolved);
        manager.onBoardUnsolved.RemoveListener(OnBoardUnsolved);
        manager.onBoardConfirmed.RemoveListener(OnBoardConfirmed);
    }

    private void OnBoardSolved()
    {
        if (IsTutorialBoard())
            return;

        solvedPuzzle = manager.ActivePuzzle;
        StartFade(false, hideDelay);
    }

    // 「戻す」「最初から」で未完成に戻った時。
    private void OnBoardUnsolved()
    {
        StartFade(true, 0f);
    }

    // 次へ進んだ時。次の盤面に変わっていればパネルを出す。最後の盤面ならクリア画面になるので消したままにする。
    private void OnBoardConfirmed()
    {
        if (manager.ActivePuzzle != solvedPuzzle)
            StartFade(true, 0f);
    }

    // パネルの CanvasGroup の影響（透明・押せない）を受けないようにする。パネルの外にあるボタンには何もしない。
    private void KeepVisible(Button button)
    {
        if (button == null || !button.transform.IsChildOf(manager.transform))
            return;

        CanvasGroup buttonGroup = button.GetComponent<CanvasGroup>();
        if (buttonGroup == null)
            buttonGroup = button.gameObject.AddComponent<CanvasGroup>();
        buttonGroup.ignoreParentGroups = true;
    }

    private bool IsTutorialBoard()
    {
        SeekWordsTutorialGuide guide = sequence != null && sequence.tutorialGuide != null
            ? sequence.tutorialGuide
            : manager.GetComponent<SeekWordsTutorialGuide>();

        return guide != null && guide.isActiveAndEnabled && guide.HasTutorialFor(manager.ActivePuzzle);
    }

    private void StartFade(bool show, float delay)
    {
        if (!isActiveAndEnabled || panelGroup == null)
            return;

        if (fade != null)
            StopCoroutine(fade);

        fade = StartCoroutine(Fade(show, delay));
    }

    private IEnumerator Fade(bool show, float delay)
    {
        if (delay > 0f)
            yield return new WaitForSecondsRealtime(delay);

        // 消えている間は、後ろの矢印などを押せるようにする。
        panelGroup.blocksRaycasts = show;
        panelGroup.interactable = show;

        float from = panelGroup.alpha;
        float to = show ? 1f : 0f;
        float elapsed = 0f;

        while (elapsed < fadeSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            panelGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / fadeSeconds));
            yield return null;
        }

        panelGroup.alpha = to;
        fade = null;
    }
}
