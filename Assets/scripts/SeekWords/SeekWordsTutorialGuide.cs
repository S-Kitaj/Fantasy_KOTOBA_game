using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WordCreation.SeekWords
{
    [Serializable]
    public sealed class SeekWordsTutorialStep
    {
        public string answer;
        [Tooltip("左上が0。行ごとに左から右へ番号を付けます。通過する暗いマスは含め、空き位置 . は含めません。")]
        public int[] cellPath = new int[0];
        [TextArea(2, 4)] public string tutorialText;
    }

    [Serializable]
    public sealed class SeekWordsAdditionalTutorial
    {
        [Tooltip("この案内を適用するシークワーズData。Stage SequenceのPuzzlesに登録したものと同じものを指定します。")]
        public SeekWordsData puzzle;
        public SeekWordsTutorialStep[] steps = new SeekWordsTutorialStep[0];
        [Tooltip("この盤面でもヒントを1回使ってから進む場合だけ有効にします。")]
        public bool requireHintBeforeFinish;
        [TextArea(2, 4)] public string hintInstructionText;
        [TextArea(2, 4)] public string completionText;
    }

    [DisallowMultipleComponent]
    public sealed class SeekWordsTutorialGuide : MonoBehaviour
    {
        public SeekWordsManager manager;
        [Tooltip("未指定ならManagerと同じオブジェクトから自動取得します。別のオブジェクトにある場合は指定してください。")]
        public SeekWordsStageSequence stageSequence;
        [Tooltip("従来の1問目の設定。既存のStepsなどをそのまま使用できます。")]
        public SeekWordsData tutorialPuzzle;
        public SeekWordsTutorialStep[] steps = new SeekWordsTutorialStep[0];
        [Tooltip("2問目以降のチュートリアル。各Dataに専用のStepsと終了時の文章を設定します。")]
        public SeekWordsAdditionalTutorial[] additionalTutorials = new SeekWordsAdditionalTutorial[0];

        [Header("Tutorial Text")]
        [Tooltip("チュートリアル中の文章を表示する専用のTextMeshPro UI。フォントはこのText自身で設定します。")]
        public TMP_Text instructionText;
        [Tooltip("文字の背景Imageを持つオブジェクトを指定します。文章が空のときは子のTextごと非表示にします。")]
        public GameObject instructionPanel;
        [TextArea(2, 4)] public string hintInstructionText;
        [TextArea(2, 4)] public string completionText;

        [Header("Arrow Appearance")]
        public Color arrowColor = new Color(0.95f, 0.85f, 0.50f, 1);
        [Min(0.1f)] public float lineWidth = 2;
        [Min(0.1f)] public float headLength = 7;
        [Min(0.1f)] public float headWidth = 6;
        public Vector2 cellOffset = new Vector2(0, 8);
        [Tooltip("操作していないときの不透明度。0で透明、1で完全に不透明。")]
        [Range(0, 1)] public float idleOpacity = 0.6f;
        [Range(0, 1)] public float draggingOpacity = 0.2f;

        [Header("Animation")]
        [Min(0.05f)] public float growDuration = 1.5f;
        [Min(0)] public float holdDuration = 0.6f;
        [Min(0)] public float pauseDuration = 0.3f;

        [Header("Completion")]
        [Min(0)] public float nextPuzzleDelay = 0.8f;
        [Tooltip("全単語発見後、ヒントボタンを示します。ヒントを1回表示してから本番へ進みます。")]
        public bool requireHintBeforeFinish;
        public Vector2 hintArrowOffset = new Vector2(0, 32);

        SeekWordsTutorialArrow arrow;
        int currentStep = -1;
        float clock;
        bool active;
        bool hintSeen;
        bool waitingForHint;
        Coroutine advanceRoutine;
        SeekWordsData activePuzzle;
        SeekWordsTutorialStep[] activeSteps;
        bool activeRequireHint;
        string activeHintInstructionText;
        string activeCompletionText;

        public bool HasTutorialFor(SeekWordsData puzzle)
        {
            if (puzzle == null) return false;
            if (puzzle == tutorialPuzzle) return true;
            if (additionalTutorials == null) return false;
            foreach (SeekWordsAdditionalTutorial tutorial in additionalTutorials)
                if (tutorial != null && tutorial.puzzle == puzzle) return true;
            return false;
        }

        void Awake()
        {
            ShowInstruction(null);
            if (manager == null) manager = GetComponent<SeekWordsManager>();
            if (manager == null) return;
            if (stageSequence == null) stageSequence = manager.GetComponent<SeekWordsStageSequence>();
            var go = new GameObject("TutorialArrow", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(LayoutElement), typeof(SeekWordsTutorialArrow));
            var rect = (RectTransform)go.transform;
            rect.SetParent(manager.transform, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            arrow = go.GetComponent<SeekWordsTutorialArrow>();
            arrow.raycastTarget = false;
            go.SetActive(false);
        }

        void OnEnable()
        {
            if (manager == null) return;
            manager.PuzzleLoaded += OnPuzzleLoaded;
            manager.HintRevealed += OnHintRevealed;
            manager.onWordFound.AddListener(OnWordFound);
            manager.onWordUndone.AddListener(OnWordUndone);
            if (manager.State != null) OnPuzzleLoaded(manager.ActivePuzzle);
        }

        void OnDisable()
        {
            if (manager != null)
            {
                manager.PuzzleLoaded -= OnPuzzleLoaded;
                manager.HintRevealed -= OnHintRevealed;
                manager.onWordFound.RemoveListener(OnWordFound);
                manager.onWordUndone.RemoveListener(OnWordUndone);
                manager.ClearTutorialGuidance();
                if (advanceRoutine != null) manager.SetInputEnabled(true);
            }
            if (advanceRoutine != null) StopCoroutine(advanceRoutine);
            advanceRoutine = null; active = false;
            if (arrow != null) arrow.gameObject.SetActive(false);
            ShowInstruction(null);
        }

        void OnDestroy() { if (arrow != null) Destroy(arrow.gameObject); }

        void OnPuzzleLoaded(SeekWordsData puzzle)
        {
            if (advanceRoutine != null) StopCoroutine(advanceRoutine);
            advanceRoutine = null;
            manager.ClearTutorialGuidance();
            activePuzzle = null;
            activeSteps = null;
            if (puzzle != null && puzzle == tutorialPuzzle)
            {
                activePuzzle = puzzle;
                activeSteps = steps;
                activeRequireHint = requireHintBeforeFinish;
                activeHintInstructionText = hintInstructionText;
                activeCompletionText = completionText;
            }
            else if (puzzle != null && additionalTutorials != null)
            {
                foreach (SeekWordsAdditionalTutorial tutorial in additionalTutorials)
                {
                    if (tutorial == null || tutorial.puzzle != puzzle) continue;
                    activePuzzle = puzzle;
                    activeSteps = tutorial.steps;
                    activeRequireHint = tutorial.requireHintBeforeFinish;
                    activeHintInstructionText = tutorial.hintInstructionText;
                    activeCompletionText = tutorial.completionText;
                    break;
                }
            }
            active = activePuzzle != null;
            hintSeen = false; waitingForHint = false; currentStep = -1; clock = 0;
            ShowInstruction(null);
            if (!active) { arrow.gameObject.SetActive(false); return; }
            arrow.gameObject.SetActive(true);
            arrow.transform.SetAsLastSibling();
            RefreshStep();
        }

        int AnswerIndex(string answer)
        {
            for (int i = 0; i < activePuzzle.words.Length; i++)
                if (SeekWordsState.Normalize(activePuzzle.words[i].answer) == SeekWordsState.Normalize(answer)) return i;
            return -1;
        }

        void OnWordFound(string answer) { if (active) RefreshStep(); }
        void OnWordUndone(string answer) { if (active) RefreshStep(); }

        void OnHintRevealed()
        {
            if (!active) return;
            hintSeen = true;
            if (waitingForHint) RefreshStep();
        }

        void RefreshStep()
        {
            if (!active || manager.State == null || advanceRoutine != null) return;
            for (int i = 0; activeSteps != null && i < activeSteps.Length; i++)
            {
                SeekWordsTutorialStep step = activeSteps[i];
                if (step == null) { Fail("Stepsに空の要素があります。"); return; }
                int index = AnswerIndex(step.answer);
                if (index < 0) { Fail("StepsのAnswerは問題DataのWordsと同じにしてください。"); return; }
                if (manager.State.IsFound(index)) continue;
                if (step.cellPath == null || step.cellPath.Length < 2)
                { Fail("Cell Pathに始点から終点までのセル番号を登録してください。"); return; }
                var targets = new RectTransform[step.cellPath.Length];
                for (int j = 0; j < targets.Length; j++)
                {
                    targets[j] = manager.CellRect(step.cellPath[j]);
                    if (targets[j] == null || (j > 0 && !manager.State.AreAdjacent(step.cellPath[j - 1], step.cellPath[j])))
                    { Fail("Cell Pathは上下左右の経路にしてください。空き位置 . は飛び越せます。"); return; }
                }
                currentStep = i; waitingForHint = false; clock = 0;
                arrow.gameObject.SetActive(true);
                arrow.ShowRoute(targets, cellOffset);
                manager.SetTutorialGuidance(step.cellPath, step.answer);
                ShowInstruction(step.tutorialText);
                return;
            }

            if (!manager.State.IsComplete)
            {
                // 案内した単語を終えたら、残りはプレイヤーが自由に探せるようにする。
                currentStep = -1; waitingForHint = false;
                arrow.gameObject.SetActive(false);
                manager.ClearTutorialGuidance();
                ShowInstruction(null);
                return;
            }
            currentStep = -1;
            manager.SetTutorialGuidance(null, null);
            if (activeRequireHint && !hintSeen)
            {
                if (manager.hintButton == null || manager.hintView == null || !manager.hintView.HasNextHint)
                { Fail("ヒント練習にはHint Button・Hint View・問題DataのHint Illustrationsが必要です。"); return; }
                waitingForHint = true; clock = 0;
                arrow.PointAt((RectTransform)manager.hintButton.transform, hintArrowOffset);
                ShowInstruction(activeHintInstructionText);
                return;
            }
            waitingForHint = false;
            arrow.gameObject.SetActive(false);
            ShowInstruction(activeCompletionText);
            advanceRoutine = StartCoroutine(AdvanceAfterDelay());
        }

        IEnumerator AdvanceAfterDelay()
        {
            manager.SetInputEnabled(false);
            yield return new WaitForSecondsRealtime(Mathf.Max(0, nextPuzzleDelay));
            advanceRoutine = null;
            if (!active || manager.ActivePuzzle != activePuzzle || !manager.State.IsComplete) yield break;
            manager.ClearTutorialGuidance();
            manager.SetInputEnabled(true);
            if (stageSequence != null && stageSequence.ShouldWaitForButton(activePuzzle))
                stageSequence.ShowAdvanceButtonForCurrentPuzzle(activePuzzle);
            else
                manager.ConfirmBoard();
        }

        void Update()
        {
            if (!active || arrow == null || !arrow.gameObject.activeSelf) return;
            clock += Time.unscaledDeltaTime;
            float grow = Mathf.Max(0.05f, growDuration);
            float hold = Mathf.Max(0, holdDuration);
            float cycle = grow + hold + Mathf.Max(0, pauseDuration);
            float phase = clock % cycle;
            float opacity = phase > grow + hold ? 0 : manager.IsDragging ? draggingOpacity : idleOpacity;
            float pulse = 0.75f + 0.25f * Mathf.Sin(clock * 6);
            arrow.Animate(Mathf.Clamp01(phase / grow), arrowColor, lineWidth, headLength, headWidth, opacity, pulse);
        }

        void Fail(string message)
        {
            Debug.LogWarning("SeekWords Tutorial: " + message, this);
            arrow.gameObject.SetActive(false);
            manager.SetTutorialGuidance(null, null);
            ShowInstruction(null);
        }

        void ShowInstruction(string message)
        {
            bool visible = instructionText != null && !string.IsNullOrWhiteSpace(message);
            if (instructionText != null)
            {
                instructionText.text = message ?? "";
                instructionText.enabled = visible;
            }
            if (instructionPanel != null) instructionPanel.SetActive(visible);
        }
    }
}
