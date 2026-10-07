using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace WordCreation.SeekWords
{
    [Serializable]
    public sealed class SeekWordsTutorialStep
    {
        public string answer;
        [Tooltip("左上が0。行ごとに左から右へ番号を付け、暗いマスも含めた経路を登録します。")]
        public int[] cellPath = new int[0];
    }

    [DisallowMultipleComponent]
    public sealed class SeekWordsTutorialGuide : MonoBehaviour
    {
        public SeekWordsManager manager;
        public SeekWordsData tutorialPuzzle;
        public SeekWordsTutorialStep[] steps = new SeekWordsTutorialStep[0];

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

        void Awake()
        {
            if (manager == null) manager = GetComponent<SeekWordsManager>();
            if (manager == null) return;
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
        }

        void OnDestroy() { if (arrow != null) Destroy(arrow.gameObject); }

        void OnPuzzleLoaded(SeekWordsData puzzle)
        {
            if (advanceRoutine != null) StopCoroutine(advanceRoutine);
            advanceRoutine = null;
            manager.ClearTutorialGuidance();
            active = tutorialPuzzle != null && puzzle == tutorialPuzzle;
            hintSeen = false; waitingForHint = false; currentStep = -1; clock = 0;
            if (!active) { arrow.gameObject.SetActive(false); return; }
            arrow.gameObject.SetActive(true);
            arrow.transform.SetAsLastSibling();
            RefreshStep();
        }

        int AnswerIndex(string answer)
        {
            for (int i = 0; i < tutorialPuzzle.words.Length; i++)
                if (SeekWordsState.Normalize(tutorialPuzzle.words[i].answer) == SeekWordsState.Normalize(answer)) return i;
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
            for (int i = 0; steps != null && i < steps.Length; i++)
            {
                SeekWordsTutorialStep step = steps[i];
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
                    { Fail("Cell Pathは盤面内の上下左右に隣接する経路にしてください。"); return; }
                }
                currentStep = i; waitingForHint = false; clock = 0;
                arrow.ShowRoute(targets, cellOffset);
                manager.SetTutorialGuidance(step.cellPath, step.answer);
                return;
            }

            if (!manager.State.IsComplete)
            { Fail("問題DataのすべてのWordsに対応するStepsを登録してください。"); return; }
            currentStep = -1;
            manager.SetTutorialGuidance(null, null);
            if (requireHintBeforeFinish && !hintSeen)
            {
                if (manager.hintButton == null || manager.hintView == null || !manager.hintView.HasNextHint)
                { Fail("ヒント練習にはHint Button・Hint View・問題DataのHint Illustrationsが必要です。"); return; }
                waitingForHint = true; clock = 0;
                arrow.PointAt((RectTransform)manager.hintButton.transform, hintArrowOffset);
                return;
            }
            waitingForHint = false;
            arrow.gameObject.SetActive(false);
            advanceRoutine = StartCoroutine(AdvanceAfterDelay());
        }

        IEnumerator AdvanceAfterDelay()
        {
            manager.SetInputEnabled(false);
            yield return new WaitForSecondsRealtime(Mathf.Max(0, nextPuzzleDelay));
            advanceRoutine = null;
            if (!active || manager.ActivePuzzle != tutorialPuzzle || !manager.State.IsComplete) yield break;
            manager.SetInputEnabled(true);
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
        }
    }
}
