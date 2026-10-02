using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "NewWordPuzzle", menuName = "Word Puzzle/Puzzle Data")]
public class WordPuzzleData : ScriptableObject
{
    [Header("Mixed Dialogue")]
    [FormerlySerializedAs("cursedText")]
    [TextArea(1, 3)]
    [Tooltip("パズル文字より前に、通常速度で表示する文章です。")]
    public string beforePuzzleText;

    [TextArea(1, 3)]
    [Tooltip("パズル文字より後に、通常速度で表示する文章です。")]
    public string afterPuzzleText;

    [TextArea(2, 5)]
    public string trueFeeling;

    [Header("Reverse Puzzle")]
    [Tooltip("タイルに最初に表示する文字列です。例：いかつうほま")]
    public string initialText;

    [Tooltip("反転操作で完成させる正解です。例：まほうつかい")]
    public string answerText;

    [TextArea(1, 3)]
    [Tooltip("問題ごとの説明文。空なら共通の説明文を表示します。")]
    public string instructionText;
}
