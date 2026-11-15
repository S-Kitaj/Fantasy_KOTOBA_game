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
        [Tooltip("Buttonの盤面で「次へ」の矢印を表示するときに隠すパズルパネルのCanvasGroup。次の盤面を読み込むと元に戻します。完成画像と矢印はこのパネルの外に置いてください。")]
        public CanvasGroup puzzlePanel;
        [Header("Stage Start Tutorial")]
        [Tooltip("ステージ開始直後に表示するCell Highlighterを登録します。最初の盤面生成後に、枠・説明文・背景をまとめて起動します。使わないステージでは空のままで構いません。")]
        public SeekWordsCellHighlighter[] stageStartHighlights = new SeekWordsCellHighlighter[0];
        [Header("Stage Completion")]
        [Tooltip("Puzzles の最後の盤面を解いた後に呼ばれます。クリア画面を接続してください。")]
        public UnityEvent onStageCompleted = new UnityEvent();

        [Header("Advance Sounds")]
        [Tooltip("切り替え音の再生先。空なら Manager の Audio Source を使います。")]
        public AudioSource advanceAudioSource;
        [Tooltip("Automatic の盤面から次に進む瞬間の音。空なら鳴りません。")]
        public AudioClip automaticAdvanceSound;
        [Tooltip("Button の盤面で「次へ」を押して進む瞬間の音。空なら鳴りません。")]
        public AudioClip buttonAdvanceSound;

        int currentIndex;
        bool running;
        Coroutine advanceRoutine;
        CanvasGroup hiddenPuzzlePanel;
        float savedPanelAlpha;
        bool savedPanelInteractable;
        bool savedPanelBlocksRaycasts;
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
                manager.onBoardUnsolved.AddListener(OnBoardUnsolved);
                manager.PuzzleLoaded += OnPuzzleLoaded;
            }
        }

        void Start() => BeginStage();

        public void BeginStage()
        {
            HideStageStartHighlights();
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
            SeekWordsState previousState = manager.State;
            manager.LoadPuzzle(puzzles[currentIndex]);
            // 読み込みに失敗した場合、前回の盤面にチュートリアルを表示しない。
            if (manager.State == null || manager.State == previousState
                || manager.ActivePuzzle != puzzles[currentIndex])
            { running = false; return; }
            // 全マス生成・レイアウト確定・既存Guideの開始処理が終わった直後に起動する。
            if (stageStartHighlights != null)
                foreach (SeekWordsCellHighlighter highlight in stageStartHighlights)
                    if (highlight != null) highlight.ShowForStage(manager);
        }

        void HideStageStartHighlights()
        {
            if (stageStartHighlights == null) return;
            foreach (SeekWordsCellHighlighter highlight in stageStartHighlights)
                if (highlight != null) highlight.ForceHideHighlight();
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

        void Advance()
        {
            if (!running) return;
            AudioClip sound = ModeFor(currentIndex) == SeekWordsAdvanceMode.Automatic
                ? automaticAdvanceSound : buttonAdvanceSound;
            AudioSource source = advanceAudioSource != null ? advanceAudioSource : manager.audioSource;
            if (sound != null && source != null)
                source.PlayOneShot(sound);

            HideStageStartHighlights();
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

            // チュートリアルでは案内が終わった時点でGuideが矢印を出すか、自動で進める。
            if (tutorialGuide != null && tutorialGuide.isActiveAndEnabled
                && tutorialGuide.HasTutorialFor(manager.ActivePuzzle)) return;
            if (ModeFor(currentIndex) == SeekWordsAdvanceMode.Button)
            {
                ShowAdvanceButtonForCurrentPuzzle(manager.ActivePuzzle);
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

        // 通常の盤面もチュートリアルも、矢印の表示とパネルの非表示を同時に行う。
        public void ShowAdvanceButtonForCurrentPuzzle(SeekWordsData board)
        {
            if (!ShouldWaitForButton(board) || manager.State == null || !manager.State.IsComplete) return;
            Button arrow = HasCustomButtons ? advanceButtons[currentIndex] : manager.continueButton;
            if (arrow == null) return;
            if (HasCustomButtons)
            {
                HideAdvanceButtons();
                arrow.interactable = true;
            }
            arrow.gameObject.SetActive(true);
            if (arrow.gameObject.activeInHierarchy) HidePuzzlePanelForPreview(arrow);
        }

        void HidePuzzlePanelForPreview(Button arrow)
        {
            if (puzzlePanel == null || hiddenPuzzlePanel != null) return;
            if (arrow.transform.IsChildOf(puzzlePanel.transform))
            {
                Debug.LogWarning("次へボタンを Puzzle Panel の外に移動してください。ボタンを押せるように、今回はパネルを表示したままにします。", this);
                return;
            }
            hiddenPuzzlePanel = puzzlePanel;
            savedPanelAlpha = puzzlePanel.alpha;
            savedPanelInteractable = puzzlePanel.interactable;
            savedPanelBlocksRaycasts = puzzlePanel.blocksRaycasts;
            puzzlePanel.alpha = 0f;
            puzzlePanel.interactable = false;
            puzzlePanel.blocksRaycasts = false;
        }

        void RestorePuzzlePanel()
        {
            if (hiddenPuzzlePanel == null) return;
            hiddenPuzzlePanel.alpha = savedPanelAlpha;
            hiddenPuzzlePanel.interactable = savedPanelInteractable;
            hiddenPuzzlePanel.blocksRaycasts = savedPanelBlocksRaycasts;
            hiddenPuzzlePanel = null;
        }

        void OnPuzzleLoaded(SeekWordsData board) => RestorePuzzlePanel();

        void OnBoardUnsolved()
        {
            CancelAdvance();
            RestorePuzzlePanel();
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
            HideStageStartHighlights();
            HideAdvanceButtons();
            manager.SetInputEnabled(false);
            // SetInputEnabled 内の Refresh はクリア済みボタンを再表示するため、完了時に隠す。
            if (manager.continueButton != null)
                manager.continueButton.gameObject.SetActive(false);
            onStageCompleted.Invoke();
        }

        void OnDestroy()
        {
            HideStageStartHighlights();
            CancelAdvance();
            RestorePuzzlePanel();
            if (manager == null) return;
            foreach (Button button in boundButtons)
                if (button != null) button.onClick.RemoveListener(manager.ConfirmBoard);
            manager.onBoardConfirmed.RemoveListener(Advance);
            manager.onBoardSolved.RemoveListener(OnBoardSolved);
            manager.onBoardUnsolved.RemoveListener(OnBoardUnsolved);
            manager.PuzzleLoaded -= OnPuzzleLoaded;
        }
    }
}
