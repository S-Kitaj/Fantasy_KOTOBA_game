using UnityEngine;
using UnityEngine.Events;

namespace WordCreation.SeekWords
{
    // 1枚以上の盤面を管理し、最後の盤面を解いた時にステージクリアを通知する。
    public sealed class SeekWordsStageSequence : MonoBehaviour
    {
        public SeekWordsManager manager;
        public SeekWordsData[] puzzles;
        [Tooltip("Puzzles の最後の盤面を解いた時に呼ばれます。クリア画面を接続してください。")]
        public UnityEvent onStageCompleted = new UnityEvent();
        int currentIndex;
        bool running;

        void Awake()
        {
            if (manager == null) manager = GetComponent<SeekWordsManager>();
            if (manager != null)
            {
                manager.onBoardConfirmed.AddListener(Advance);
                manager.onBoardSolved.AddListener(OnBoardSolved);
            }
        }

        void Start() => BeginStage();

        public void BeginStage()
        {
            running = false;
            if (manager == null || puzzles == null || puzzles.Length == 0)
            { Debug.LogWarning("Stage SequenceにManagerとPuzzlesを設定してください。", this); return; }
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
            currentIndex++;
            if (currentIndex < puzzles.Length) manager.LoadPuzzle(puzzles[currentIndex]);
            else CompleteStage();
        }

        void OnBoardSolved()
        {
            if (!running || currentIndex != puzzles.Length - 1) return;
            CompleteStage();
        }

        void CompleteStage()
        {
            if (!running) return;
            running = false;
            manager.SetInputEnabled(false);
            onStageCompleted.Invoke();
        }

        void OnDestroy()
        {
            if (manager == null) return;
            manager.onBoardConfirmed.RemoveListener(Advance);
            manager.onBoardSolved.RemoveListener(OnBoardSolved);
        }
    }
}
