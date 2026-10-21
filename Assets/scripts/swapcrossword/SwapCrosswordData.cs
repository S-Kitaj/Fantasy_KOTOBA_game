using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace WordCreation.SwapCrossword
{
    public enum CrosswordDirection { Across, Down }

    public enum CrosswordStartMode { Shuffle, Manual }

    [Serializable]
    public sealed class CrosswordWord
    {
        public string answer;
        [TextArea(1, 3)] public string clue;
        [Min(0)] public int row;
        [Min(0)] public int column;
        public CrosswordDirection direction;
    }

    [Serializable]
    public sealed class CrosswordFixedCell
    {
        [Min(0)] public int row;
        [Min(0)] public int column;
    }

    [Serializable]
    public sealed class CrosswordStartingCell
    {
        [Min(0)] public int row;
        [Min(0)] public int column;
        [Tooltip("ゲーム開始時にこのマスへ置く1文字。")]
        public string letter;
    }

    public sealed class CrosswordLayout
    {
        public readonly int rows;
        public readonly int columns;
        public readonly string[] solution;
        public readonly int[][] wordCells;
        public readonly int[] cellNumbers;
        public readonly int[] wordNumbers;
        public readonly bool[] fixedCells;
        public readonly string[] startingLetters;

        public CrosswordLayout(int rows, int columns, string[] solution, int[][] wordCells,
            int[] cellNumbers, int[] wordNumbers, bool[] fixedCells, string[] startingLetters)
        {
            this.rows = rows;
            this.columns = columns;
            this.solution = solution;
            this.wordCells = wordCells;
            this.cellNumbers = cellNumbers;
            this.wordNumbers = wordNumbers;
            this.fixedCells = fixedCells;
            this.startingLetters = startingLetters;
        }
    }

    [CreateAssetMenu(fileName = "SwapCrosswordData", menuName = "Word Puzzle/Swap Crossword Data")]
    public sealed class SwapCrosswordData : ScriptableObject
    {
        [Min(2)] public int rows = 5;
        [Min(2)] public int columns = 5;
        [Tooltip("行・列は0から数えます。ヨコ・タテの単語が交差するマスでは、同じ文字を指定してください。")]
        public CrosswordWord[] words = new CrosswordWord[0];
        [Tooltip("最初から正しい位置に置き、入れ替えられない文字マス。行・列は0から数えます。")]
        public CrosswordFixedCell[] fixedCells = new CrosswordFixedCell[0];

        [Header("Starting letters")]
        [Tooltip("Shuffle: 固定マス以外を毎回ランダム配置。Manual: 下のStarting Cellsで開始時の文字を指定。")]
        public CrosswordStartMode startMode = CrosswordStartMode.Shuffle;
        [Tooltip("Manualのとき、動かせるすべてのマスを1回ずつ指定します。行・列は0から数えます。固定マスは指定しません。")]
        public CrosswordStartingCell[] startingCells = new CrosswordStartingCell[0];

        public CrosswordLayout CreateLayout()
        {
            if (rows < 2 || columns < 2 || words == null || words.Length < 2)
                throw new ArgumentException("Rows・Columnsは2以上、Wordsは交差する2語以上を設定してください。");

            var solution = new string[rows * columns];
            var across = new bool[solution.Length];
            var down = new bool[solution.Length];
            var wordCells = new int[words.Length][];
            var starts = new int[words.Length];
            bool hasIntersection = false;

            for (int i = 0; i < words.Length; i++)
            {
                CrosswordWord word = words[i];
                if (word == null) throw new ArgumentException("Wordsに空の要素があります。");
                string[] letters = SplitLetters(word.answer);
                if (letters.Length < 2) throw new ArgumentException("各Answerは2文字以上にしてください。");
                if (word.row < 0 || word.column < 0 || word.row >= rows || word.column >= columns ||
                    (word.direction == CrosswordDirection.Across && word.column + letters.Length > columns) ||
                    (word.direction == CrosswordDirection.Down && word.row + letters.Length > rows))
                    throw new ArgumentException("Wordsの行・列または長さが盤面からはみ出しています。");

                var cells = new int[letters.Length];
                starts[i] = word.row * columns + word.column;
                for (int j = 0; j < letters.Length; j++)
                {
                    int row = word.row + (word.direction == CrosswordDirection.Down ? j : 0);
                    int column = word.column + (word.direction == CrosswordDirection.Across ? j : 0);
                    int index = row * columns + column;
                    bool[] ownDirection = word.direction == CrosswordDirection.Across ? across : down;
                    if (ownDirection[index]) throw new ArgumentException("同じ向きの単語が同じマスを重複使用しています。");
                    if (solution[index] != null && solution[index] != letters[j])
                        throw new ArgumentException("交差する単語の文字が一致していません。");
                    if (solution[index] != null) hasIntersection = true;
                    solution[index] = letters[j];
                    ownDirection[index] = true;
                    cells[j] = index;
                }
                wordCells[i] = cells;
            }
            if (!hasIntersection) throw new ArgumentException("ヨコとタテの単語を1か所以上交差させてください。");

            var fixedMask = new bool[solution.Length];
            if (fixedCells != null)
            {
                foreach (CrosswordFixedCell cell in fixedCells)
                {
                    if (cell == null || cell.row < 0 || cell.row >= rows ||
                        cell.column < 0 || cell.column >= columns)
                        throw new ArgumentException("Fixed Cellsの行・列が盤面からはみ出しています。");

                    int index = cell.row * columns + cell.column;
                    if (solution[index] == null)
                        throw new ArgumentException("Fixed Cellsには単語があるマスを指定してください。");
                    if (fixedMask[index])
                        throw new ArgumentException("Fixed Cellsに同じマスが重複しています。");
                    fixedMask[index] = true;
                }
            }

            var movableLetters = new HashSet<string>();
            for (int i = 0; i < solution.Length; i++)
                if (solution[i] != null && !fixedMask[i]) movableLetters.Add(solution[i]);
            if (movableLetters.Count < 2)
                throw new ArgumentException("動かせるマスに、異なる文字を2種類以上残してください。");

            string[] startingLetters = null;
            if (startMode == CrosswordStartMode.Manual)
            {
                startingLetters = (string[])solution.Clone();
                var remaining = new Dictionary<string, int>(StringComparer.Ordinal);
                int movableCount = 0;
                for (int i = 0; i < solution.Length; i++)
                {
                    if (solution[i] == null || fixedMask[i]) continue;
                    movableCount++;
                    if (!remaining.ContainsKey(solution[i])) remaining[solution[i]] = 0;
                    remaining[solution[i]]++;
                }

                if (startingCells == null || startingCells.Length != movableCount)
                    throw new ArgumentException("Manualでは、動かせる全" + movableCount +
                        "マスをStarting Cellsへ1回ずつ登録してください。固定マスは登録しません。");

                var assigned = new bool[solution.Length];
                for (int i = 0; i < startingCells.Length; i++)
                {
                    CrosswordStartingCell cell = startingCells[i];
                    if (cell == null || cell.row < 0 || cell.row >= rows ||
                        cell.column < 0 || cell.column >= columns)
                        throw new ArgumentException("Starting CellsのElement " + i + "の行・列が範囲外です。");

                    int index = cell.row * columns + cell.column;
                    if (solution[index] == null)
                        throw new ArgumentException("Starting Cellsの(" + cell.row + ", " + cell.column + ")は空白マスです。");
                    if (fixedMask[index])
                        throw new ArgumentException("Starting Cellsの(" + cell.row + ", " + cell.column + ")は固定マスです。登録不要です。");
                    if (assigned[index])
                        throw new ArgumentException("Starting Cellsの(" + cell.row + ", " + cell.column + ")が重複しています。");

                    string[] letters = SplitLetters(cell.letter);
                    if (letters.Length != 1)
                        throw new ArgumentException("Starting CellsのElement " + i + "には1文字だけ入力してください。");
                    string letter = letters[0];
                    if (!remaining.TryGetValue(letter, out int count) || count == 0)
                        throw new ArgumentException("Starting CellsのElement " + i + "の文字「" + letter +
                            "」が多すぎるか、答えに含まれていません。");
                    remaining[letter] = count - 1;
                    startingLetters[index] = letter;
                    assigned[index] = true;
                }

                for (int i = 0; i < solution.Length; i++)
                    if (solution[i] != null && !fixedMask[i] && !assigned[i])
                        throw new ArgumentException("Starting Cellsに(" + (i / columns) + ", " +
                            (i % columns) + ")を追加してください。");

                bool alreadySolved = true;
                for (int i = 0; i < solution.Length; i++)
                    if (startingLetters[i] != solution[i]) { alreadySolved = false; break; }
                if (alreadySolved)
                    throw new ArgumentException("Manualの開始配置が完成済みです。異なる文字の位置を入れ替えてください。");
            }

            var numberedStarts = new SortedSet<int>(starts);
            var cellNumbers = new int[solution.Length];
            var wordNumbers = new int[words.Length];
            int number = 1;
            foreach (int start in numberedStarts) cellNumbers[start] = number++;
            for (int i = 0; i < words.Length; i++) wordNumbers[i] = cellNumbers[starts[i]];
            return new CrosswordLayout(rows, columns, solution, wordCells, cellNumbers, wordNumbers,
                fixedMask, startingLetters);
        }

        static string[] SplitLetters(string text)
        {
            var letters = new List<string>();
            string normalized = (text ?? "").Trim().Normalize(NormalizationForm.FormC);
            TextElementEnumerator elements = StringInfo.GetTextElementEnumerator(normalized);
            while (elements.MoveNext())
            {
                string letter = elements.GetTextElement();
                if (string.IsNullOrWhiteSpace(letter))
                    throw new ArgumentException("Answerに空白を入れないでください。");
                letters.Add(letter);
            }
            return letters.ToArray();
        }
    }
}
