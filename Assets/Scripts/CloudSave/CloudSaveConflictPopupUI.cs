using System;
using TMPro;
using UnityEngine;

public class CloudSaveConflictPopupUI : MonoBehaviour
{
    private GameObject rootCanvasObj;
    private Action onChooseLocal;
    private Action onChooseCloud;

    public bool IsShowing => rootCanvasObj != null && rootCanvasObj.activeSelf;

    public void Show(
        string localSummary,
        string cloudSummary,
        string diffHighlights,
        Action chooseLocalCallback,
        Action chooseCloudCallback)
    {
        Close();

        onChooseLocal = chooseLocalCallback;
        onChooseCloud = chooseCloudCallback;

        TMP_FontAsset font = FindProjectFont();

        rootCanvasObj = new GameObject("CloudSaveConflictCanvas");
        DontDestroyOnLoad(rootCanvasObj);

        Canvas canvas = rootCanvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        UnityEngine.UI.CanvasScaler scaler = rootCanvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(800f, 600f);
        scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        rootCanvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        GameObject backdrop = CreatePanel("Backdrop", rootCanvasObj.transform, Vector2.zero, Vector2.one, new Color(0.04f, 0.05f, 0.08f, 0.84f), true);

        GameObject card = CreatePanel("PopupCard", backdrop.transform, new Vector2(0.06f, 0.12f), new Vector2(0.94f, 0.88f), new Color(0.14f, 0.16f, 0.21f, 0.98f), true);

        CreateText("Title", card.transform, new Vector2(0.05f, 0.87f), new Vector2(0.95f, 0.96f),
            "CLOUD SAVE DETECTED", font, 16, 26, FontStyles.Bold, new Color(1f, 0.86f, 0.40f, 1f), TextAlignmentOptions.Center);

        CreateText("Subtitle", card.transform, new Vector2(0.05f, 0.79f), new Vector2(0.95f, 0.87f),
            "Choose which save to keep. Your choice will be remembered.", font, 11, 16, FontStyles.Normal, new Color(0.84f, 0.87f, 0.92f, 1f), TextAlignmentOptions.Center);

        GameObject localBox = CreatePanel("LocalBox", card.transform, new Vector2(0.04f, 0.42f), new Vector2(0.485f, 0.77f), new Color(0.10f, 0.12f, 0.16f, 1f), false);
        CreateText("LocalHeader", localBox.transform, new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.96f),
            "LOCAL SAVE", font, 12, 18, FontStyles.Bold, new Color(0.55f, 0.85f, 1f, 1f), TextAlignmentOptions.Center);
        CreateText("LocalBody", localBox.transform, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.78f),
            localSummary, font, 10, 15, FontStyles.Normal, Color.white, TextAlignmentOptions.TopLeft);

        GameObject cloudBox = CreatePanel("CloudBox", card.transform, new Vector2(0.515f, 0.42f), new Vector2(0.96f, 0.77f), new Color(0.10f, 0.12f, 0.16f, 1f), false);
        CreateText("CloudHeader", cloudBox.transform, new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.96f),
            "CLOUD SAVE", font, 12, 18, FontStyles.Bold, new Color(0.55f, 0.95f, 0.65f, 1f), TextAlignmentOptions.Center);
        CreateText("CloudBody", cloudBox.transform, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.78f),
            cloudSummary, font, 10, 15, FontStyles.Normal, Color.white, TextAlignmentOptions.TopLeft);

        GameObject diffBox = CreatePanel("DiffBox", card.transform, new Vector2(0.04f, 0.18f), new Vector2(0.96f, 0.40f), new Color(0.20f, 0.18f, 0.11f, 0.95f), false);
        CreateText("DiffHeader", diffBox.transform, new Vector2(0.03f, 0.72f), new Vector2(0.97f, 0.96f),
            "DIFFERENCES", font, 11, 15, FontStyles.Bold, new Color(1f, 0.86f, 0.40f, 1f), TextAlignmentOptions.Left);
        CreateText("DiffBody", diffBox.transform, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.70f),
            diffHighlights, font, 10, 14, FontStyles.Normal, new Color(0.97f, 0.95f, 0.88f, 1f), TextAlignmentOptions.TopLeft);

        UnityEngine.UI.Button localBtn = CreateButton("KeepLocalButton", card.transform, new Vector2(0.04f, 0.04f), new Vector2(0.485f, 0.15f),
            "Keep Local", font, new Color(0.24f, 0.50f, 0.76f, 1f));
        localBtn.onClick.AddListener(() =>
        {
            Action cb = onChooseLocal;
            Close();
            cb?.Invoke();
        });

        UnityEngine.UI.Button cloudBtn = CreateButton("UseCloudButton", card.transform, new Vector2(0.515f, 0.04f), new Vector2(0.96f, 0.15f),
            "Use Cloud", font, new Color(0.22f, 0.62f, 0.36f, 1f));
        cloudBtn.onClick.AddListener(() =>
        {
            Action cb = onChooseCloud;
            Close();
            cb?.Invoke();
        });
    }

    public void Close()
    {
        if (rootCanvasObj != null)
        {
            Destroy(rootCanvasObj);
            rootCanvasObj = null;
        }
        onChooseLocal = null;
        onChooseCloud = null;
    }

    private void OnDestroy()
    {
        Close();
    }

    private static TMP_FontAsset FindProjectFont()
    {
        TMP_Text existing = FindFirstObjectByType<TMP_Text>();
        if (existing != null && existing.font != null)
        {
            return existing.font;
        }
        return TMP_Settings.defaultFontAsset;
    }

    private static GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color, bool raycastTarget)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        UnityEngine.UI.Image img = obj.GetComponent<UnityEngine.UI.Image>();
        img.color = color;
        img.raycastTarget = raycastTarget;
        return obj;
    }

    private static TextMeshProUGUI CreateText(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        string content,
        TMP_FontAsset font,
        float minSize,
        float maxSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions alignment)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = content;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = minSize;
        tmp.fontSizeMax = maxSize;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static UnityEngine.UI.Button CreateButton(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        string label,
        TMP_FontAsset font,
        Color bgColor)
    {
        GameObject obj = CreatePanel(name, parent, anchorMin, anchorMax, bgColor, true);
        UnityEngine.UI.Button btn = obj.AddComponent<UnityEngine.UI.Button>();
        btn.targetGraphic = obj.GetComponent<UnityEngine.UI.Image>();

        CreateText("Label", obj.transform, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f),
            label, font, 12, 20, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);

        return btn;
    }
}
