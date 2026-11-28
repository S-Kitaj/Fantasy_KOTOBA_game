using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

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
        [Tooltip("盤面ごとの『次へ』ボタン。Puzzlesと同じ要素数にし、Element 0は1問目を解いた後のボタンです。Automaticの盤面はNoneで構いません。空の場合はManagerのContinue Buttonを使います。")]
        public Button[] advanceButtons = new Button[0];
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
        readonly List<Button> boundButtons = new List<Button>();

        bool HasCustomButtons => advanceButtons != null && advanceButtons.Length > 0;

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

        void Start()
        {
            nextPuzzleDelay = 2.5f;
            BeginStage();
        }

        public void BeginStage()
        {
            CancelAdvance();
            running = false;
            if (manager == null || puzzles == null || puzzles.Length == 0)
            { Debug.LogWarning("Stage SequenceにManagerとPuzzlesを設定してください。", this); return; }
            if (advanceModes != null && advanceModes.Length > 0 && advanceModes.Length != puzzles.Length)
            { Debug.LogWarning("Advance Modesの要素数をPuzzlesと同じにしてください。", this); return; }
            if (HasCustomButtons && advanceButtons.Length != puzzles.Length)
            { Debug.LogWarning("Advance Buttonsの要素数をPuzzlesと同じにしてください。", this); return; }
            if (onPuzzleAdvanced != null && onPuzzleAdvanced.Length > 0 && onPuzzleAdvanced.Length != puzzles.Length)
            { Debug.LogWarning("On Puzzle Advancedの要素数をPuzzlesと同じにしてください。", this); return; }
            if (HasCustomButtons)
            {
                var assigned = new HashSet<Button>();
                for (int i = 0; i < puzzles.Length; i++)
                {
                    if (ModeFor(i) == SeekWordsAdvanceMode.Button && advanceButtons[i] == null)
                    { Debug.LogWarning("Buttonの盤面にはAdvance ButtonsのElement " + i + "を設定してください。", this); return; }
                    if (advanceButtons[i] != null && !assigned.Add(advanceButtons[i]))
                    { Debug.LogWarning("Advance Buttonsには盤面ごとに異なるボタンを設定してください。", this); return; }
                }
            }
            // 途中で空の盤面に進まないよう、開始前に全データを確認する。
            foreach (SeekWordsData puzzle in puzzles)
            {
                if (puzzle == null) { Debug.LogWarning("Puzzlesに空欄があります。", this); return; }
                try { puzzle.CreateState(); }
                catch (System.ArgumentException error) { Debug.LogWarning(error.Message, this); return; }
            }
            BindAdvanceButtons();
            HideAdvanceButtons();
            currentIndex = 0; running = true;
            manager.LoadPuzzle(puzzles[currentIndex]);
        }

        void BindAdvanceButtons()
        {
            foreach (Button button in boundButtons)
                if (button != null) button.onClick.RemoveListener(manager.ConfirmBoard);
            boundButtons.Clear();
            if (!HasCustomButtons) return;

            // Managerの共通ボタンが設定されたままでも二重表示しない。
            if (manager.continueButton != null)
            {
                Button oldButton = manager.continueButton;
                oldButton.onClick.RemoveListener(manager.ConfirmBoard);
                oldButton.gameObject.SetActive(false);
                manager.continueButton = null;
            }
            foreach (Button button in advanceButtons)
            {
                if (button == null) continue;
                button.onClick.AddListener(manager.ConfirmBoard);
                boundButtons.Add(button);
            }
        }

        void HideAdvanceButtons()
        {
            if (!HasCustomButtons) return;
            foreach (Button button in advanceButtons)
            {
                if (button == null) continue;
                button.interactable = false;
                button.gameObject.SetActive(false);
            }
        }

        void ShowCurrentAdvanceButton()
        {
            if (!HasCustomButtons || currentIndex < 0 || currentIndex >= advanceButtons.Length) return;
            HideAdvanceButtons();
            Button button = advanceButtons[currentIndex];
            if (button == null) return;
            button.gameObject.SetActive(true);
            button.interactable = true;
        }

        void Advance()
        {
            if (!running) return;
            HideAdvanceButtons();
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
                && tutorialGuide.HasTutorialFor(manager.ActivePuzzle)) return;
            if (ModeFor(currentIndex) == SeekWordsAdvanceMode.Button)
            {
                ShowCurrentAdvanceButton();
                return;
            }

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

        // Tutorial Guideの指示が終わったときに呼ぶ。
        public void ShowAdvanceButtonForCurrentPuzzle(SeekWordsData board)
        {
            if (!ShouldWaitForButton(board) || manager.State == null || !manager.State.IsComplete) return;
            if (HasCustomButtons) ShowCurrentAdvanceButton();
            else if (manager.continueButton != null)
                manager.continueButton.gameObject.SetActive(true);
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
            HideAdvanceButtons();
            if (advanceRoutine == null) return;
            StopCoroutine(advanceRoutine);
            advanceRoutine = null;
            if (running && manager != null) manager.SetInputEnabled(true);
        }

        void CompleteStage()
        {
            if (!running) return;
            running = false;
            HideAdvanceButtons();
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
            foreach (Button button in boundButtons)
                if (button != null) button.onClick.RemoveListener(manager.ConfirmBoard);
            manager.onBoardConfirmed.RemoveListener(Advance);
            manager.onBoardSolved.RemoveListener(OnBoardSolved);
            manager.onBoardUnsolved.RemoveListener(CancelAdvance);
        }
    }
}
