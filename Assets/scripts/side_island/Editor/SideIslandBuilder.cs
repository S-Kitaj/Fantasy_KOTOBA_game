using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WordCreation.SeekWords;

// 分岐ステージ「海の向こうの島」（side_island）を、stage3_town の作りをそのまま使って組み立てる。
//   Tools > 島ステージ > 1. シーンを組み立てる … stage3_town を複製し、絵・盤面・演出の配線を島用に差し替える
//   Tools > 島ステージ > 2. マップにつなぐ     … 開いている Map に、stage2 の下へつながるマスを追加する
// stage3_town 自体は変更しない。何度でも作り直せる。
public static class SideIslandBuilder
{
    private const string SourceScene = "Assets/Scenes/stage3_town.unity";
    private const string TargetScene = "Assets/Scenes/side_island.unity";
    private const string SceneName = "side_island";
    private const string ArtRoot = "Assets/art/side_island";
    private const string DataRoot = "Assets/PuzzleData/side_island";
    private const int NodeId = 101;
    // ステージ開始時に出るステージ名。stage3 からの複製では「STAGE 3」になっているので書き換える。
    private const string StageTitle = "ISLAND";

    // stage3 の場面ごとの画像グループと、島での名前・画像フォルダ・ファイル名の頭。
    private static readonly string[] OldGroups = { "3-1images", "3-2images", "3-3images" };
    private static readonly string[] NewGroups = { "island-1images", "island-2images", "island-3images" };
    private static readonly string[] Areas = { "island-1", "island-2", "island-3" };
    private static readonly string[] Prefixes = { "island1", "island2", "island3" };

    // 場面ごとに重ねる絵（奥から手前の順）。土台（-0）は back に入れる。
    private static readonly string[][] LayerOrder =
    {
        new[] { "yoake", "yogiri", "shiokaze", "suiheisen", "kujira", "iruka", "kobune" },
        new[] { "aozora", "enkei", "irie", "sango", "ashiato", "nagaregi", "yashi", "yadokari" },
        new[] { "enkei", "mitsurin", "doukutsu", "iseki", "kemonomichi", "hokora", "sekizou" },
    };

    // 動く絵（stage2 の流れ星と同じく SeekWordsSpriteAnimator でコマを切り替える）。
    // コマは {場面}/anim/{頭}-{名前}-{番号}.png。0番は止まっている時の絵と同じ。
    private static readonly string[] AnimLayers =
        { "island1-shiokaze", "island1-suiheisen", "island1-kujira", "island1-iruka",
          "island2-irie", "island2-yashi", "island2-yadokari", "island3-kemonomichi", "island3-hokora" };
    private static readonly int[] AnimFrames = { 4, 3, 4, 4, 3, 4, 4, 3, 4 };
    private static readonly float[] AnimIntervals = { 0.25f, 0.4f, 0.35f, 0.3f, 0.45f, 0.35f, 0.25f, 0.4f, 0.3f };

    // 盤面の順（stage3 と同じく、場面ごとに2枚）。
    private static readonly string[] Puzzles = { "island-1", "island-1 2", "island-2", "island-2 2", "island-3", "island-3 2" };

    // 言葉と、見つけた時に出す絵。
    private static readonly string[,] WordLayers =
    {
        { "こぶね", "island1-kobune" }, { "しおかぜ", "island1-shiokaze" }, { "すいへいせん", "island1-suiheisen" },
        { "よぎり", "island1-yogiri" }, { "くじら", "island1-kujira" }, { "いるか", "island1-iruka" }, { "よあけ", "island1-yoake" },
        { "いりえ", "island2-irie" }, { "さんごしょう", "island2-sango" }, { "やしのき", "island2-yashi" },
        { "あしあと", "island2-ashiato" }, { "あおぞら", "island2-aozora" }, { "やどかり", "island2-yadokari" },
        { "ながれぎ", "island2-nagaregi" },
        { "けものみち", "island3-kemonomichi" }, { "みつりん", "island3-mitsurin" }, { "どうくつ", "island3-doukutsu" },
        { "いせき", "island3-iseki" }, { "せきぞう", "island3-sekizou" }, { "ほこら", "island3-hokora" },
    };

    [MenuItem("Tools/島ステージ/1. シーンを組み立てる")]
    private static void BuildScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("島ステージ", "Play を止めてから実行してください。", "OK");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SourceScene) == null)
        {
            EditorUtility.DisplayDialog("島ステージ", SourceScene + " が見つかりません。", "OK");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TargetScene) != null &&
            !EditorUtility.DisplayDialog("島ステージ",
                "side_island.unity はすでにあります。stage3_town から作り直しますか？\nside_island で手直しした内容は消えます。",
                "作り直す", "やめる"))
            return;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        // 必要な絵と盤面が全部そろっているかを、シーンに触る前に確かめる。
        List<string> missing = new List<string>();
        for (int i = 0; i < Areas.Length; i++)
        {
            if (LoadSprite(i, "0") == null) missing.Add(SpritePath(i, "0"));
            foreach (string layer in LayerOrder[i])
                if (LoadSprite(i, layer) == null) missing.Add(SpritePath(i, layer));
        }
        foreach (string puzzle in Puzzles)
            if (AssetDatabase.LoadAssetAtPath<SeekWordsData>(DataRoot + "/" + puzzle + ".asset") == null)
                missing.Add(DataRoot + "/" + puzzle + ".asset");
        for (int a = 0; a < AnimLayers.Length; a++)
            for (int k = 0; k < AnimFrames[a]; k++)
                if (AssetDatabase.LoadAssetAtPath<Sprite>(AnimPath(AnimLayers[a], k)) == null)
                    missing.Add(AnimPath(AnimLayers[a], k));

        if (missing.Count > 0)
        {
            Debug.LogError("SideIslandBuilder: 次のファイルが見つかりません。\n" + string.Join("\n", missing));
            EditorUtility.DisplayDialog("島ステージ", "必要な絵か盤面が足りません。Console を確認してください。", "OK");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TargetScene) != null)
            AssetDatabase.DeleteAsset(TargetScene);

        if (!AssetDatabase.CopyAsset(SourceScene, TargetScene))
        {
            Debug.LogError("SideIslandBuilder: stage3_town を複製できませんでした。");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);

        // 1) 場面ごとの絵を差し替える。
        GameObject[] groups = new GameObject[Areas.Length];
        Dictionary<string, SeekWordsRevealEffect> effects = new Dictionary<string, SeekWordsRevealEffect>();
        Dictionary<string, SeekWordsSpriteAnimator> animators = new Dictionary<string, SeekWordsSpriteAnimator>();

        for (int i = 0; i < Areas.Length; i++)
        {
            GameObject group = FindRoot(scene, OldGroups[i]);
            if (group == null)
            {
                Debug.LogError("SideIslandBuilder: " + OldGroups[i] + " が見つかりません。stage3_town の作りが変わっていないか確認してください。");
                return;
            }

            group.name = NewGroups[i];
            groups[i] = group;

            Transform back = group.transform.Find("back");
            Image backImage = back != null ? back.GetComponent<Image>() : null;
            if (backImage == null)
            {
                Debug.LogError("SideIslandBuilder: " + NewGroups[i] + " の back が見つかりません。");
                return;
            }
            backImage.sprite = LoadSprite(i, "0");

            // 元の言葉の絵（SeekWordsRevealEffect の付いた子）を集め、1つをひな形にして島の絵を作る。
            List<GameObject> oldLayers = new List<GameObject>();
            foreach (Transform child in group.transform)
                if (child.GetComponent<SeekWordsRevealEffect>() != null) oldLayers.Add(child.gameObject);

            if (oldLayers.Count == 0)
            {
                Debug.LogError("SideIslandBuilder: " + NewGroups[i] + " に絵のひな形がありません。");
                return;
            }

            GameObject template = oldLayers[0];
            Transform buttons = group.transform.Find("buttons");
            int insertAt = buttons != null ? buttons.GetSiblingIndex() : group.transform.childCount;

            foreach (string layer in LayerOrder[i])
            {
                GameObject go = Object.Instantiate(template, group.transform);
                go.name = layer;
                go.SetActive(true);
                go.GetComponent<Image>().sprite = LoadSprite(i, layer);
                go.transform.SetSiblingIndex(insertAt++);

                string key = Prefixes[i] + "-" + layer;
                effects[key] = go.GetComponent<SeekWordsRevealEffect>();

                int a = System.Array.IndexOf(AnimLayers, key);
                if (a >= 0)
                {
                    SeekWordsSpriteAnimator animator = go.GetComponent<SeekWordsSpriteAnimator>();
                    if (animator == null) animator = go.AddComponent<SeekWordsSpriteAnimator>();
                    animator.targetImage = go.GetComponent<Image>();
                    animator.frames = new Sprite[AnimFrames[a]];
                    for (int k = 0; k < AnimFrames[a]; k++)
                        animator.frames[k] = AssetDatabase.LoadAssetAtPath<Sprite>(AnimPath(key, k));
                    animator.frameInterval = AnimIntervals[a];
                    animator.loop = true;
                    animators[key] = animator;
                }
            }

            foreach (GameObject old in oldLayers)
                Object.DestroyImmediate(old);
        }

        // 2) 盤面・言葉の演出・場面の切り替えを差し替える。
        SeekWordsStageSequence sequence = Object.FindFirstObjectByType<SeekWordsStageSequence>(FindObjectsInactive.Include);
        SeekWordsManager manager = sequence != null ? sequence.manager : null;
        if (sequence == null || manager == null)
        {
            Debug.LogError("SideIslandBuilder: SeekWordsStageSequence か SeekWordsManager が見つかりません。");
            return;
        }

        SeekWordsData[] puzzles = new SeekWordsData[Puzzles.Length];
        for (int i = 0; i < Puzzles.Length; i++)
            puzzles[i] = AssetDatabase.LoadAssetAtPath<SeekWordsData>(DataRoot + "/" + Puzzles[i] + ".asset");
        sequence.puzzles = puzzles;

        if (sequence.onPuzzleAdvanced == null || sequence.onPuzzleAdvanced.Length != puzzles.Length)
        {
            Debug.LogError("SideIslandBuilder: On Puzzle Advanced の要素数が盤面の数と違います。stage3_town の作りを確認してください。");
            return;
        }

        // 場面①→② は2枚目のあと、②→③ は4枚目のあと（stage3 と同じ）。
        sequence.onPuzzleAdvanced[1] = AreaChange(groups[0], groups[1], effects["island2-enkei"]);
        sequence.onPuzzleAdvanced[3] = AreaChange(groups[1], groups[2], effects["island3-enkei"]);

        List<SeekWordsWordEffect> wordEffects = new List<SeekWordsWordEffect>();
        List<string> wordProblems = new List<string>();
        HashSet<string> answers = new HashSet<string>();
        foreach (SeekWordsData data in puzzles)
            foreach (SeekWordsWord word in data.words)
                answers.Add(word.answer);

        for (int i = 0; i < WordLayers.GetLength(0); i++)
        {
            string answer = WordLayers[i, 0];
            SeekWordsRevealEffect effect;
            if (!effects.TryGetValue(WordLayers[i, 1], out effect))
            {
                wordProblems.Add(answer + "：絵 " + WordLayers[i, 1] + " がありません");
                continue;
            }
            if (!answers.Remove(answer))
                wordProblems.Add(answer + "：盤面の答えにありません");

            // stage2 の流れ星と同じ順：見つけたら「出す→動かす」、戻したら「止める→消す」。
            SeekWordsWordEffect wordEffect = new SeekWordsWordEffect { answer = answer };
            SeekWordsSpriteAnimator animator;
            animators.TryGetValue(WordLayers[i, 1], out animator);
            UnityEventTools.AddPersistentListener(wordEffect.onFound, new UnityAction(effect.Reveal));
            if (animator != null)
            {
                UnityEventTools.AddPersistentListener(wordEffect.onFound, new UnityAction(animator.PlayAnimation));
                UnityEventTools.AddPersistentListener(wordEffect.onUndone, new UnityAction(animator.StopAnimation));
            }
            UnityEventTools.AddPersistentListener(wordEffect.onUndone, new UnityAction(effect.HideImmediately));
            wordEffects.Add(wordEffect);
        }
        foreach (string answer in answers)
            wordProblems.Add(answer + "：見つけた時に出す絵が決まっていません");

        manager.wordEffects = wordEffects.ToArray();

        PrefabUtility.RecordPrefabInstancePropertyModifications(sequence);
        PrefabUtility.RecordPrefabInstancePropertyModifications(manager);
        EditorUtility.SetDirty(sequence);
        EditorUtility.SetDirty(manager);

        // 3) ステージ名の表示（StageMei の文字と、StageTitleIntro の設定）を島用にする。
        int titles = 0;
        foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (text.gameObject.scene != scene || string.IsNullOrEmpty(text.text) ||
                !System.Text.RegularExpressions.Regex.IsMatch(text.text, @"^STAGE \d+$")) continue;
            text.text = StageTitle;
            PrefabUtility.RecordPrefabInstancePropertyModifications(text);
            EditorUtility.SetDirty(text);
            titles++;
        }
        foreach (StageTitleIntro intro in Object.FindObjectsByType<StageTitleIntro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedObject serializedIntro = new SerializedObject(intro);
            serializedIntro.FindProperty("stageTitle").stringValue = StageTitle;
            serializedIntro.ApplyModifiedPropertiesWithoutUndo();
            titles++;
        }
        if (titles == 0)
            wordProblems.Add("ステージ名の表示が見つからないため、STAGE 3 のままの可能性があります");

        // 4) クリアの記録をマス番号 101 にする。
        StageClearRecorder recorder = Object.FindFirstObjectByType<StageClearRecorder>(FindObjectsInactive.Include);
        if (recorder != null)
        {
            SerializedObject serialized = new SerializedObject(recorder);
            serialized.FindProperty("nodeId").intValue = NodeId;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            wordProblems.Add("StageClearRecorder が見つからないため、クリアが記録されません");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        if (wordProblems.Count > 0)
            Debug.LogError("SideIslandBuilder: 次の点を確認してください。\n" + string.Join("\n", wordProblems));

        Debug.Log("SideIslandBuilder: " + TargetScene + " を作りました。盤面 " + puzzles.Length + " 枚、言葉の演出 " +
                  wordEffects.Count + " 個、絵 " + effects.Count + " 枚（うち動く絵 " + animators.Count +
                  " 枚）。Build Profiles の Scene List に side_island を追加してください。");
    }

    [MenuItem("Tools/島ステージ/2. マップにつなぐ")]
    private static void ConnectMap()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("島ステージ", "Play を止めてから実行してください。", "OK");
            return;
        }

        MapNode[] nodes = Object.FindObjectsByType<MapNode>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (nodes.Length == 0)
        {
            EditorUtility.DisplayDialog("島ステージ", "Map シーンを開いてから実行してください。", "OK");
            return;
        }

        MapNode stage2 = null;
        foreach (MapNode node in nodes)
        {
            if (node.stageSceneName == SceneName)
            {
                EditorUtility.DisplayDialog("島ステージ", "このマップにはすでに島のマスがあります。", "OK");
                return;
            }
            if (node.stageSceneName == "stage2_sea") stage2 = node;
        }

        if (stage2 == null)
        {
            EditorUtility.DisplayDialog("島ステージ", "stage2_sea のマスが見つかりません。", "OK");
            return;
        }

        if (stage2.down != null)
        {
            EditorUtility.DisplayDialog("島ステージ", "stage2 の下にはすでに別のマスがつながっています。", "OK");
            return;
        }

        // stage2 のマスを複製すると、霧（LockedCover）や見た目の設定もそのまま付いてくる。
        GameObject clone = Object.Instantiate(stage2.gameObject, stage2.transform.parent);
        Undo.RegisterCreatedObjectUndo(clone, "島ステージをマップにつなぐ");
        clone.name = SceneName;
        clone.transform.SetSiblingIndex(stage2.transform.GetSiblingIndex() + 1);

        RectTransform stage2Rect = (RectTransform)stage2.transform;
        ((RectTransform)clone.transform).anchoredPosition = stage2Rect.anchoredPosition + new Vector2(0f, -40f);

        MapNode island = clone.GetComponent<MapNode>();
        island.nodeId = NodeId;
        island.stageSceneName = SceneName;
        island.stageDisplayName = "side: island";
        island.requiredNodes = new[] { stage2 };
        island.up = stage2;
        island.down = null;
        island.left = null;
        island.right = null;

        Undo.RecordObject(stage2, "島ステージをマップにつなぐ");
        stage2.down = island;

        EditorUtility.SetDirty(island);
        EditorUtility.SetDirty(stage2);
        EditorSceneManager.MarkSceneDirty(stage2.gameObject.scene);
        Selection.activeGameObject = clone;
        Debug.Log("SideIslandBuilder: Map に side_island のマス（nodeId " + NodeId + "）を追加し、stage2 の下につなぎました。位置を調整して Ctrl+S で保存してください。");
    }

    // 場面の切り替え：次の場面の背景を出し、遠景を浮かび上がらせ、前の場面を消す（stage3 と同じ流れ）。
    private static UnityEvent AreaChange(GameObject from, GameObject to, SeekWordsRevealEffect distant)
    {
        UnityEvent change = new UnityEvent();
        GameObject toBack = to.transform.Find("back").gameObject;
        UnityEventTools.AddBoolPersistentListener(change, new UnityAction<bool>(toBack.SetActive), true);
        UnityEventTools.AddPersistentListener(change, new UnityAction(distant.Reveal));
        UnityEventTools.AddBoolPersistentListener(change, new UnityAction<bool>(from.SetActive), false);
        return change;
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == name) return root;
        return null;
    }

    private static string SpritePath(int area, string layer)
    {
        return ArtRoot + "/" + Areas[area] + "/" + Prefixes[area] + "-" + layer + ".png";
    }

    // key は "island1-shiokaze" の形。
    private static string AnimPath(string key, int frame)
    {
        string area = "island-" + key.Substring("island".Length, 1);
        return ArtRoot + "/" + area + "/anim/" + key + "-" + frame + ".png";
    }

    private static Sprite LoadSprite(int area, string layer)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath(area, layer));
    }
}
