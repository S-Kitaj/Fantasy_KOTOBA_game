using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewWordPuzzleStage", menuName = "Word Puzzle/Stage Data")]
public class WordPuzzleStageData : ScriptableObject
{
    [Header("Stage")]
    public string stageName;
    public Sprite backgroundSprite;

    [Header("Puzzles")]
    [Tooltip("画面に表示する総問題数です。0なら、下のPuzzlesに登録した件数を表示します。")]
    [Min(0)] public int totalPuzzleCount;
    public List<WordPuzzleData> puzzles = new List<WordPuzzleData>();
}
