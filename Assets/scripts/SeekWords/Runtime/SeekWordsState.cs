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
        readonly bool[] empty;
        readonly string[] answers;
        readonly int[] useCounts;
        readonly int[] maxUses;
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

        public SeekWordsState(string[] rowTexts, string[] answerTexts, IEnumerable<int> doubleUseCells = null)
        {
            if (rowTexts == null || rowTexts.Length == 0)
                throw new ArgumentException("Rowsに盤面の行を設定してください。");
            Rows = rowTexts.Length;
            Columns = Elements(rowTexts[0]).Length;
            if (Columns == 0) throw new ArgumentException("盤面の行が空です。");
            var cells = new List<string>();
            var emptyCells = new List<bool>();
            int playableCount = 0;
            foreach (string row in rowTexts)
            {
                string[] elements = Elements(row);
                if (elements.Length != Columns)
                    throw new ArgumentException("すべての行のマス数を同じにしてください。隙間は半角の . で埋めてください。");
                foreach (string letter in elements)
                {
                    if (string.IsNullOrWhiteSpace(letter))
                        throw new ArgumentException("盤面の隙間には空白ではなく半角の . を入れてください。");
                    bool isEmpty = letter == ".";
                    emptyCells.Add(isEmpty);
                    cells.Add(isEmpty ? "" : letter);
                    if (!isEmpty) playableCount++;
                }
            }
            if (playableCount == 0) throw new ArgumentException("盤面に文字のあるマスを1つ以上設定してください。");
            if (answerTexts == null || answerTexts.Length == 0)
                throw new ArgumentException("Wordsに正解の単語を1つ以上設定してください。");
            letters = cells.ToArray();
            empty = emptyCells.ToArray();
            useCounts = new int[letters.Length];
            maxUses = new int[letters.Length];
            for (int i = 0; i < maxUses.Length; i++) maxUses[i] = 1;
            int totalLetterUses = playableCount;
            if (doubleUseCells != null)
                foreach (int index in doubleUseCells)
                {
                    if (!IsPlayable(index))
                        throw new ArgumentException("Double Use Cellsには文字のあるマスを設定してください。");
                    // 同じマスが設定で重複していても、使える回数は2回まで。
                    if (maxUses[index] == 1) totalLetterUses++;
                    maxUses[index] = 2;
                }
            answers = new string[answerTexts.Length];
            var unique = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < answers.Length; i++)
            {
                answers[i] = Normalize(answerTexts[i]);
                if (string.IsNullOrWhiteSpace(answers[i]) || !unique.Add(answers[i]))
                    throw new ArgumentException("正解の単語に空欄や重複があります。");
                if (Elements(answers[i]).Length > totalLetterUses)
                    throw new ArgumentException("盤面で使える文字の合計回数より長い正解の単語があります。");
            }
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
        public bool IsPlayable(int index) => IsValid(index) && !empty[index];
        public string LetterAt(int index) => letters[index];
        // IsUsedは「使い切ったマス」。1回使用した2回マスは、まだ文字として選ぶ。
        public bool IsUsed(int index) => IsPlayable(index) && useCounts[index] >= maxUses[index];
        public bool IsDoubleUse(int index) => IsPlayable(index) && maxUses[index] == 2;
        public int UseCountAt(int index) => IsPlayable(index) ? useCounts[index] : 0;
        public bool IsFound(int answerIndex) => found[answerIndex];
        public bool IsSelected(int index) => selection.Contains(index);

        int SelectedUseCountAt(int index)
        {
            int count = 0;
            foreach (int selected in selection)
                if (selected == index) count++;
            return count;
        }

        public bool AreAdjacent(int a, int b)
        {
            if (!IsPlayable(a) || !IsPlayable(b) || a == b) return false;
            int step = Direction(a, b);
            if (step == 0) return false;
            // 間がすべて空き位置なら、離れていても次のマスとして扱う。
            for (int next = a + step; next != b; next += step)
                if (IsPlayable(next)) return false;
            return true;
        }

        int Direction(int a, int b)
        {
            if (a / Columns == b / Columns) return b > a ? 1 : -1;
            if (a % Columns == b % Columns) return b > a ? Columns : -Columns;
            return 0; // 斜め移動と行の端をまたぐ移動は不可。
        }

        public bool Begin(int index)
        {
            selection.Clear(); route.Clear();
            if (!IsPlayable(index) || IsUsed(index)) return false;
            selection.Add(index); route.Add(index);
            return true;
        }

        public bool Extend(int index)
        {
            if (!IsPlayable(index) || route.Count == 0) return false;
            int last = route[route.Count - 1];
            if (index == last) return false;
            if (AreAdjacent(last, index)) return MoveOneStep(index);

            // 空き位置と確定済みマスを通過できる。未使用の文字マスは飛ばせない。
            int step = Direction(last, index);
            if (step == 0) return false;
            for (int next = last + step; next != index; next += step)
                if (IsPlayable(next) && !IsUsed(next)) return false;

            // 不正な再訪だった場合は、途中までの移動も元へ戻す。
            int[] oldRoute = route.ToArray();
            int[] oldSelection = selection.ToArray();
            for (int next = last + step; ; next += step)
            {
                // 空き位置は経路にも文字列にも含めない。線は両側のマスを直接結ぶ。
                if (IsPlayable(next) && !MoveOneStep(next))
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
            if (!IsPlayable(index)) return false;
            int last = route[route.Count - 1];
            if (!AreAdjacent(last, index)) return false;
            // 通過した暗いマスを含めて経路を戻す。文字は未使用マスの分だけ戻す。
            if (route.Count >= 2 && index == route[route.Count - 2])
            {
                route.RemoveAt(route.Count - 1);
                if (!IsUsed(last)) selection.RemoveAt(selection.Count - 1);
                return true;
            }
            // 回答済みの暗いマスは直進のみ。曲がる起点にはできない。
            if (IsUsed(last) && route.Count >= 2 &&
                Direction(route[route.Count - 2], last) != Direction(last, index)) return false;
            // 確定済みの使用回数と、今の単語内で選んだ回数を合わせて判定する。
            // 2回マスは同じ単語で2回選べる。直前のマスへ戻る操作は上の取り消しを優先。
            if (!IsUsed(index) && useCounts[index] + SelectedUseCountAt(index) >= maxUses[index])
                return false;
            route.Add(index);
            if (!IsUsed(index)) selection.Add(index);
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
                while (routeLength > 0 && IsUsed(route[routeLength - 1])) routeLength--;
                int[] completeRoute = route.GetRange(0, routeLength).ToArray();
                foreach (int index in path) useCounts[index]++;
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
            foreach (int index in word.Cells) useCounts[index]--;
            found[word.AnswerIndex] = false;
            foundWords.RemoveAt(foundWords.Count - 1);
            answerIndex = word.AnswerIndex;
            return true;
        }

        public void Reset()
        {
            selection.Clear(); route.Clear(); foundWords.Clear();
            Array.Clear(useCounts, 0, useCounts.Length);
            Array.Clear(found, 0, found.Length);
        }
    }
}
