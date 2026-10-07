using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace WordCreation.SeekWords
{
    // UIやUnityに依存しない、盤面と選択経路の管理。
    public sealed class SeekWordsState
    {
        public sealed class FoundWord
        {
            public int AnswerIndex { get; }
            public int[] Cells { get; }
            public int[] Route { get; }
            public FoundWord(int answerIndex, int[] cells, int[] route = null)
            { AnswerIndex = answerIndex; Cells = cells; Route = route ?? cells; }
        }

        readonly string[] letters;
        readonly string[] answers;
        readonly bool[] used;
        readonly bool[] found;
        readonly List<int> selection = new List<int>();
        readonly List<int> route = new List<int>();
        readonly List<FoundWord> foundWords = new List<FoundWord>();

        public int Columns { get; }
        public int Rows { get; }
        public int CellCount => letters.Length;
        public int AnswerCount => answers.Length;
        public int FoundCount => foundWords.Count;
        public bool IsComplete => FoundCount == AnswerCount;
        public IReadOnlyList<int> Selection => selection;
        public IReadOnlyList<int> SelectionRoute => route;
        public IReadOnlyList<FoundWord> FoundWords => foundWords;
        public string SelectedWord
        {
            get
            {
                var text = new StringBuilder();
                foreach (int index in selection) text.Append(letters[index]);
                return text.ToString();
            }
        }

        public SeekWordsState(string[] rowTexts, string[] answerTexts)
        {
            if (rowTexts == null || rowTexts.Length == 0)
                throw new ArgumentException("Rowsに盤面の行を設定してください。");
            Rows = rowTexts.Length;
            Columns = Elements(rowTexts[0]).Length;
            if (Columns == 0) throw new ArgumentException("盤面の行が空です。");
            var cells = new List<string>();
            foreach (string row in rowTexts)
            {
                string[] elements = Elements(row);
                if (elements.Length != Columns)
                    throw new ArgumentException("すべての行の文字数を同じにしてください。");
                foreach (string letter in elements)
                    if (string.IsNullOrWhiteSpace(letter))
                        throw new ArgumentException("盤面の途中に空白を入れないでください。");
                cells.AddRange(elements);
            }
            if (answerTexts == null || answerTexts.Length == 0)
                throw new ArgumentException("Wordsに正解の単語を1つ以上設定してください。");
            letters = cells.ToArray();
            answers = new string[answerTexts.Length];
            var unique = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < answers.Length; i++)
            {
                answers[i] = Normalize(answerTexts[i]);
                if (string.IsNullOrWhiteSpace(answers[i]) || !unique.Add(answers[i]))
                    throw new ArgumentException("正解の単語に空欄や重複があります。");
                if (Elements(answers[i]).Length > letters.Length)
                    throw new ArgumentException("盤面より長い正解の単語があります。");
            }
            used = new bool[letters.Length];
            found = new bool[answers.Length];
        }

        public static string Normalize(string value) => (value ?? "").Trim().Normalize(NormalizationForm.FormC);
        public static string[] Elements(string value)
        {
            var result = new List<string>();
            TextElementEnumerator enumerator = StringInfo.GetTextElementEnumerator(Normalize(value));
            while (enumerator.MoveNext()) result.Add(enumerator.GetTextElement());
            return result.ToArray();
        }

        bool IsValid(int index) => index >= 0 && index < CellCount;
        public string LetterAt(int index) => letters[index];
        public bool IsUsed(int index) => IsValid(index) && used[index];
        public bool IsFound(int answerIndex) => found[answerIndex];
        public bool IsSelected(int index) => selection.Contains(index);

        public bool AreAdjacent(int a, int b)
        {
            if (!IsValid(a) || !IsValid(b)) return false;
            int rowDistance = Math.Abs(a / Columns - b / Columns);
            int columnDistance = Math.Abs(a % Columns - b % Columns);
            return rowDistance + columnDistance == 1; // 上下左右のみ。斜めは2になる。
        }

        public bool Begin(int index)
        {
            selection.Clear(); route.Clear();
            if (!IsValid(index) || used[index]) return false;
            selection.Add(index); route.Add(index);
            return true;
        }

        public bool Extend(int index)
        {
            if (!IsValid(index) || route.Count == 0) return false;
            int last = route[route.Count - 1];
            if (index == last) return false;
            if (AreAdjacent(last, index)) return MoveOneStep(index);

            // 素早くドラッグしても、一直線の確定済みマスだけは飛び越せる。
            // 未使用マスを飛ばす、斜めに飛ぶ、盤面の端をまたぐことはできない。
            int step;
            if (last / Columns == index / Columns) step = index > last ? 1 : -1;
            else if (last % Columns == index % Columns) step = index > last ? Columns : -Columns;
            else return false;
            for (int next = last + step; next != index; next += step)
                if (!used[next]) return false;

            // 不正な再訪だった場合は、途中までの移動も元へ戻す。
            int[] oldRoute = route.ToArray();
            int[] oldSelection = selection.ToArray();
            for (int next = last + step; ; next += step)
            {
                if (!MoveOneStep(next))
                {
                    route.Clear(); route.AddRange(oldRoute);
                    selection.Clear(); selection.AddRange(oldSelection);
                    return false;
                }
                if (next == index) break;
            }
            return true;
        }

        bool MoveOneStep(int index)
        {
            int last = route[route.Count - 1];
            if (!AreAdjacent(last, index)) return false;
            // 通過した暗いマスを含めて経路を戻す。文字は未使用マスの分だけ戻す。
            if (route.Count >= 2 && index == route[route.Count - 2])
            {
                route.RemoveAt(route.Count - 1);
                if (!used[last]) selection.RemoveAt(selection.Count - 1);
                return true;
            }
            if (!used[index] && selection.Contains(index)) return false;
            route.Add(index);
            if (!used[index]) selection.Add(index);
            return true;
        }

        public bool Commit(out int answerIndex)
        {
            answerIndex = -1;
            string word = SelectedWord;
            for (int i = 0; i < answers.Length; i++)
            {
                if (found[i] || !string.Equals(word, answers[i], StringComparison.Ordinal)) continue;
                int[] path = selection.ToArray();
                int routeLength = route.Count;
                while (routeLength > 0 && used[route[routeLength - 1]]) routeLength--;
                int[] completeRoute = route.GetRange(0, routeLength).ToArray();
                foreach (int index in path) used[index] = true;
                found[i] = true;
                foundWords.Add(new FoundWord(i, path, completeRoute));
                answerIndex = i;
                break;
            }
            selection.Clear(); route.Clear();
            return answerIndex >= 0;
        }

        public void CancelSelection() { selection.Clear(); route.Clear(); }

        public bool UndoLast(out int answerIndex)
        {
            selection.Clear(); route.Clear();
            answerIndex = -1;
            if (foundWords.Count == 0) return false;
            FoundWord word = foundWords[foundWords.Count - 1];
            foreach (int index in word.Cells) used[index] = false;
            found[word.AnswerIndex] = false;
            foundWords.RemoveAt(foundWords.Count - 1);
            answerIndex = word.AnswerIndex;
            return true;
        }

        public void Reset()
        {
            selection.Clear(); route.Clear(); foundWords.Clear();
            Array.Clear(used, 0, used.Length);
            Array.Clear(found, 0, found.Length);
        }
    }
}
