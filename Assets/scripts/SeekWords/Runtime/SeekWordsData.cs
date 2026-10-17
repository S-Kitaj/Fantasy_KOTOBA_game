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
            return new SeekWordsState(rows, answers);
        }
    }
}
