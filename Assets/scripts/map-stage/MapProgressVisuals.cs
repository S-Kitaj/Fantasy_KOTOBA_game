using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// クリア済みのノードに応じて、マップのImageを出したり消したりする。
// マップが少しずつ豊かになる演出に使う。常に有効なオブジェクトに付ける。
public class MapProgressVisuals : MonoBehaviour
{
    [Serializable]
    private class ClearedReward
    {
        [Tooltip("このノードをクリアしていたら、下のImageを切り替えます。")]
        public MapNode node;
        public List<Image> showImages = new List<Image>();
        public List<Image> hideImages = new List<Image>();
    }

    [Tooltip("ノードごとに、クリア後のマップの見た目を登録します。")]
    [SerializeField] private List<ClearedReward> rewards = new List<ClearedReward>();

    private void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        // まず全てを未クリアの状態に戻す。シーンでの設定ミスで先に見えてしまうのを防ぐ。
        foreach (ClearedReward reward in rewards)
        {
            if (reward == null)
                continue;

            SetVisible(reward.showImages, false);
            SetVisible(reward.hideImages, true);
        }

        // クリア済みのノードの分だけ切り替える。
        foreach (ClearedReward reward in rewards)
        {
            if (reward == null || reward.node == null)
                continue;

            if (!GameProgress.IsCleared(reward.node.nodeId))
                continue;

            SetVisible(reward.showImages, true);
            SetVisible(reward.hideImages, false);
        }
    }

    private static void SetVisible(List<Image> images, bool value)
    {
        if (images == null)
            return;

        foreach (Image image in images)
        {
            if (image == null)
                continue;

            image.gameObject.SetActive(value);
            image.enabled = value;
        }
    }
}
