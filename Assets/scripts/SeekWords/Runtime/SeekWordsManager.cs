using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WordCreation.SeekWords
{
    [Serializable]
    public sealed class SeekWordsWordEffect
    {
        public string answer;
        public UnityEvent onFound = new UnityEvent();
        public UnityEvent onUndone = new UnityEvent();
    }

    public sealed class SeekWordsManager : MonoBehaviour
    {
        [Header("Puzzle")]
        public SeekWordsData puzzle;
        public RectTransform boardRoot;
        public GridLayoutGroup grid;
        [Tooltip("SeekWordsCellと子のTMP_Textを持つ、非表示のひな形またはPrefab")]
        public SeekWordsCell cellTemplate;

        [Header("Texts and Buttons")]
        [Tooltip("文字パネル内の文字だけに適用します。ヒントや説明文のフォントは各TMP_Textで設定します。")]
        public TMP_FontAsset fontAsset;
        public TMP_Text selectedWordText;
        public TMP_Text cluesText;
        public TMP_Text feedbackText;
        public Button undoButton;
        public Button resetButton;
        public Button continueButton;

        [Header("Illustration Hints")]
        public Button hintButton;
        public SeekWordsHintView hintView;
        [Tooltip("通常は無効。以前の文字ヒント欄を表示する場合だけ有効にします。")]
        public bool showTextClues = false;

        [Header("Appearance")]
        public Color normalColor = Color.white;
        public Color selectedColor = new Color(0.55f, 0.80f, 0.90f, 1);
        public Color usedColor = new Color(0.78f, 0.85f, 0.89f, 1);
        public Color letterColor = new Color(0.08f, 0.15f, 0.22f, 1);
        [HideInInspector] public Color selectedLineColor = new Color(0.08f, 0.15f, 0.22f, 0.35f);
        [HideInInspector] public Color foundLineColor = new Color(0.08f, 0.15f, 0.22f, 0.35f);
        [Tooltip("線の太さ（Canvas上の単位）。セルの幅・高さを超える太さにはなりません。")]
        [Min(0.1f)] public float lineWidth = 1.5f;

        [Header("Double Use Cell Appearance")]
        [Tooltip("まだ使っていない2回マスの色。")]
        public Color doubleUseColor = new Color32(72, 215, 237, 255);
        [Tooltip("1回正解に使用した後の色。文字は残り、もう1回選べます。")]
        public Color doubleUseOnceColor = new Color32(237, 140, 72, 255);
        [Tooltip("1回目の選択中の色。")]
        public Color doubleUseFirstSelectedColor = new Color32(71, 213, 137, 255);
        [Tooltip("2回目の選択中の色。2回目の正解後はUsed Colorになります。")]
        public Color doubleUseSecondSelectedColor = new Color32(246, 217, 127, 255);

        [Header("Sounds (optional)")]
        public AudioSource audioSource;
        [Tooltip("クリック音・ドラッグ音用。未設定の場合はAudio Sourceを使います。")]
        public AudioSource clickAudioSource;
        public AudioClip correctSound;
        public AudioClip incorrectSound;
        public AudioClip clickSound;
        public AudioClip dragSound;
        [Tooltip("2回マスを文字として選ぶときの専用音。クリックとドラッグの両方に使用します。未設定なら通常音。使い切った灰色マスは無音です。")]
        public AudioClip doubleUseSound;
        public AudioClip hintSound;

        [Header("World Effects (optional)")]
        public SeekWordsWordEffect[] wordEffects = new SeekWordsWordEffect[0];
        public UnityEvent<string> onWordFound = new UnityEvent<string>();
        public UnityEvent<string> onWordUndone = new UnityEvent<string>();
        [Tooltip("全単語発見時の演出用。次シーンへの移動はOn Board Confirmedに登録します。")]
        public UnityEvent onBoardSolved = new UnityEvent();
        public UnityEvent onBoardUnsolved = new UnityEvent();
        [Tooltip("全単語発見後に『次へ』を押した時のイベント。次の盤面やステージ終了へ接続します。")]
        public UnityEvent onBoardConfirmed = new UnityEvent();

        readonly List<SeekWordsCell> cells = new List<SeekWordsCell>();
        readonly List<GameObject> generatedSlots = new List<GameObject>();
        SeekWordsState state;
        SeekWordsPathGraphic pathGraphic;
        bool dragging;
        bool confirmed;
        bool inputEnabled = true;
        int pointerId;
        SeekWordsData activePuzzle;
        bool tutorialActive;
        int[] tutorialRoute;
        string tutorialAnswer;

        public SeekWordsState State => state;
        public SeekWordsData ActivePuzzle => activePuzzle;
        public bool IsDragging => dragging;
        public event Action<SeekWordsData> PuzzleLoaded;
        public event Action HintRevealed;
        public Color FoundLineColor => usedColor;
        public Color SelectedLineColor => selectedColor;
        public float LineWidth => Mathf.Max(0.1f, lineWidth);
        public RectTransform CellRect(int index) => index >= 0 && index < cells.Count && cells[index] != null
            ? (RectTransform)cells[index].transform : null;

        void Awake()
        {
            if (undoButton != null) undoButton.onClick.AddListener(UndoLastWord);
            if (resetButton != null) resetButton.onClick.AddListener(ResetBoard);
            if (continueButton != null) continueButton.onClick.AddListener(ConfirmBoard);
            if (hintButton != null) hintButton.onClick.AddListener(RevealNextHint);
        }

        void Start() { if (state == null) LoadPuzzle(puzzle); }

        void OnDestroy()
        {
            if (undoButton != null) undoButton.onClick.RemoveListener(UndoLastWord);
            if (resetButton != null) resetButton.onClick.RemoveListener(ResetBoard);
            if (continueButton != null) continueButton.onClick.RemoveListener(ConfirmBoard);
            if (hintButton != null) hintButton.onClick.RemoveListener(RevealNextHint);
        }

        void OnDisable() => CancelDrag();
        void OnApplicationFocus(bool focused) { if (!focused) CancelDrag(); }
        void OnApplicationPause(bool paused) { if (paused) CancelDrag(); }

        public void LoadPuzzle(SeekWordsData data)
        {
            CancelDrag();
            if (data == null || boardRoot == null || grid == null || cellTemplate == null)
            { ShowFeedback("Puzzle / Board Root / Grid / Cell Templateを設定してください。"); return; }
            if (grid.transform != boardRoot)
            { ShowFeedback("GridはBoard Rootと同じオブジェクトに付けてください。"); return; }

            SeekWordsState next;
            try { next = data.CreateState(); }
            catch (ArgumentException error) { ShowFeedback(error.Message); return; }

            float width = boardRoot.rect.width - grid.padding.horizontal - grid.spacing.x * (next.Columns - 1);
            float height = boardRoot.rect.height - grid.padding.vertical - grid.spacing.y * (next.Rows - 1);
            float cellSize = Mathf.Min(width / next.Columns, height / next.Rows);
            if (cellSize <= 0)
            { ShowFeedback("Board GridのWidth / Heightを大きくしてください。"); return; }

            // 前の盤面で作った世界は保持し、盤面の文字だけ入れ替える。
            state = next; activePuzzle = data; puzzle = data;
            confirmed = false; inputEnabled = true;
            if (hintView != null) hintView.LoadHints(data.hintIllustrations, hintButton);
            foreach (GameObject slot in generatedSlots)
                if (slot != null) { slot.SetActive(false); Destroy(slot); }
            generatedSlots.Clear();
            cells.Clear();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = state.Columns;
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.cellSize = new Vector2(cellSize, cellSize);

            for (int i = 0; i < state.CellCount; i++)
            {
                if (!state.IsPlayable(i))
                {
                    // GridLayoutGroupに位置だけ確保させる。描画・クリック判定は持たない。
                    var gap = new GameObject("Gap_" + i, typeof(RectTransform));
                    gap.transform.SetParent(boardRoot, false);
                    generatedSlots.Add(gap);
                    cells.Add(null);
                    continue;
                }
                SeekWordsCell cell = Instantiate(cellTemplate, boardRoot);
                cell.name = "Cell_" + i;
                cell.gameObject.SetActive(true);
                cell.Setup(this, i, state.LetterAt(i));
                if (fontAsset != null)
                {
                    TMP_Text letterText = cell.GetComponentInChildren<TMP_Text>(true);
                    if (letterText != null) letterText.font = fontAsset;
                }
                cells.Add(cell);
                generatedSlots.Add(cell.gameObject);
            }
            if (pathGraphic == null)
            {
                var lineObject = new GameObject("PathLines", typeof(RectTransform), typeof(CanvasRenderer),
                    typeof(LayoutElement), typeof(SeekWordsPathGraphic));
                var rect = (RectTransform)lineObject.transform;
                rect.SetParent(boardRoot, false);
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
                lineObject.GetComponent<LayoutElement>().ignoreLayout = true;
                pathGraphic = lineObject.GetComponent<SeekWordsPathGraphic>();
                pathGraphic.Configure(this);
            }
            pathGraphic.transform.SetAsFirstSibling();
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(boardRoot);
            ShowFeedback("言葉を探そう");
            Refresh();
            PuzzleLoaded?.Invoke(data);
        }

        public void SetTutorialGuidance(int[] route, string answer)
        {
            CancelDrag();
            tutorialActive = true;
            tutorialRoute = route;
            tutorialAnswer = SeekWordsState.Normalize(answer);
            ShowFeedback(""); Refresh();
        }

        public void ClearTutorialGuidance()
        { tutorialActive = false; tutorialRoute = null; tutorialAnswer = null; Refresh(); }

        bool CanFollowGuideTo(int index)
        {
            if (!tutorialActive) return true;
            if (tutorialRoute == null) return false;
            int count = state.SelectionRoute.Count;
            if (count >= 2 && index == state.SelectionRoute[count - 2]) return true;
            for (int i = count; i < tutorialRoute.Length; i++)
            {
                if (i > count && !state.IsUsed(tutorialRoute[i - 1])) return false;
                if (tutorialRoute[i] == index) return true;
            }
            return false;
        }

        bool GuideIsComplete()
        {
            if (!tutorialActive) return true;
            if (tutorialRoute == null || state.SelectionRoute.Count != tutorialRoute.Length
                || SeekWordsState.Normalize(state.SelectedWord) != tutorialAnswer) return false;
            for (int i = 0; i < tutorialRoute.Length; i++)
                if (state.SelectionRoute[i] != tutorialRoute[i]) return false;
            return true;
        }

        public void SetInputEnabled(bool enabled)
        { inputEnabled = enabled; if (!enabled) CancelDrag(); Refresh(); }

        public void BeginDrag(SeekWordsCell cell, PointerEventData eventData)
        {
            if (!inputEnabled || confirmed || dragging || state == null || !isActiveAndEnabled) return;
            if (eventData.button != PointerEventData.InputButton.Left || cell.Owner != this) return;
            if (tutorialActive && (tutorialRoute == null || tutorialRoute.Length == 0
                || cell.Index != tutorialRoute[0])) return;
            if (!state.Begin(cell.Index)) return;
            PlayCellSound(cell.Index, clickSound);
            dragging = true; pointerId = eventData.pointerId;
            ShowFeedback(""); Refresh();
        }

        public void MoveDrag(PointerEventData eventData)
        {
            if (!dragging || eventData.pointerId != pointerId || !inputEnabled || state == null) return;
            GameObject hit = eventData.pointerCurrentRaycast.gameObject;
            if (hit == null) return;
            SeekWordsCell cell = hit.GetComponentInParent<SeekWordsCell>();
            if (cell != null && cell.Owner == this && CanFollowGuideTo(cell.Index) && state.Extend(cell.Index))
            {
                PlayCellSound(cell.Index, dragSound);
                Refresh();
            }
        }

        public void RevealNextHint()
        {
            if (state == null || confirmed || !inputEnabled || hintView == null) return;
            if (!hintView.RevealNext()) return;
            Play(hintSound); Refresh();
            HintRevealed?.Invoke();
        }

        public void EndDrag(PointerEventData eventData)
        {
            if (!dragging || eventData.pointerId != pointerId || eventData.button != PointerEventData.InputButton.Left) return;
            MoveDrag(eventData);
            dragging = false;
            if (state == null || confirmed || !inputEnabled) { CancelDrag(); return; }
            if (!GuideIsComplete())
            { state.CancelSelection(); Play(incorrectSound); Refresh(); return; }
            SeekWordsState current = state;
            bool wasComplete = current.IsComplete;
            if (current.Commit(out int answerIndex))
            {
                string answer = activePuzzle.words[answerIndex].answer;
                ShowFeedback("「" + answer + "」を見つけた！");
                Play(correctSound); Refresh();
                RaiseFound(answer);
                if (state == current && !wasComplete && current.IsComplete)
                { ShowFeedback("全部の言葉を見つけた！"); onBoardSolved.Invoke(); }
            }
            else
            { ShowFeedback("ヒントに合う言葉を探そう"); Play(incorrectSound); Refresh(); }
        }

        void CancelDrag()
        {
            dragging = false;
            if (state != null) state.CancelSelection();
            Refresh();
        }

        public void UndoLastWord()
        {
            if (state == null || confirmed || !inputEnabled) return;
            CancelDrag();
            bool wasComplete = state.IsComplete;
            if (!state.UndoLast(out int answerIndex)) return;
            string answer = activePuzzle.words[answerIndex].answer;
            ShowFeedback("「" + answer + "」を取り消した"); Refresh();
            if (wasComplete) onBoardUnsolved.Invoke();
            RaiseUndone(answer);
        }

        public void ResetBoard()
        {
            if (state == null || confirmed || !inputEnabled) return;
            CancelDrag();
            var previous = new List<SeekWordsState.FoundWord>(state.FoundWords);
            bool wasComplete = state.IsComplete;
            state.Reset();
            ShowFeedback("最初から探そう"); Refresh();
            if (wasComplete) onBoardUnsolved.Invoke();
            for (int i = previous.Count - 1; i >= 0; i--)
                RaiseUndone(activePuzzle.words[previous[i].AnswerIndex].answer);
        }

        public void ConfirmBoard()
        {
            if (state == null || !state.IsComplete || confirmed || !inputEnabled) return;
            confirmed = true; dragging = false; Refresh();
            ShowFeedback("クリア！"); onBoardConfirmed.Invoke();
        }

        void RaiseFound(string answer)
        {
            if (wordEffects != null)
                foreach (SeekWordsWordEffect effect in wordEffects)
                    if (effect != null && SeekWordsState.Normalize(effect.answer) == SeekWordsState.Normalize(answer))
                        effect.onFound?.Invoke();
            onWordFound.Invoke(answer);
        }

        void RaiseUndone(string answer)
        {
            if (wordEffects != null)
                foreach (SeekWordsWordEffect effect in wordEffects)
                    if (effect != null && SeekWordsState.Normalize(effect.answer) == SeekWordsState.Normalize(answer))
                        effect.onUndone?.Invoke();
            onWordUndone.Invoke(answer);
        }

        void Refresh()
        {
            if (state == null) return;
            for (int i = 0; i < cells.Count; i++)
                if (cells[i] != null)
                    cells[i].SetAppearance(CellFillColor(i), letterColor);
            if (selectedWordText != null)
                selectedWordText.text = $"{state.FoundCount}/{state.AnswerCount}";
            if (cluesText != null && activePuzzle != null)
            {
                cluesText.gameObject.SetActive(showTextClues);
                var clues = new StringBuilder();
                for (int i = 0; i < activePuzzle.words.Length; i++)
                {
                    SeekWordsWord word = activePuzzle.words[i];
                    if (i > 0) clues.Append('\n');
                    if (state.IsFound(i)) clues.Append("済 ").Append(word.answer);
                    else clues.Append("・").Append(word.clue).Append("（").Append(SeekWordsState.Elements(word.answer).Length).Append("）");
                }
                cluesText.text = clues.ToString();
            }
            if (undoButton != null) undoButton.interactable = state.FoundCount > 0 && !confirmed && inputEnabled && !tutorialActive;
            if (resetButton != null) resetButton.interactable = !confirmed && inputEnabled && !tutorialActive;
            if (hintButton != null)
                hintButton.interactable = !confirmed && inputEnabled && hintView != null && hintView.HasNextHint;
            if (continueButton != null)
            {
                continueButton.gameObject.SetActive(state.IsComplete && !tutorialActive);
                continueButton.interactable = !confirmed && inputEnabled;
            }
            if (pathGraphic != null) pathGraphic.SetVerticesDirty();
        }

        Color CellFillColor(int index)
        {
            if (state.IsUsed(index)) return usedColor;
            if (state.IsDoubleUse(index))
            {
                bool firstUse = state.UseCountAt(index) == 0;
                if (state.IsSelected(index))
                    return firstUse ? doubleUseFirstSelectedColor : doubleUseSecondSelectedColor;
                return firstUse ? doubleUseColor : doubleUseOnceColor;
            }
            return state.IsSelected(index) ? selectedColor : normalColor;
        }

        void PlayCellSound(int index, AudioClip normalSound)
        {
            if (state.IsUsed(index)) return;
            AudioClip clip = state.IsDoubleUse(index) && doubleUseSound != null
                ? doubleUseSound : normalSound;
            Play(clip, clickAudioSource);
        }

        void ShowFeedback(string message)
        {
            if (tutorialActive) message = "";
            if (feedbackText != null) feedbackText.text = message;
            if (message.Contains("設定してください") || message.Contains("そろ") || message.Contains("同じに")
                || message.Contains("付けてください") || message.Contains("大きくしてください"))
                Debug.LogWarning(message, this);
        }

        void Play(AudioClip clip, AudioSource source = null)
        {
            if (source == null) source = audioSource;
            if (source != null && clip != null) source.PlayOneShot(clip);
        }
    }
}
