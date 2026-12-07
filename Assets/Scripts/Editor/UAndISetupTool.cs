using FishNet.Component.Transforming;
using FishNet.Object;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// One-time setup for the patient menu / results screen / multiplayer fixes update.
// Open PT-Game, then use the "U and I > Setup" menu. Every step can be undone with Ctrl+Z,
// and nothing is saved until you save the scene yourself.
// Safe to delete this file once you're happy with the result.
public static class UAndISetupTool
{
    const string Menu = "U and I/Setup/";
    const string InputAssetPath = "Assets/DefautlInputSystem.inputactions";
    const string PatientCanvasName = "PatientInteractionCanvas";
    const string ResultsCanvasName = "OperationResultsCanvas";

    [MenuItem(Menu + "Run all steps", false, 0)]
    static void RunAll()
    {
        RemoveDoorNetworkTransforms();
        UnnestMapNetworkObjects();
        BuildPatientInfoPanel();
        BuildResultsScreen();
        ApplyPatienceValues();
        AddObservePointer();
        Debug.Log("[U and I setup] Done. Check the new objects, then save the scene (Ctrl+S).");
    }

    // ─────────────────────── 1. Doors ───────────────────────

    [MenuItem(Menu + "1. Remove door NetworkTransforms", false, 20)]
    static void RemoveDoorNetworkTransforms()
    {
        int removed = 0;
        foreach (Door door in Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            removed += RemoveNetworkTransforms(door.gameObject);

            // the "Testdoor" parents have a NetworkTransform but no NetworkObject of their own
            Transform parent = door.transform.parent;
            if (parent && !parent.GetComponent<NetworkObject>()) removed += RemoveNetworkTransforms(parent.gameObject);
        }
        MarkSceneDirty();
        Debug.Log($"[U and I setup] Removed {removed} NetworkTransform(s) from doors in {SceneManager.GetActiveScene().name}.");
    }

    static int RemoveNetworkTransforms(GameObject go)
    {
        int n = 0;
        foreach (NetworkTransform nt in go.GetComponents<NetworkTransform>())
        {
            Undo.DestroyObjectImmediate(nt);
            n++;
        }
        return n;
    }

    // ─────────────────────── 1b. Nested map objects ───────────────────────

    // On clients, FishNet re-parents a NetworkObject that sits inside another NetworkObject directly onto
    // that outer object, skipping every plain transform in between. Doors, the operating table and the
    // switcher sit at (0,0,0) under offset parents inside MapManager, so on clients they all land at
    // MapManager's position: the center of the map. The host skips that step, so it looks fine there.
    // Removing their own NetworkObject makes their scripts part of MapManager's NetworkObject (the same way
    // the CleaningSections already work), so nothing gets re-parented and they stay where you placed them.
    [MenuItem(Menu + "1b. Un-nest doors, operating table and switcher", false, 20)]
    static void UnnestMapNetworkObjects()
    {
        int fixedCount = 0;
        foreach (NetworkObject nob in Object.FindObjectsByType<NetworkObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!nob || nob.gameObject.scene != SceneManager.GetActiveScene()) continue;
            bool isMapObject = nob.GetComponent<Door>() || nob.GetComponent<OperatingTable>() || nob.GetComponent<OperatingRoomSwitcher>();
            if (!isMapObject) continue;

            Transform parent = nob.transform.parent;
            if (!parent || !parent.GetComponentInParent<NetworkObject>(true)) continue; // not nested, nothing to fix

            string objectName = nob.name;
            Undo.DestroyObjectImmediate(nob);
            fixedCount++;
            Debug.Log($"[U and I setup] {objectName}: removed its own NetworkObject, it now uses its parent's.");
        }
        MarkSceneDirty();
        Debug.Log($"[U and I setup] Un-nested {fixedCount} map object(s). Save the scene so FishNet re-serializes it.");
    }

    // ─────────────────────── 2. Patient info panel ───────────────────────

    [MenuItem(Menu + "2. Build patient info panel", false, 21)]
    static void BuildPatientInfoPanel()
    {
        Canvas canvas = FindSceneCanvas(PatientCanvasName);
        if (!canvas)
        {
            Debug.LogError($"[U and I setup] No canvas named '{PatientCanvasName}...' in the open scene. Open PT-Game first.");
            return;
        }
        PatientInfoPanel existing = canvas.GetComponent<PatientInfoPanel>();
        if (existing)
        {
            RemovePatienceBar(existing);
            return;
        }

        // old menu: delete the interaction buttons, hide everything else that was on this canvas
        foreach (MonoBehaviour mb in canvas.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb && mb.GetType().Name == "PatientButton") Undo.DestroyObjectImmediate(mb.gameObject);
        }
        foreach (Transform child in canvas.transform)
        {
            Undo.RecordObject(child.gameObject, "Hide old patient menu");
            child.gameObject.SetActive(false);
        }

        // panel, bottom-left
        GameObject panel = UI("PatientInfo", canvas.transform, typeof(Image), typeof(VerticalLayoutGroup));
        Place(panel, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(20f, 20f), new Vector2(440f, 250f));
        SetImage(panel, new Color(0.08f, 0.08f, 0.1f, 0.85f));
        VerticalLayoutGroup v = panel.GetComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(16, 16, 14, 14);
        v.spacing = 10f;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        TextMeshProUGUI nameText = Text("Name", panel.transform, "Patient", 30f, TextAlignmentOptions.Left, FontStyles.Bold);
        Height(nameText.gameObject, 38f);

        // patience is flavor text only, no numbers or bar
        TextMeshProUGUI moodText = Text("Mood", panel.transform, "*seems calm*", 24f, TextAlignmentOptions.Left, FontStyles.Italic);
        Height(moodText.gameObject, 32f);

        GameObject researchRow = Row("ResearchRow", panel.transform);
        TextMeshProUGUI researchText = Text("ResearchText", researchRow.transform, "Research 0 / 5", 24f, TextAlignmentOptions.Left);
        Flexible(researchText.gameObject);
        Button notebookButton = MakeButton("NotebookButton", researchRow.transform, "Notebook", out _);

        GameObject followRow = Row("FollowRow", panel.transform);
        TextMeshProUGUI followStatus = Text("FollowStatus", followRow.transform, "In its room", 24f, TextAlignmentOptions.Left);
        Flexible(followStatus.gameObject);
        Button followButton = MakeButton("FollowButton", followRow.transform, "Follow", out TextMeshProUGUI followLabel);

        PatientInfoPanel info = Undo.AddComponent<PatientInfoPanel>(canvas.gameObject);
        info.canvas = canvas;
        info.nameText = nameText;
        info.moodText = moodText;
        info.researchText = researchText;
        info.notebookButton = notebookButton;
        info.followStatusText = followStatus;
        info.followButton = followButton;
        info.followButtonLabel = followLabel;
        EditorUtility.SetDirty(info);

        MarkSceneDirty();
        Debug.Log("[U and I setup] Built patient info panel. The old menu objects are hidden, not deleted, in case you want their art.");
    }

    // A panel built by the first version of this tool had a patience bar with numbers. Turn it into plain mood text.
    static void RemovePatienceBar(PatientInfoPanel info)
    {
        foreach (Transform t in info.GetComponentsInChildren<Transform>(true))
        {
            if (t && t.name == "PatienceFill") Undo.DestroyObjectImmediate(t.gameObject);
        }
        foreach (Transform t in info.GetComponentsInChildren<Transform>(true))
        {
            Image barImage = t && t.name == "PatienceBar" ? t.GetComponent<Image>() : null;
            if (barImage) Undo.DestroyObjectImmediate(barImage);
        }
        if (info.moodText)
        {
            Undo.RecordObject(info.moodText, "Patience to mood text");
            info.moodText.color = Color.white;
            info.moodText.fontSize = 24f;
            info.moodText.fontStyle = FontStyles.Italic;
            info.moodText.alignment = TextAlignmentOptions.Left;
            info.moodText.text = "*seems calm*";
        }
        MarkSceneDirty();
        Debug.Log("[U and I setup] Patient info panel already existed: removed the patience bar, patience now shows as mood text only.");
    }

    // ─────────────────────── 3. Results screen ───────────────────────

    [MenuItem(Menu + "3. Build operation results screen", false, 22)]
    static void BuildResultsScreen()
    {
        if (Object.FindFirstObjectByType<OperationResultsScreen>(FindObjectsInactive.Include))
        {
            Debug.LogWarning("[U and I setup] Results screen already exists, skipping.");
            return;
        }
        Canvas reference = FindSceneCanvas(PatientCanvasName); // copy its render settings so both draw the same way

        GameObject root = new GameObject(ResultsCanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(root, "Build results screen");
        root.layer = LayerMask.NameToLayer("UI");
        SceneManager.MoveGameObjectToScene(root, SceneManager.GetActiveScene());

        Canvas canvas = root.GetComponent<Canvas>();
        if (reference)
        {
            canvas.renderMode = reference.renderMode;
            canvas.worldCamera = reference.worldCamera;
            canvas.planeDistance = reference.planeDistance;
            canvas.sortingLayerID = reference.sortingLayerID;
        }
        canvas.sortingOrder = 200; // above the minigame canvases (102 / 103) and the minimap (100)

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject dim = UI("Dim", root.transform, typeof(Image));
        Stretch(dim, 0f);
        SetImage(dim, new Color(0f, 0f, 0f, 0.6f)).raycastTarget = true; // blocks clicks to the game

        GameObject panel = UI("Panel", root.transform, typeof(Image), typeof(VerticalLayoutGroup));
        Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 560f));
        SetImage(panel, new Color(0.1f, 0.1f, 0.12f, 0.97f), sliced: true);
        VerticalLayoutGroup v = panel.GetComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(30, 30, 24, 24);
        v.spacing = 8f;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        TextMeshProUGUI title = Text("Title", panel.transform, "Observe on Patient", 32f, TextAlignmentOptions.Center, FontStyles.Bold);
        Height(title.gameObject, 44f);
        TextMeshProUGUI roll = Text("RollText", panel.transform, "6", 120f, TextAlignmentOptions.Center, FontStyles.Bold);
        Height(roll.gameObject, 140f);
        TextMeshProUGUI grade = Text("Grade", panel.transform, "Flawless", 34f, TextAlignmentOptions.Center, FontStyles.Italic);
        Height(grade.gameObject, 44f);
        TextMeshProUGUI details = Text("Details", panel.transform, "...", 26f, TextAlignmentOptions.Top);
        details.richText = true;
        Height(details.gameObject, 170f);
        Button close = MakeButton("CloseButton", panel.transform, "Continue", out _);
        Height(close.gameObject, 60f);

        OperationResultsScreen screen = Undo.AddComponent<OperationResultsScreen>(root);
        screen.canvas = canvas;
        screen.inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputAssetPath);
        screen.titleText = title;
        screen.rollText = roll;
        screen.gradeText = grade;
        screen.detailsText = details;
        screen.closeButton = close;
        EditorUtility.SetDirty(screen);

        if (!screen.inputAsset) Debug.LogError($"[U and I setup] Couldn't find {InputAssetPath}. Drag your input asset into OperationResultsScreen.inputAsset by hand.");
        if (!reference) Debug.LogWarning("[U and I setup] Didn't find the patient canvas to copy render settings from. Check the results canvas's Render Mode and camera.");

        MarkSceneDirty();
        Debug.Log("[U and I setup] Built operation results screen. Add 6 die sprites to 'Roll Die' later if you want art.");
    }

    // ─────────────────────── 4. Patience values on prefabs ───────────────────────

    [MenuItem(Menu + "4. Apply patience mood lines to patient prefabs", false, 23)]
    static void ApplyPatienceValues()
    {
        SetPatience("Assets/Prefabs/Patients/PatientZero/PatientZero.prefab", "*sitting quietly*",
            "*taps foot*", "*pacing*", "*about to snap*");
        SetPatience("Assets/Prefabs/Patients/PatientBoo/PatientBoo.prefab", "*perfectly still*",
            "*shivering*", "*peeking under the blindfold*", "*blindfold slipping*");
        SetPatience("Assets/Prefabs/Patients/PatientShy/PatientShy.prefab", "*keeping to itself*",
            "*shuffles away*", "*too many people*", "*hiding its face*");
        SetPatience("Assets/Prefabs/Patients/PatientSpam/PatientSpam.prefab", "*0 notifications*",
            "*1 new notification*", "*99+ notifications*", "*CLICK HERE*");
        AssetDatabase.SaveAssets();
    }

    static void SetPatience(string path, string calmLine, params string[] lines)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        if (!root)
        {
            Debug.LogError($"[U and I setup] Couldn't open {path}");
            return;
        }
        Patient patient = root.GetComponent<Patient>();
        if (patient)
        {
            patient.warningThresholds = new[] { 0.5f, 0.25f, 0.1f };
            patient.warningLines = lines;
            patient.calmLine = calmLine;
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Debug.Log($"[U and I setup] {patient.GetType().Name}: patience warning lines set.");
        }
        else
        {
            Debug.LogError($"[U and I setup] No Patient component on the root of {path}");
        }
        PrefabUtility.UnloadPrefabContents(root);
    }

    // ─────────────────────── 5. Observe target pointer ───────────────────────

    const string MinigamePrefabPath = "Assets/Prefabs/Minigames/Minigame Canvas.prefab";

    // Adds the triangle that points at the observe target, using Unity's built-in dropdown arrow (a down-pointing triangle).
    // Edits the Minigame Canvas prefab, so PT-Game's instance of it picks it up. Prefab edits can't be undone with Ctrl+Z:
    // to remove it, delete TargetPointer from the prefab.
    [MenuItem(Menu + "5. Add observe target pointer", false, 24)]
    static void AddObservePointer()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(MinigamePrefabPath);
        if (!root)
        {
            Debug.LogError($"[U and I setup] Couldn't open {MinigamePrefabPath}");
            return;
        }

        try
        {
            ObserveMinigame observe = root.GetComponentInChildren<ObserveMinigame>(true);
            if (!observe)
            {
                Debug.LogError("[U and I setup] No ObserveMinigame in the Minigame Canvas prefab.");
                return;
            }
            if (observe.targetPointer)
            {
                Debug.LogWarning("[U and I setup] Observe already has a target pointer, skipping.");
                return;
            }

            GameObject go = new GameObject("TargetPointer", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = observe.gameObject.layer;
            go.transform.SetParent(observe.transform, false);
            go.transform.SetAsLastSibling(); // after HidingLayer, so it draws on top of the darkness

            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(44f, 44f);

            Image img = go.GetComponent<Image>();
            img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd");
            img.color = new Color(1f, 0.85f, 0.3f); // same yellow as the meter when a target is lit
            img.preserveAspect = true;
            img.raycastTarget = false;

            go.SetActive(false); // the minigame shows it when no target is in the spotlight

            observe.targetPointer = rt;
            observe.pointerArtAngle = -90f; // the dropdown arrow points down
            observe.pointerPadding = 25f;

            PrefabUtility.SaveAsPrefabAsset(root, MinigamePrefabPath);
            Debug.Log("[U and I setup] Added TargetPointer to the Observe minigame in the Minigame Canvas prefab.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ─────────────────────── UI helpers ───────────────────────

    static Canvas FindSceneCanvas(string namePrefix)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (c.gameObject.scene == scene && c.name.StartsWith(namePrefix)) return c;
        }
        return null;
    }

    static GameObject UI(string name, Transform parent, params System.Type[] components)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "U and I setup");
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        foreach (System.Type t in components) go.AddComponent(t);
        return go;
    }

    static void Place(GameObject go, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static void Stretch(GameObject go, float inset)
    {
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    static Image SetImage(GameObject go, Color color, bool sliced = false)
    {
        Image img = go.GetComponent<Image>();
        img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static TextMeshProUGUI Text(string name, Transform parent, string text, float size, TextAlignmentOptions align, FontStyles style = FontStyles.Normal)
    {
        GameObject go = UI(name, parent);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.fontStyle = style;
        t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }

    static GameObject Row(string name, Transform parent)
    {
        GameObject row = UI(name, parent, typeof(HorizontalLayoutGroup));
        HorizontalLayoutGroup h = row.GetComponent<HorizontalLayoutGroup>();
        h.spacing = 10f;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = true;
        Height(row, 48f);
        return row;
    }

    static Button MakeButton(string name, Transform parent, string label, out TextMeshProUGUI labelText)
    {
        GameObject go = UI(name, parent, typeof(Image), typeof(Button));
        Image img = SetImage(go, new Color(0.85f, 0.85f, 0.85f, 1f), sliced: true);
        img.raycastTarget = true;
        go.GetComponent<Button>().targetGraphic = img;
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredWidth = 150f;
        le.minWidth = 150f;

        labelText = Text("Label", go.transform, label, 22f, TextAlignmentOptions.Center, FontStyles.Bold);
        labelText.color = new Color(0.1f, 0.1f, 0.1f, 1f);
        Stretch(labelText.gameObject, 4f);
        return go.GetComponent<Button>();
    }

    static void Height(GameObject go, float h)
    {
        LayoutElement le = go.GetComponent<LayoutElement>();
        if (!le) le = go.AddComponent<LayoutElement>(); // not ??, Unity's fake null in the editor breaks it
        le.preferredHeight = h;
        le.minHeight = h;
    }

    static void Flexible(GameObject go)
    {
        LayoutElement le = go.GetComponent<LayoutElement>();
        if (!le) le = go.AddComponent<LayoutElement>(); // not ??, Unity's fake null in the editor breaks it
        le.flexibleWidth = 1f;
    }

    static void MarkSceneDirty()
    {
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
