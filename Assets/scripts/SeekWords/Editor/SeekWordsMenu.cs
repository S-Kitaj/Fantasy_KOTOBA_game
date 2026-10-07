#if UNITY_EDITOR
using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace WordCreation.SeekWords.Editor
{
    public static class SeekWordsMenu
    {
        [MenuItem("Tools/Seek Words/Create Demo Panel")]
        public static void CreateDemoPanel()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            { Debug.LogWarning("Playを停止してから作成してください。"); return; }

            Canvas canvas = Selection.activeGameObject != null
                ? Selection.activeGameObject.GetComponentInParent<Canvas>() : null;
            if (canvas == null)
            {
                var canvasObject = new GameObject("SeekWordsCanvas", typeof(RectTransform), typeof(Canvas),
                    typeof(CanvasScaler), typeof(GraphicRaycaster));
                Undo.RegisterCreatedObjectUndo(canvasObject, "Create Seek Words Canvas");
                canvas = canvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasObject.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(480, 270);
                scaler.matchWidthOrHeight = 0.5f;
            }
            EnsureEventSystem();
            SeekWordsData data = CreateSampleData();

            RectTransform panel = NewRect("SeekWordsPanel", canvas.transform, new Vector2(196, 254), Vector2.zero);
            Undo.RegisterCreatedObjectUndo(panel.gameObject, "Create Seek Words Panel");
            panel.anchorMin = panel.anchorMax = new Vector2(1, 0.5f);
            panel.pivot = new Vector2(1, 0.5f);
            panel.anchoredPosition = new Vector2(-8, 0);
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.color = new Color(0.08f, 0.15f, 0.22f, 1);

            NewText("TitleText", panel, "シークワーズ", new Vector2(176, 14), new Vector2(0, 117), 10, Color.white);
            NewText("InstructionText", panel, "上下左右につなげて、離そう", new Vector2(176, 12), new Vector2(0, 102), 7.5f, Color.white);
            RectTransform board = NewRect("BoardGrid", panel, new Vector2(132, 132), new Vector2(0, 26));
            var grid = board.gameObject.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(4, 4, 4, 4);
            grid.spacing = new Vector2(4, 4);
            grid.cellSize = new Vector2(28, 28);
            grid.childAlignment = TextAnchor.MiddleCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;

            RectTransform templateRect = NewRect("CellTemplate", panel, new Vector2(28, 28), Vector2.zero);
            templateRect.gameObject.AddComponent<Image>();
            var cell = templateRect.gameObject.AddComponent<SeekWordsCell>();
            TMP_Text letter = NewText("LetterText", templateRect, "あ", new Vector2(28, 28), Vector2.zero, 14,
                new Color(0.08f, 0.15f, 0.22f, 1));
            letter.rectTransform.anchorMin = Vector2.zero;
            letter.rectTransform.anchorMax = Vector2.one;
            letter.rectTransform.offsetMin = Vector2.zero;
            letter.rectTransform.offsetMax = Vector2.zero;
            templateRect.gameObject.SetActive(false);

            TMP_Text selected = NewText("SelectedWordText", panel, "", new Vector2(176, 12), new Vector2(0, -48), 8, Color.white);
            TMP_Text clues = NewText("CluesText", panel, "", new Vector2(176, 42), new Vector2(0, -76), 6.5f, Color.white);
            clues.alignment = TextAlignmentOptions.TopLeft;
            TMP_Text feedback = NewText("FeedbackText", panel, "", new Vector2(176, 12), new Vector2(0, -104), 7, Color.white);
            Button undo = NewButton("UndoButton", panel, "戻す", new Vector2(-60, -119));
            Button reset = NewButton("ResetButton", panel, "最初から", new Vector2(0, -119));
            Button next = NewButton("ContinueButton", panel, "次へ", new Vector2(60, -119));

            var manager = panel.gameObject.AddComponent<SeekWordsManager>();
            manager.puzzle = data; manager.boardRoot = board; manager.grid = grid; manager.cellTemplate = cell;
            manager.selectedWordText = selected; manager.cluesText = clues; manager.feedbackText = feedback;
            manager.undoButton = undo; manager.resetButton = reset; manager.continueButton = next;
            next.gameObject.SetActive(false);
            UpgradePanel(manager);
            EditorUtility.SetDirty(manager);
            Selection.activeGameObject = panel.gameObject;
            EditorGUIUtility.PingObject(panel.gameObject);
            Debug.Log("SeekWordsPanelを作成しました。ManagerのFont Assetに日本語TMPフォントを設定し、Playしてください。", panel);
        }

        [MenuItem("Tools/Seek Words/Upgrade Selected Panel")]
        public static void UpgradeSelectedPanel()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            { Debug.LogWarning("Playを停止してから更新してください。"); return; }
            SeekWordsManager manager = Selection.activeGameObject != null
                ? Selection.activeGameObject.GetComponentInParent<SeekWordsManager>() : null;
            if (manager == null)
            { Debug.LogWarning("HierarchyのSeekWordsPanel、またはその子を選択してください。"); return; }
            if (EditorUtility.IsPersistent(manager))
            { Debug.LogWarning("シーン内のパネルか、Prefab編集画面のパネルを選択してください。"); return; }
            UpgradePanel(manager);
            Selection.activeGameObject = manager.gameObject;
            Debug.Log("ヒントボタン・イラスト欄・AudioSourceを設定しました。問題DataのHint IllustrationsとManagerの効果音を登録してください。", manager);
        }

        static void UpgradePanel(SeekWordsManager manager)
        {
            Undo.RecordObject(manager, "Upgrade Seek Words Panel");
            if (manager.hintView == null)
            {
                RectTransform source = manager.cluesText != null ? manager.cluesText.rectTransform : null;
                Transform parent = source != null ? source.parent : manager.transform;
                RectTransform rect = NewRect("HintIllustrations", parent, new Vector2(176, 42), new Vector2(0, -76));
                Undo.RegisterCreatedObjectUndo(rect.gameObject, "Create Illustration Hints");
                if (source != null)
                {
                    rect.anchorMin = source.anchorMin; rect.anchorMax = source.anchorMax;
                    rect.pivot = source.pivot; rect.sizeDelta = source.sizeDelta;
                    rect.anchoredPosition = source.anchoredPosition;
                    rect.localScale = source.localScale; rect.localRotation = source.localRotation;
                }
                var hintGrid = rect.gameObject.AddComponent<GridLayoutGroup>();
                hintGrid.cellSize = new Vector2(20, 20);
                hintGrid.spacing = new Vector2(2, 2);
                hintGrid.childAlignment = TextAnchor.UpperLeft;
                hintGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                hintGrid.constraintCount = Mathf.Max(1, Mathf.FloorToInt((rect.rect.width + 2) / 22));
                manager.hintView = rect.gameObject.AddComponent<SeekWordsHintView>();
            }
            if (manager.hintButton == null)
            {
                RectTransform source = manager.selectedWordText != null ? manager.selectedWordText.rectTransform : null;
                Transform parent = source != null ? source.parent : manager.transform;
                Vector2 position = new Vector2(76, -48);
                if (source != null)
                {
                    Vector3 center = parent.InverseTransformPoint(source.TransformPoint(source.rect.center));
                    position = new Vector2(center.x + source.rect.width * 0.5f - 12, center.y);
                    Undo.RecordObject(source, "Make Room for Hint Button");
                    source.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(20, source.rect.width - 30));
                    source.anchoredPosition += new Vector2(-15, 0);
                    if (PrefabUtility.IsPartOfPrefabInstance(source))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(source);
                }
                Button button = NewButton("HintButton", parent, "?", position);
                Undo.RegisterCreatedObjectUndo(button.gameObject, "Create Hint Button");
                ((RectTransform)button.transform).sizeDelta = new Vector2(24, 12);
                TMP_Text label = button.GetComponentInChildren<TMP_Text>();
                label.rectTransform.sizeDelta = new Vector2(24, 12);
                manager.hintButton = button;
            }
            manager.showTextClues = false;
            if (manager.cluesText != null)
            {
                Undo.RecordObject(manager.cluesText.gameObject, "Hide Text Clues");
                manager.cluesText.gameObject.SetActive(false);
                if (PrefabUtility.IsPartOfPrefabInstance(manager.cluesText.gameObject))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(manager.cluesText.gameObject);
            }
            if (manager.audioSource == null)
            {
                manager.audioSource = manager.GetComponent<AudioSource>();
                if (manager.audioSource == null)
                {
                    manager.audioSource = Undo.AddComponent<AudioSource>(manager.gameObject);
                    manager.audioSource.playOnAwake = false;
                    manager.audioSource.loop = false;
                    manager.audioSource.spatialBlend = 0;
                }
            }
            EditorUtility.SetDirty(manager);
            if (PrefabUtility.IsPartOfPrefabInstance(manager))
                PrefabUtility.RecordPrefabInstancePropertyModifications(manager);
            if (manager.gameObject.scene.IsValid()) EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        }

        static SeekWordsData CreateSampleData()
        {
            const string folder = "Assets/SeekWords/Generated";
            if (!AssetDatabase.IsValidFolder("Assets/SeekWords")) AssetDatabase.CreateFolder("Assets", "SeekWords");
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/SeekWords", "Generated");
            var data = ScriptableObject.CreateInstance<SeekWordsData>();
            string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/SeekWords_Demo.asset");
            AssetDatabase.CreateAsset(data, path);
            AssetDatabase.SaveAssets();
            return data;
        }

        static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            var system = new GameObject("EventSystem", typeof(EventSystem));
            Undo.RegisterCreatedObjectUndo(system, "Create Event System");
#if ENABLE_INPUT_SYSTEM
            system.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
#else
            system.AddComponent<StandaloneInputModule>();
#endif
        }

        static RectTransform NewRect(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var item = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)item.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size; rect.anchoredPosition = position;
            return rect;
        }

        static TMP_Text NewText(string name, Transform parent, string content, Vector2 size,
            Vector2 position, float fontSize, Color color)
        {
            RectTransform rect = NewRect(name, parent, size, position);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
            text.text = content; text.fontSize = fontSize; text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.enableAutoSizing = false;
#pragma warning disable 0618
            text.enableWordWrapping = false;
#pragma warning restore 0618
            return text;
        }

        static Button NewButton(string name, Transform parent, string label, Vector2 position)
        {
            RectTransform rect = NewRect(name, parent, new Vector2(54, 16), position);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = Color.white;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            NewText("Label", rect, label, new Vector2(54, 16), Vector2.zero, 7,
                new Color(0.08f, 0.15f, 0.22f, 1));
            return button;
        }

        [MenuItem("Tools/Seek Words/Run Rule Checks")]
        public static void RunRuleChecks()
        {
            int checks = 0;
            Action<bool, string> check = (condition, message) =>
            { if (!condition) throw new Exception("Seek Words: " + message); checks++; };
            var data = ScriptableObject.CreateInstance<SeekWordsData>();
            try
            {
                SeekWordsState state = data.CreateState();
                check(state.AreAdjacent(0, 1), "横への隣接");
                check(state.AreAdjacent(0, 4), "縦への隣接");
                check(!state.AreAdjacent(0, 5), "斜めの禁止");
                check(!state.AreAdjacent(3, 4), "行の端をまたぐ移動の禁止");
                check(!state.AreAdjacent(0, 2), "飛び越しの禁止");
                check(!state.AreAdjacent(-1, 0), "範囲外の禁止");
                check(state.Begin(0) && state.Extend(1) && state.Extend(5), "曲がる選択");
                check(state.Extend(1) && state.Selection.Count == 2, "1文字戻す");
                check(state.Extend(5) && state.Commit(out int first) && first == 0, "正しい単語を確定");
                check(state.IsUsed(0) && !state.Begin(0), "確定済みマスの再利用禁止");
                check(state.Begin(2) && !state.Extend(7), "斜めに選択できない");
                check(!state.Commit(out _) && state.FoundCount == 1 && state.Selection.Count == 0, "不正解で選択を解除");
                check(state.UndoLast(out int undone) && undone == 0 && !state.IsUsed(0), "確定の取り消しでマスを解放");

                int[][] paths = { new[] { 0, 1, 5 }, new[] { 2, 3, 7, 6 }, new[] { 4, 8, 9 },
                    new[] { 10, 11 }, new[] { 12, 13 }, new[] { 14, 15 } };
                for (int i = 0; i < paths.Length; i++)
                {
                    check(state.Begin(paths[i][0]), "例題の開始 " + i);
                    for (int j = 1; j < paths[i].Length; j++) check(state.Extend(paths[i][j]), "例題の経路 " + i);
                    check(state.Commit(out int answer) && answer == i, "例題の確定 " + i);
                }
                check(state.IsComplete && state.FoundCount == 6, "全単語でクリア");
                check(state.UndoLast(out _) && !state.IsComplete, "クリア後の取り消し");
                state.Reset();
                check(state.FoundCount == 0 && !state.IsUsed(0), "リセット");

                var loop = new SeekWordsState(new[] { "ab", "dc" }, new[] { "abcd" });
                check(loop.Begin(0) && loop.Extend(1) && loop.Extend(3) && loop.Extend(2) && !loop.Extend(0),
                    "同一経路内で同じマスを二度使えない");
                var shared = new SeekWordsState(new[] { "あいう" }, new[] { "あい", "いう" });
                check(shared.Begin(0) && shared.Extend(1) && shared.Commit(out _), "共有マス検証の準備");
                check(!shared.Begin(1), "別の単語との共有禁止");
                shared.UndoLast(out _);
                check(shared.Begin(1) && shared.Extend(2) && shared.Commit(out _), "取り消し後に別単語へ使える");
                bool invalidRows = false;
                try { new SeekWordsState(new[] { "あい", "う" }, new[] { "あい" }); }
                catch (ArgumentException) { invalidRows = true; }
                check(invalidRows, "行の長さが異なるデータを拒否");
                CheckUsedCellTraversal(check);
                Debug.Log("Seek Words: " + checks + " checks passed. UI操作はGameビューでも確認してください。");
            }
            finally { UnityEngine.Object.DestroyImmediate(data); }
        }

        static void CheckUsedCellTraversal(Action<bool, string> check)
        {
            // 先に「うえ」を確定すると、「あ→暗い2マス→い」で「あい」が作れる。
            var state = new SeekWordsState(new[] { "あうえい" }, new[] { "うえ", "あい" });
            check(state.Begin(1) && state.Extend(2) && state.Commit(out _), "通過用マスを確定");
            check(state.Begin(0) && state.Extend(1) && state.SelectedWord == "あ", "暗いマスを文字に含めない");
            check(state.Extend(2) && state.Extend(3) && state.SelectedWord == "あい", "連続した暗いマスを通過");
            check(state.Selection.Count == 2 && state.SelectionRoute.Count == 4, "文字と通過経路を区別");
            check(state.Extend(2) && state.SelectedWord == "あ", "通過経路の逆走で1文字戻す");
            check(state.Extend(0) && state.SelectedWord == "あ", "逆走で暗いマスだけを飛び越す");
            check(state.Extend(3) && state.Commit(out int answer) && answer == 1, "素早いドラッグで暗いマスを跨ぐ");
            check(state.FoundWords[1].Cells.Length == 2 && state.FoundWords[1].Route.Length == 4, "確定経路にも暗いマスを記録");
            state.UndoLast(out _);
            check(state.IsUsed(1) && state.IsUsed(2) && !state.IsUsed(0) && !state.IsUsed(3), "取り消しても通過した既存マスは確定を維持");
            check(state.Begin(0) && state.Extend(2) && state.SelectedWord == "あ", "暗いマスへ素早く移動しても文字を追加しない");
            var unused = new SeekWordsState(new[] { "あうえい" }, new[] { "あい" });
            check(unused.Begin(0) && !unused.Extend(3), "未使用マスの飛び越し禁止");

            var turn = new SeekWordsState(new[] { "あうx", "yえい" }, new[] { "うえ", "あい" });
            check(turn.Begin(1) && turn.Extend(4) && turn.Commit(out _), "曲がる通過の準備");
            check(turn.Begin(0) && !turn.Extend(4), "暗いマスへの斜め移動も禁止");
            check(turn.Extend(1) && turn.Extend(4) && turn.Extend(5) && turn.SelectedWord == "あい", "暗いマス上で曲がって通過できる");
            check(turn.Commit(out _) && turn.IsComplete, "曲がる通過経路の確定");

            var blocked = new SeekWordsState(new[] { "あうxえい" }, new[] { "う", "え", "あい" });
            check(blocked.Begin(1) && blocked.Commit(out _) && blocked.Begin(3) && blocked.Commit(out _), "一部だけ暗いマスの準備");
            check(blocked.Begin(0) && !blocked.Extend(4) && blocked.SelectionRoute.Count == 1, "間に未使用マスがあれば飛び越せない");

            var revisit = new SeekWordsState(new[] { "あうえい", "かさしき" }, new[] { "うえ", "あい" });
            check(revisit.Begin(1) && revisit.Extend(2) && revisit.Commit(out _), "再訪検証の準備");
            check(revisit.Begin(0) && revisit.Extend(4) && revisit.Extend(5) && revisit.Extend(6)
                && revisit.Extend(7) && revisit.Extend(3), "迂回して対岸へ進む");
            string before = revisit.SelectedWord;
            int routeCount = revisit.SelectionRoute.Count;
            check(!revisit.Extend(0) && revisit.SelectedWord == before && revisit.SelectionRoute.Count == routeCount,
                "不正な再訪は通過途中の変更も戻す");
        }
    }
}
#endif
