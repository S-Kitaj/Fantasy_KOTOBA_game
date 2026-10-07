using System.Collections.Generic;
using UnityEngine;

// クリア済みステージと、マップで最後にいた場所を自動保存する。
// セーブ画面は作らず、ステージをクリアした瞬間に PlayerPrefs へ書き込む。
public static class GameProgress
{
    private const string ClearedNodesKey = "Progress_ClearedNodes";
    private const string LastNodeKey = "Progress_LastNode";
    private const int NoNode = -1;

    private static HashSet<int> clearedNodes;

    private static HashSet<int> ClearedNodes
    {
        get
        {
            if (clearedNodes == null)
                Load();

            return clearedNodes;
        }
    }

    // マップで最後にいたノード番号。まだ一度も入っていなければ -1。
    public static int LastNodeId
    {
        get { return PlayerPrefs.GetInt(LastNodeKey, NoNode); }
        set
        {
            PlayerPrefs.SetInt(LastNodeKey, value);
            PlayerPrefs.Save();
        }
    }

    // タイトルで「続きから」を出すかどうかの判定に使う。
    public static bool HasSaveData
    {
        get { return ClearedNodes.Count > 0 || LastNodeId != NoNode; }
    }

    public static int ClearedCount
    {
        get { return ClearedNodes.Count; }
    }

    public static bool IsCleared(int nodeId)
    {
        return ClearedNodes.Contains(nodeId);
    }

    // ステージをクリアした瞬間に呼ぶ。すでに記録済みなら何もしない。
    public static void MarkCleared(int nodeId)
    {
        if (nodeId < 0)
        {
            Debug.LogWarning($"GameProgress: ノード番号 {nodeId} は記録できません。StageClearRecorder の Node Id を確認してください。");
            return;
        }

        if (!ClearedNodes.Add(nodeId))
            return;

        Save();
    }

    // タイトルの「はじめから」で呼ぶ。
    public static void ResetAll()
    {
        ClearedNodes.Clear();
        PlayerPrefs.DeleteKey(ClearedNodesKey);
        PlayerPrefs.DeleteKey(LastNodeKey);
        PlayerPrefs.Save();
    }

    private static void Load()
    {
        clearedNodes = new HashSet<int>();
        string saved = PlayerPrefs.GetString(ClearedNodesKey, string.Empty);

        if (string.IsNullOrEmpty(saved))
            return;

        foreach (string part in saved.Split(','))
        {
            int nodeId;
            if (int.TryParse(part, out nodeId))
                clearedNodes.Add(nodeId);
        }
    }

    private static void Save()
    {
        List<int> sorted = new List<int>(ClearedNodes);
        sorted.Sort();
        PlayerPrefs.SetString(ClearedNodesKey, string.Join(",", sorted));
        PlayerPrefs.Save();
    }

#if UNITY_EDITOR
    // エディタでは PlayerPrefs が再生のたびに残るので、テスト用に消せるようにしておく。
    [UnityEditor.MenuItem("Tools/進行データを消す")]
    private static void ResetAllFromMenu()
    {
        ResetAll();
        Debug.Log("GameProgress: 進行データを消しました。");
    }
#endif
}
