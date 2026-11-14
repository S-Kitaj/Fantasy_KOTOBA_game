using System;
using UnityEngine;

namespace WordCreation.SeekWords
{
    [Serializable]
    public sealed class SeekWordsWord
    {
        [Tooltip("盤面と同じ表記で入力します。ひらがな・カタカナ、大文字・小文字は区別します。")]
        public string answer;
        [TextArea(1, 3)] public string clue;
    }

    [Serializable]
    public sealed class SeekWordsDoubleUseCell
    {
        [Tooltip("上から何行目か。最上段は1です。")]
        [Min(1)] public int row = 1;
        [Tooltip("左から何列目か。左端は1です。. の空き位置も数えます。")]
        [Min(1)] public int column = 1;
    }

    [CreateAssetMenu(fileName = "SeekWordsData", menuName = "Word Puzzle/Seek Words Data")]
    public sealed class SeekWordsData : ScriptableObject
    {
        [Tooltip("1要素が1行。各行は同じマス数にし、マスを置かない位置は半角の . を入力します。連続した . の数だけ隙間を作れます。")]
        public string[] rows = { "うしすな", "さおまは", "かなほし", "あわなみ" };
        public SeekWordsWord[] words =
        {
            new SeekWordsWord { answer = "うしお", clue = "海の水のこと" },
            new SeekWordsWord { answer = "すなはま", clue = "砂が広がる海辺" },
            new SeekWordsWord { answer = "さかな", clue = "水の中を泳ぐ生き物" },
            new SeekWordsWord { answer = "ほし", clue = "夜空に光るもの" },
            new SeekWordsWord { answer = "あわ", clue = "水に浮かぶ小さな気体の粒" },
            new SeekWordsWord { answer = "なみ", clue = "海面のうねり" }
        };

        [Header("Double Use Cells")]
        [Tooltip("2つの正解単語で使用できるマス。Row/Columnは1から数えます。空のままなら従来どおりです。")]
        public SeekWordsDoubleUseCell[] doubleUseCells = new SeekWordsDoubleUseCell[0];

        [Header("Illustration Hints")]
        [Tooltip("ヒントボタンを押すたびに、Element 0から順に1枚ずつ表示します。")]
        public Sprite[] hintIllustrations = new Sprite[0];

        public SeekWordsState CreateState()
        {
            if (words == null) throw new ArgumentException("Wordsを設定してください。");
            var answers = new string[words.Length];
            for (int i = 0; i < answers.Length; i++)
            {
                if (words[i] == null) throw new ArgumentException("Wordsに空の要素があります。");
                answers[i] = words[i].answer;
            }
            int[] doubleUseIndices = null;
            if (doubleUseCells != null && doubleUseCells.Length > 0)
            {
                if (rows == null || rows.Length == 0)
                    throw new ArgumentException("Rowsに盤面の行を設定してください。");
                int columns = SeekWordsState.Elements(rows[0]).Length;
                doubleUseIndices = new int[doubleUseCells.Length];
                for (int i = 0; i < doubleUseCells.Length; i++)
                {
                    SeekWordsDoubleUseCell cell = doubleUseCells[i];
                    if (cell == null || cell.row < 1 || cell.row > rows.Length
                        || cell.column < 1 || cell.column > columns)
                        throw new ArgumentException("Double Use CellsのRow/Columnは、盤面内の位置を1から数えて設定してください。");
                    doubleUseIndices[i] = (cell.row - 1) * columns + cell.column - 1;
                }
            }
            return new SeekWordsState(rows, answers, doubleUseIndices);
        }
    }
}
