using System.Collections;
using UnityEngine;
using WordCreation.SeekWords;

// 最後のシークワーズを解いたら、原っぱの拡大を再生してからクリア画面を出す。
// このコンポーネントは常に有効なオブジェクトに付ける。
public sealed class SeekWordsMeadowFinaleBridge : MonoBehaviour
{
    [SerializeField] private SeekWordsManager manager;
    [SerializeField] private SeekWordsStageSequence stageSequence;
    [SerializeField] private MeadowFinaleEffect meadowFinale;
    [SerializeField] private TutorialCompleteUI completeUI;
    [Tooltip("任意。パズルの文字盤・ヒントだけをまとめた親のCanvasGroup。演出開始時に隠します。")]
    [SerializeField] private CanvasGroup puzzleUI;

    private Coroutine finaleRoutine;
    private bool stageCompleted;
    private bool finaleFinished;
    private bool clearShown;
    private float puzzleAlpha;
    private bool puzzleInteractable;
    private bool puzzleBlocksRaycasts;

    private void Awake()
    {
        if (manager == null) manager = GetComponent<SeekWordsManager>();
        if (stageSequence == null) stageSequence = GetComponent<SeekWordsStageSequence>();
    }

    private void OnEnable()
    {
        if (manager != null)
        {
            manager.onBoardSolved.AddListener(OnBoardSolved);
            manager.onBoardUnsolved.AddListener(OnBoardUnsolved);
            manager.PuzzleLoaded += OnPuzzleLoaded;
        }
        if (stageSequence != null)
            stageSequence.onStageCompleted.AddListener(OnStageCompleted);
    }

    private void OnDisable()
    {
        if (manager != null)
        {
            manager.onBoardSolved.RemoveListener(OnBoardSolved);
            manager.onBoardUnsolved.RemoveListener(OnBoardUnsolved);
            manager.PuzzleLoaded -= OnPuzzleLoaded;
        }
        if (stageSequence != null)
            stageSequence.onStageCompleted.RemoveListener(OnStageCompleted);
        CancelFinale();
    }

    private bool IsLastPuzzle()
    {
        return manager != null && stageSequence != null &&
            stageSequence.puzzles != null && stageSequence.puzzles.Length > 0 &&
            manager.ActivePuzzle == stageSequence.puzzles[stageSequence.puzzles.Length - 1];
    }

    private void OnBoardSolved()
    {
        if (!IsLastPuzzle() || finaleRoutine != null || clearShown) return;
        if (meadowFinale == null || completeUI == null)
        {
            Debug.LogError("SeekWordsMeadowFinaleBridge: Meadow Finale と Complete UI を設定してください。", this);
            return;
        }

        stageCompleted = false;
        finaleFinished = false;
        if (puzzleUI != null)
        {
            puzzleAlpha = puzzleUI.alpha;
            puzzleInteractable = puzzleUI.interactable;
            puzzleBlocksRaycasts = puzzleUI.blocksRaycasts;
            puzzleUI.alpha = 0f;
            puzzleUI.interactable = false;
            puzzleUI.blocksRaycasts = false;
        }
        finaleRoutine = StartCoroutine(PlayFinale());
    }

    private IEnumerator PlayFinale()
    {
        // Play は窓内の原っぱを見せ、一定時間後に画面全体へ広げる。
        yield return meadowFinale.Play();
        finaleRoutine = null;
        finaleFinished = true;
        TryShowClear();
    }

    private void OnStageCompleted()
    {
        if (!IsLastPuzzle()) return;
        stageCompleted = true;
        TryShowClear();
    }

    private void TryShowClear()
    {
        if (!stageCompleted || !finaleFinished || clearShown || completeUI == null) return;
        clearShown = true;
        completeUI.ShowSeekWords();
    }

    private void OnBoardUnsolved()
    {
        if (IsLastPuzzle()) CancelFinale();
    }

    private void OnPuzzleLoaded(SeekWordsData puzzle)
    {
        CancelFinale();
        stageCompleted = false;
        finaleFinished = false;
        clearShown = false;
    }

    private void CancelFinale()
    {
        if (finaleRoutine == null) return;
        StopCoroutine(finaleRoutine);
        finaleRoutine = null;
        finaleFinished = false;
        if (meadowFinale != null) meadowFinale.ResetView();
        if (puzzleUI != null)
        {
            puzzleUI.alpha = puzzleAlpha;
            puzzleUI.interactable = puzzleInteractable;
            puzzleUI.blocksRaycasts = puzzleBlocksRaycasts;
        }
    }
}
