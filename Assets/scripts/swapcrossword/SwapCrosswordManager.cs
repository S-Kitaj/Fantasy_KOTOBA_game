using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace WordCreation.SwapCrossword
{
    public sealed class SwapCrosswordManager : MonoBehaviour
    {
        [Header("Puzzles")]
        [Tooltip("この順番で盤面を表示します。最後の盤面を完成させるとOn Stage Completedを呼びます。")]
        public SwapCrosswordData[] puzzles = new SwapCrosswordData[0];
        public RectTransform boardRoot;
        [Tooltip("Board Rootと同じオブジェクトのGrid Layout Groupを指定します。")]
        public GridLayoutGroup grid;
        [Tooltip("Image・SwapCrosswordCell・子のTextMeshPro UIを持つ、非表示のひな形またはPrefabです。")]
        public SwapCrosswordCell cellTemplate;

        [Header("UI (optional)")]
        public TMP_Text cluesText;
        public TMP_Text progressText;
        public TMP_Text feedbackText;
        public Button resetButton;
        [Tooltip("直前の文字入れ替えを1回だけ戻します。")]
        public Button undoButton;
        public Button continueButton;

        [Header("Colors")]
        public Color normalColor = new Color(0.941f, 0.918f, 0.839f, 1);
        public Color fixedColor = new Color(0.173f, 0.271f, 0.396f, 1);
        public Color selectedColor = new Color(0.275f, 0.843f, 0.929f, 1);
        public Color letterColor = new Color(0.067f, 0.137f, 0.227f, 1);
        public Color fixedLetterColor = new Color(0.941f, 0.918f, 0.839f, 1);

        [Header("Events")]
        public UnityEvent onBoardSolved = new UnityEvent();
        public UnityEvent onBoardConfirmed = new UnityEvent();
        public UnityEvent onStageCompleted = new UnityEvent();

        readonly List<GameObject> generated = new List<GameObject>();
        readonly List<SwapCrosswordCell> cells = new List<SwapCrosswordCell>();
        readonly Stack<Vector2Int> moveHistory = new Stack<Vector2Int>();
        CrosswordLayout layout;
        SwapCrosswordData activePuzzle;
        string[] letters;
        string[] initialLetters;
        bool[] fixedMask;
        int currentIndex = -1;
        int selectedIndex = -1;
        bool solved;
        bool inputEnabled = true;

        public SwapCrosswordData ActivePuzzle => activePuzzle;
        public int CurrentPuzzleIndex => currentIndex;
        public bool IsSolved => solved;

        void Awake()
        {
            if (resetButton != null) resetButton.onClick.AddListener(ResetBoard);
            if (undoButton != null) undoButton.onClick.AddListener(UndoLastMove);
            if (continueButton != null) continueButton.onClick.AddListener(Continue);
            if (continueButton != null) continueButton.gameObject.SetActive(false);
        }

        void Start() => BeginStage();

        void OnDestroy()
        {
            if (resetButton != null) resetButton.onClick.RemoveListener(ResetBoard);
            if (undoButton != null) undoButton.onClick.RemoveListener(UndoLastMove);
            if (continueButton != null) continueButton.onClick.RemoveListener(Continue);
        }

        public void BeginStage()
        {
            if (puzzles == null || puzzles.Length == 0)
            { Debug.LogError("SwapCrossword: PuzzlesにDataを登録してください。", this); return; }
            foreach (SwapCrosswordData data in puzzles)
            {
                if (data == null)
                { Debug.LogError("SwapCrossword: Puzzlesに空の要素があります。", this); return; }
                try { data.CreateLayout(); }
                catch (ArgumentException error)
                { Debug.LogError("SwapCrossword: " + data.name + "：" + error.Message, data); return; }
            }
            currentIndex = 0;
            inputEnabled = true;
            LoadPuzzle(puzzles[0]);
        }

        public void LoadPuzzle(SwapCrosswordData data)
        {
            if (data == null || boardRoot == null || grid == null || cellTemplate == null)
            { Debug.LogError("SwapCrossword: Data・Board Root・Grid・Cell Templateを指定してください。", this); return; }
            if (grid.transform != boardRoot)
            { Debug.LogError("SwapCrossword: GridはBoard Rootと同じオブジェクトに付けてください。", this); return; }

            CrosswordLayout next;
            try { next = data.CreateLayout(); }
            catch (ArgumentException error)
            { Debug.LogError("SwapCrossword: " + error.Message, data); return; }

            Canvas.ForceUpdateCanvases();
            float width = boardRoot.rect.width - grid.padding.horizontal - grid.spacing.x * (next.columns - 1);
            float height = boardRoot.rect.height - grid.padding.vertical - grid.spacing.y * (next.rows - 1);
            float size = Mathf.Min(width / next.columns, height / next.rows);
            if (size <= 0)
            { Debug.LogError("SwapCrossword: Board Rootの幅・高さを広げてください。", this); return; }

            for (int i = 0; i < generated.Count; i++)
                if (generated[i] != null) { generated[i].SetActive(false); Destroy(generated[i]); }
            generated.Clear();
            cells.Clear();
            layout = next;
            activePuzzle = data;
            if (puzzles != null)
            {
                int index = Array.IndexOf(puzzles, data);
                if (index >= 0) currentIndex = index;
            }
            letters = (string[])layout.solution.Clone();
            fixedMask = (bool[])layout.fixedCells.Clone();
            if (layout.startingLetters != null)
                letters = (string[])layout.startingLetters.Clone();
            else
                ShuffleLetters();
            initialLetters = (string[])letters.Clone();
            moveHistory.Clear();
            selectedIndex = -1;
            solved = false;

            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = layout.columns;
            grid.cellSize = new Vector2(size, size);

            for (int i = 0; i < letters.Length; i++)
            {
                if (layout.solution[i] == null)
                {
                    var blank = new GameObject("Blank_" + i, typeof(RectTransform));
                    blank.transform.SetParent(boardRoot, false);
                    generated.Add(blank);
                    cells.Add(null);
                    continue;
                }
                SwapCrosswordCell cell = Instantiate(cellTemplate, boardRoot);
                cell.name = "CrosswordCell_" + i;
                cell.Setup(this, i, letters[i], layout.cellNumbers[i]);
                cell.gameObject.SetActive(true);
                generated.Add(cell.gameObject);
                cells.Add(cell);
            }
            if (cluesText != null) cluesText.text = BuildClueText(data);
            Refresh();
            LayoutRebuilder.ForceRebuildLayoutImmediate(boardRoot);
        }

        void ShuffleLetters()
        {
            var occupied = new List<int>();
            for (int i = 0; i < letters.Length; i++)
                if (letters[i] != null && !fixedMask[i]) occupied.Add(i);
            for (int i = occupied.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                string temp = letters[occupied[i]];
                letters[occupied[i]] = letters[occupied[j]];
                letters[occupied[j]] = temp;
            }

            // 同じ文字が多くても、開始時に完成済みになることは避ける。
            if (!MatchesSolution()) return;
            for (int i = 0; i < occupied.Count; i++)
                for (int j = i + 1; j < occupied.Count; j++)
                    if (letters[occupied[i]] != letters[occupied[j]])
                    {
                        string temp = letters[occupied[i]];
                        letters[occupied[i]] = letters[occupied[j]];
                        letters[occupied[j]] = temp;
                        return;
                    }
        }

        public void SelectCell(int index)
        {
            if (!isActiveAndEnabled || !inputEnabled || solved || layout == null || index < 0 ||
                index >= cells.Count || cells[index] == null || fixedMask[index])
                return;
            if (selectedIndex == index) { selectedIndex = -1; Refresh(); return; }
            if (selectedIndex < 0) { selectedIndex = index; Refresh(); return; }

            int first = selectedIndex;
            selectedIndex = -1;
            if (letters[first] != letters[index])
                moveHistory.Push(new Vector2Int(first, index));
            string temp = letters[first];
            letters[first] = letters[index];
            letters[index] = temp;
            cells[first].SetLetter(letters[first]);
            cells[index].SetLetter(letters[index]);
            solved = MatchesSolution();
            Refresh();
            if (!solved) return;
            onBoardSolved.Invoke();
            if (currentIndex == puzzles.Length - 1) onStageCompleted.Invoke();
        }

        public void ResetBoard()
        {
            if (!inputEnabled || solved || initialLetters == null) return;
            letters = (string[])initialLetters.Clone();
            moveHistory.Clear();
            selectedIndex = -1;
            for (int i = 0; i < cells.Count; i++)
                if (cells[i] != null) cells[i].SetLetter(letters[i]);
            Refresh();
        }

        public void UndoLastMove()
        {
            if (!isActiveAndEnabled || !inputEnabled || solved || moveHistory.Count == 0)
                return;

            Vector2Int move = moveHistory.Pop();
            string temp = letters[move.x];
            letters[move.x] = letters[move.y];
            letters[move.y] = temp;
            cells[move.x].SetLetter(letters[move.x]);
            cells[move.y].SetLetter(letters[move.y]);
            selectedIndex = -1;
            Refresh();
        }

        public void Continue()
        {
            if (!isActiveAndEnabled || !inputEnabled || !solved || puzzles == null ||
                currentIndex + 1 >= puzzles.Length) return;
            onBoardConfirmed.Invoke();
            currentIndex++;
            LoadPuzzle(puzzles[currentIndex]);
        }

        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
            if (!enabled) selectedIndex = -1;
            Refresh();
        }

        bool MatchesSolution()
        {
            for (int i = 0; i < letters.Length; i++)
                if (letters[i] != layout.solution[i]) return false;
            return true;
        }

        void Refresh()
        {
            if (layout == null) return;
            for (int i = 0; i < cells.Count; i++)
                if (cells[i] != null)
                    cells[i].SetAppearance(fixedMask[i] ? fixedColor :
                        i == selectedIndex ? selectedColor : normalColor,
                        fixedMask[i] ? fixedLetterColor : letterColor);

            int correctWords = 0;
            for (int i = 0; i < layout.wordCells.Length; i++)
            {
                bool correct = true;
                foreach (int index in layout.wordCells[i])
                    if (letters[index] != layout.solution[index]) { correct = false; break; }
                if (correct) correctWords++;
            }
            if (progressText != null) progressText.text = correctWords + "/" + layout.wordCells.Length;
            if (feedbackText != null) feedbackText.text = solved ? "クロスワード完成！" :
                selectedIndex >= 0 ? "入れ替える文字を選ぼう" : "2つの文字を選んで入れ替えよう";
            if (resetButton != null) resetButton.interactable = inputEnabled && !solved;
            if (undoButton != null) undoButton.interactable = inputEnabled && !solved && moveHistory.Count > 0;
            if (continueButton != null)
            {
                continueButton.gameObject.SetActive(solved && puzzles != null && currentIndex + 1 < puzzles.Length);
                continueButton.interactable = inputEnabled;
            }
        }

        string BuildClueText(SwapCrosswordData data)
        {
            var text = new StringBuilder();
            for (int direction = 0; direction < 2; direction++)
                for (int i = 0; i < data.words.Length; i++)
                {
                    CrosswordWord word = data.words[i];
                    if ((int)word.direction != direction) continue;
                    if (text.Length > 0) text.Append('\n');
                    text.Append(direction == 0 ? "ヨコ " : "タテ ");
                    text.Append(layout.wordNumbers[i]).Append("：");
                    text.Append(string.IsNullOrWhiteSpace(word.clue)
                        ? layout.wordCells[i].Length + "文字" : word.clue);
                }
            return text.ToString();
        }
    }
}
