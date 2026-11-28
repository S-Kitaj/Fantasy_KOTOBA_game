using UnityEngine;
using UnityEngine.UI;

// MapNode の見た目を、未解放・解放済み・クリア済みで切り替える。
// MapNode は「どこへ行けるか」を決め、見せ方はこのコンポーネントが担当する。
public class MapNodeView : MonoBehaviour
{
    [SerializeField] private MapNode node;

    [Header("Sprites")]
    [Tooltip("切り替える対象のImageです。未設定なら同じオブジェクトのImageを探します。")]
    [SerializeField] private Image nodeImage;
    [SerializeField] private Sprite lockedSprite;
    [SerializeField] private Sprite unlockedSprite;
    [SerializeField] private Sprite clearedSprite;

    [Header("Objects")]
    [Tooltip("未解放の間だけ隠すオブジェクトです。")]
    [SerializeField] private GameObject[] hideWhileLocked;
    [Tooltip("未解放の間だけ表示するオブジェクトです。鍵のマークなどに使います。")]
    [SerializeField] private GameObject[] showWhileLocked;

    [Header("Colors")]
    [Tooltip("未解放のときにImageへ掛ける色です。")]
    [SerializeField] private Color lockedColor = new Color(0.35f, 0.35f, 0.45f, 1f);
    [SerializeField] private Color unlockedColor = Color.white;

    private bool unlockPresentationPending;

    public void SetUnlockPresentationPending(bool value)
    {
        unlockPresentationPending = value;
        // 解放演出側の OnEnable が先に呼ばれる場合、Awake で Node が設定されるまで待つ。
        if (node != null && isActiveAndEnabled) Refresh();
    }

    private void Awake()
    {
        if (nodeImage == null)
            nodeImage = GetComponent<Image>();

        if (node == null)
            node = GetComponent<MapNode>();
    }

    private void OnEnable()
    {
        Refresh();
    }

    // 進行状況が変わった後に、もう一度反映したい場合に呼ぶ。
    public void Refresh()
    {
        if (node == null)
        {
            Debug.LogError("MapNodeView: Node を設定してください。", this);
            return;
        }

        bool unlocked = node.IsUnlocked && !unlockPresentationPending;
        bool cleared = node.IsCleared;

        if (nodeImage != null)
        {
            Sprite sprite = !unlocked
                ? lockedSprite
                : cleared ? clearedSprite : unlockedSprite;

            if (sprite != null)
                nodeImage.sprite = sprite;

            nodeImage.color = unlocked ? unlockedColor : lockedColor;
        }

        SetActive(hideWhileLocked, unlocked);
        SetActive(showWhileLocked, !unlocked);
    }

    private static void SetActive(GameObject[] objects, bool value)
    {
        if (objects == null)
            return;

        foreach (GameObject target in objects)
        {
            if (target != null)
                target.SetActive(value);
        }
    }
}
