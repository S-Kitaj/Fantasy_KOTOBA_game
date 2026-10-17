using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace WordCreation.SeekWords
{
    public enum SeekWordsAdvanceMode { Button, Automatic }

    // 盤面ごとに、ボタンで進むか自動で進むかを選べる。
    public sealed class SeekWordsStageSequence : MonoBehaviour
    {
        public SeekWordsManager manager;
        public SeekWordsData[] puzzles;
        [Tooltip("各盤面を解いた後の進み方。Puzzlesと同じ順番・要素数で設定します。空の場合は途中がButton、最後がAutomaticです。")]
        public SeekWordsAdvanceMode[] advanceModes = new SeekWordsAdvanceMode[0];
        [Tooltip("チュートリアルが別のオブジェクトにある場合だけ指定します。未指定ならManagerと同じオブジェクトから探します。")]
        public SeekWordsTutorialGuide tutorialGuide;
        [Tooltip("Automaticの盤面を解いてから次に進むまでの秒数です。")]
        [Min(0)] public float nextPuzzleDelay = 0.8f;
        [Tooltip("各盤面から次に進む瞬間の演出。Puzzlesと同じ順番・要素数で設定します。画像の切り替えなどに使います。")]
        public UnityEvent[] onPuzzleAdvanced = new UnityEvent[0];
        [Tooltip("Puzzles の最後の盤面を解いた後に呼ばれます。クリア画面を接続してください。")]
        public UnityEvent onStageCompleted = new UnityEvent();
        int currentIndex;
        bool running;
        Coroutine advanceRoutine;

        void Awake()
        {
            if (manager == null) manager = GetComponent<SeekWordsManager>();
            if (manager != null)
            {
                if (tutorialGuide == null) tutorialGuide = manager.GetComponent<SeekWordsTutorialGuide>();
                manager.onBoardConfirmed.AddListener(Advance);
                manager.onBoardSolved.AddListener(OnBoardSolved);
                manager.onBoardUnsolved.AddListener(CancelAdvance);
            }
        }

        void Start() => BeginStage();

        public void BeginStage()
        {
            CancelAdvance();
            running = false;
            if (manager == null || puzzles == null || puzzles.Length == 0)
            { Debug.LogWarning("Stage SequenceにManagerとPuzzlesを設定してください。", this); return; }
            if (advanceModes != null && advanceModes.Length > 0 && advanceModes.Length != puzzles.Length)
            { Debug.LogWarning("Advance Modesの要素数をPuzzlesと同じにしてください。", this); return; }
            if (onPuzzleAdvanced != null && onPuzzleAdvanced.Length > 0 && onPuzzleAdvanced.Length != puzzles.Length)
            { Debug.LogWarning("On Puzzle Advancedの要素数をPuzzlesと同じにしてください。", this); return; }
            // 途中で空の盤面に進まないよう、開始前に全データを確認する。
            foreach (SeekWordsData puzzle in puzzles)
            {
                if (puzzle == null) { Debug.LogWarning("Puzzlesに空欄があります。", this); return; }
                try { puzzle.CreateState(); }
                catch (System.ArgumentException error) { Debug.LogWarning(error.Message, this); return; }
            }
            currentIndex = 0; running = true;
            manager.LoadPuzzle(puzzles[currentIndex]);
        }

        void Advance()
        {
            if (!running) return;
            if (onPuzzleAdvanced != null && onPuzzleAdvanced.Length == puzzles.Length)
                onPuzzleAdvanced[currentIndex]?.Invoke();
            currentIndex++;
            if (currentIndex < puzzles.Length) manager.LoadPuzzle(puzzles[currentIndex]);
            else CompleteStage();
        }

        void OnBoardSolved()
        {
            if (!running || advanceRoutine != null) return;

            // チュートリアルはヒント練習などを終えてからGuide自身がConfirmBoardする。
            if (tutorialGuide != null && tutorialGuide.isActiveAndEnabled
                && manager.ActivePuzzle == tutorialGuide.tutorialPuzzle) return;
            if (ModeFor(currentIndex) == SeekWordsAdvanceMode.Button) return;

            manager.SetInputEnabled(false);
            if (manager.continueButton != null) manager.continueButton.gameObject.SetActive(false);
            advanceRoutine = StartCoroutine(AdvanceAfterDelay(currentIndex, manager.ActivePuzzle));
        }

        SeekWordsAdvanceMode ModeFor(int index)
        {
            if (advanceModes != null && advanceModes.Length == puzzles.Length)
                return advanceModes[index];
            return index == puzzles.Length - 1
                ? SeekWordsAdvanceMode.Automatic : SeekWordsAdvanceMode.Button;
        }

        public bool ShouldWaitForButton(SeekWordsData board)
        {
            return running && manager != null && manager.ActivePuzzle == board
                && currentIndex >= 0 && currentIndex < puzzles.Length
                && ModeFor(currentIndex) == SeekWordsAdvanceMode.Button;
        }

        IEnumerator AdvanceAfterDelay(int boardIndex, SeekWordsData board)
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(0, nextPuzzleDelay));
            advanceRoutine = null;
            if (!running || currentIndex != boardIndex || manager.ActivePuzzle != board
                || manager.State == null || !manager.State.IsComplete) yield break;

            manager.SetInputEnabled(true);
            manager.ConfirmBoard();
        }

        void CancelAdvance()
        {
            if (advanceRoutine == null) return;
            StopCoroutine(advanceRoutine);
            advanceRoutine = null;
            if (running && manager != null) manager.SetInputEnabled(true);
        }

        void CompleteStage()
        {
            if (!running) return;
            running = false;
            manager.SetInputEnabled(false);
            // SetInputEnabled 内の Refresh はクリア済みボタンを再表示するため、完了時に隠す。
            if (manager.continueButton != null)
                manager.continueButton.gameObject.SetActive(false);
            onStageCompleted.Invoke();
        }

        void OnDestroy()
        {
            CancelAdvance();
            if (manager == null) return;
            manager.onBoardConfirmed.RemoveListener(Advance);
            manager.onBoardSolved.RemoveListener(OnBoardSolved);
            manager.onBoardUnsolved.RemoveListener(CancelAdvance);
        }
    }
}
