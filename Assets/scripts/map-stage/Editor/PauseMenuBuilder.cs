using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Tools > メニューと横向き案内を作る で、次の2つを作る。
//   Assets/Resources/PauseMenu.prefab        … ステージ中のメニュー（PauseMenu）
//   Assets/Resources/OrientationGuide.prefab … スマホを縦向きにした時の案内（OrientationGuide）
// 開いているシーンは変更しない。見た目を変えたい時は、作られた Prefab を開いて直接調整して構わない。
public static class PauseMenuBuilder
{
    private const string PrefabFolder = "Assets/Resources";
    private const string PrefabPath = "Assets/Resources/PauseMenu.prefab";
    private const string GuidePrefabPath = "Assets/Resources/OrientationGuide.prefab";
    private const string FontName = "JF-Dot-Shinonome14B SDF 1";
    private const float FontSize = 14f;

    // ゲームで使っている8色から選ぶ。ボタンの色の切り替えも中間色が出ないようにする。
    private static readonly Color Dark = Hex("#11233A");
    private static readonly Color Navy = Hex("#3D4676");
    private static readonly Color Cream = Hex("#F0EAD6");
    private static readonly Color Yellow = Hex("#F6D97F");
    private static readonly Color Cyan = Hex("#48D7ED");

    [MenuItem("Tools/メニューと横向き案内を作る")]
    private static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("メニューと横向き案内", "Play を止めてから実行してください。", "OK");
            return;
        }

        if ((AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null ||
             AssetDatabase.LoadAssetAtPath<GameObject>(GuidePrefabPath) != null) &&
            !EditorUtility.DisplayDialog("メニューと横向き案内",
                "PauseMenu.prefab か OrientationGuide.prefab がすでにあります。作り直しますか？\nPrefab で調整した見た目は元に戻ります。",
                "作り直す", "やめる"))
            return;

        TMP_FontAsset font = FindFont();

        if (!AssetDatabase.IsValidFolder(PrefabFolder))
            AssetDatabase.CreateFolder("Assets", "Resources");

        GameObject menuPrefab = BuildPauseMenu(font);
        GameObject guidePrefab = BuildOrientationGuide(font);

        if (menuPrefab == null || guidePrefab == null)
            return;

        Selection.activeObject = menuPrefab;
        EditorGUIUtility.PingObject(menuPrefab);
        Debug.Log("PauseMenuBuilder: " + PrefabPath + " と " + GuidePrefabPath + " を作りました。ステージのシーンを開いて Play すると、右上にメニューボタンが出ます。");
    }

    private static GameObject BuildPauseMenu(TMP_FontAsset font)
    {
        // ステージ側の Canvas（DarkCanvas などは 100）より必ず手前に出す。
        GameObject root = CreateCanvasRoot("PauseMenu", 1000);

        try
        {
            RectTransform rootRect = (RectTransform)root.transform;

            // 画面の右上に出しておく、メニューを開くボタン。
            // stage1 の「次へ」の矢印（右上寄り）と重ならないよう、高さを抑えて角に寄せる。
            Button openButton = CreateButton("OpenButton", "メニュー", rootRect,
                new Vector2(1f, 1f), new Vector2(-2f, -2f), new Vector2(52f, 16f), font);

            // メニュー本体。全面に透明な板を敷き、後ろのパズルを触れないようにする。
            RectTransform panel = CreateRect("MenuPanel", rootRect);
            Stretch(panel, 0f);
            AddImage(panel, new Color(0f, 0f, 0f, 0f), true);

            RectTransform window = CreateRect("Window", panel);
            Place(window, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(132f, 118f));
            AddImage(window, Navy, true);

            RectTransform inner = CreateRect("Inner", window);
            Stretch(inner, 2f);
            AddImage(inner, Dark, false);

            RectTransform title = CreateRect("Title", inner);
            Place(title, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(120f, 16f));
            AddText(title, "メニュー", font, Cream);

            Vector2 buttonSize = new Vector2(112f, 18f);
            Vector2 top = new Vector2(0.5f, 1f);
            Button resumeButton = CreateButton("ResumeButton", "つづける", inner, top, new Vector2(0f, -24f), buttonSize, font);
            Button mapButton = CreateButton("MapButton", "マップにもどる", inner, top, new Vector2(0f, -46f), buttonSize, font);
            Button titleButton = CreateButton("TitleButton", "タイトルへ", inner, top, new Vector2(0f, -68f), buttonSize, font);
            Button fullscreenButton = CreateButton("FullscreenButton", "全画面", inner, top, new Vector2(0f, -90f), buttonSize, font);

            PauseMenu menu = root.AddComponent<PauseMenu>();
            SerializedObject serialized = new SerializedObject(menu);
            serialized.FindProperty("menuPanel").objectReferenceValue = panel.gameObject;
            serialized.FindProperty("openButton").objectReferenceValue = openButton;
            serialized.FindProperty("resumeButton").objectReferenceValue = resumeButton;
            serialized.FindProperty("mapButton").objectReferenceValue = mapButton;
            serialized.FindProperty("titleButton").objectReferenceValue = titleButton;
            serialized.FindProperty("fullscreenButton").objectReferenceValue = fullscreenButton;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return SavePrefab(root, PrefabPath);
        }
        finally
        {
            // シーンには残さない。
            Object.DestroyImmediate(root);
        }
    }

    private static GameObject BuildOrientationGuide(TMP_FontAsset font)
    {
        // メニューよりもさらに手前に出す。
        GameObject root = CreateCanvasRoot("OrientationGuide", 2000);

        try
        {
            // 全面を覆い、後ろのゲームを触れないようにする。
            RectTransform panel = CreateRect("GuidePanel", root.transform);
            Stretch(panel, 0f);
            AddImage(panel, Dark, true);

            RectTransform message = CreateRect("Message", panel);
            Stretch(message, 0f);
            AddText(message, "スマホを よこむきに\nしてください", font, Cream);

            OrientationGuide guide = root.AddComponent<OrientationGuide>();
            SerializedObject serialized = new SerializedObject(guide);
            serialized.FindProperty("guidePanel").objectReferenceValue = panel.gameObject;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return SavePrefab(root, GuidePrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 480×270 を基準にした、一番手前に出す Canvas を作る。
    private static GameObject CreateCanvasRoot(string name, int sortingOrder)
    {
        GameObject root = new GameObject(name, typeof(RectTransform));

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        canvas.pixelPerfect = true;

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(480f, 270f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        root.AddComponent<GraphicRaycaster>();
        return root;
    }

    private static GameObject SavePrefab(GameObject root, string path)
    {
        bool success;
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out success);

        if (!success)
        {
            Debug.LogError("PauseMenuBuilder: " + path + " を保存できませんでした。");
            return null;
        }

        return prefab;
    }

    private static TMP_FontAsset FindFont()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:TMP_FontAsset"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == FontName)
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        }

        Debug.LogWarning("PauseMenuBuilder: " + FontName + " が見つからないため、TextMesh Pro の標準フォントを使います。");
        return null;
    }

    private static Button CreateButton(string name, string label, RectTransform parent,
        Vector2 anchor, Vector2 position, Vector2 size, TMP_FontAsset font)
    {
        RectTransform rect = CreateRect(name, parent);
        Place(rect, anchor, anchor, position, size);

        // 色はボタンの切り替えで決めるので、Image 自体は白にしておく。
        Image image = AddImage(rect, Color.white, true);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        ColorBlock colors = button.colors;
        colors.normalColor = Cream;
        colors.highlightedColor = Yellow;
        colors.selectedColor = Yellow;
        colors.pressedColor = Cyan;
        colors.disabledColor = Navy;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0f;
        button.colors = colors;

        RectTransform text = CreateRect("Label", rect);
        Stretch(text, 0f);
        AddText(text, label, font, Dark);

        return button;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static Image AddImage(RectTransform rect, Color color, bool raycastTarget)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycastTarget;
        return image;
    }

    private static void AddText(RectTransform rect, string text, TMP_FontAsset font, Color color)
    {
        TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null)
            tmp.font = font;

        tmp.text = text;
        tmp.fontSize = FontSize;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.raycastTarget = false;
    }

    private static Color Hex(string hex)
    {
        Color color;
        ColorUtility.TryParseHtmlString(hex, out color);
        return color;
    }
}
