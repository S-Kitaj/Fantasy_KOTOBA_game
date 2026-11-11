using UnityEngine;

// スマホを縦向きで持っている間、画面を覆って「横向きにしてください」と出す。
// Assets/Resources/OrientationGuide.prefab に置いておくと、ゲーム開始時に自動で出てきて、シーンを移っても残る。
// 各シーンに置く必要はない。Prefab は Tools > メニューと横向き案内を作る で作れる。
public class OrientationGuide : MonoBehaviour
{
    // Assets/Resources からの場所。拡張子は付けない。
    private const string PrefabPath = "OrientationGuide";

    [Tooltip("縦向きの間だけ表示するパネルです。")]
    [SerializeField] private GameObject guidePanel;
    [Tooltip("エディタで、Game ビューを縦長にした時にも表示します。見た目の確認用です。")]
    [SerializeField] private bool previewInEditor = true;

    // ゲーム開始時に一度だけ作り、シーンを移っても消さない。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Spawn()
    {
        if (FindFirstObjectByType<OrientationGuide>() != null)
            return;

        OrientationGuide prefab = Resources.Load<OrientationGuide>(PrefabPath);

        // Prefab をまだ作っていない間は何もしない。
        if (prefab == null)
            return;

        OrientationGuide guide = Instantiate(prefab);
        guide.name = prefab.name;
        DontDestroyOnLoad(guide.gameObject);
    }

    private void Awake()
    {
        if (guidePanel == null)
        {
            Debug.LogError("OrientationGuide: Guide Panel を設定してください。", this);
            enabled = false;
            return;
        }

        guidePanel.SetActive(false);
    }

    private void Update()
    {
        bool show = ShouldShow();

        if (guidePanel.activeSelf != show)
            guidePanel.SetActive(show);
    }

    private bool ShouldShow()
    {
#if UNITY_EDITOR
        return previewInEditor && WebBrowserInfo.IsPortrait;
#else
        return WebBrowserInfo.IsTouchDevice && WebBrowserInfo.IsPortrait;
#endif
    }
}
