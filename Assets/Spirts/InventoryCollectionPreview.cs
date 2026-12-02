using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared collection-picture viewer and hover hint for one inventory canvas.</summary>
[DisallowMultipleComponent]
public class InventoryCollectionPreview : MonoBehaviour
{
    private RectTransform canvasRect;
    private Canvas rootCanvas;
    private TMP_FontAsset font;
    private GameObject modal;
    private RectTransform hint;
    private TextMeshProUGUI hintText;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI captionText;
    private Image photoImage;
    private ScrollRect captionScroll;
    private InventoryItemClickDetail previewOwner;
    private InventoryItemClickDetail hintOwner;
    private bool initialized;

    public static InventoryCollectionPreview GetOrCreate(InventoryItemClickDetail source)
    {
        if (source == null) return null;
        Canvas parentCanvas = source.GetComponentInParent<Canvas>();
        if (parentCanvas == null) return null;
        Canvas canvas = parentCanvas.rootCanvas;
        InventoryCollectionPreview viewer = canvas.GetComponentInChildren<InventoryCollectionPreview>(true);
        if (viewer == null)
        {
            RectTransform host = CreateRect("CollectionPictureViewer", canvas.transform,
                Vector2.zero, Vector2.one);
            viewer = host.gameObject.AddComponent<InventoryCollectionPreview>();
        }

        viewer.Initialize(canvas, source);
        return viewer;
    }

    public void Show(InventoryItemClickDetail owner, ItemData item)
    {
        if (!initialized || owner == null || item == null) return;
        Sprite photo = item.itemPhoto != null ? item.itemPhoto : item.itemIcon;
        if (photo == null) return;

        HideHint();
        previewOwner = owner;
        titleText.text = item.itemName ?? "";
        captionText.text = GetCaption(item);
        photoImage.sprite = photo;
        transform.SetAsLastSibling();
        modal.SetActive(true);
        Canvas.ForceUpdateCanvases();
        captionScroll.StopMovement();
        captionScroll.verticalNormalizedPosition = 1f;
    }

    public void Hide()
    {
        previewOwner = null;
        if (modal != null) modal.SetActive(false);
        if (photoImage != null) photoImage.sprite = null;
    }

    public void ShowHint(InventoryItemClickDetail owner, string message, Vector2 screenPosition)
    {
        if (!initialized || owner == null || modal.activeSelf) return;
        hintOwner = owner;
        hintText.text = message;
        hint.gameObject.SetActive(true);
        transform.SetAsLastSibling();
        PositionHint(screenPosition);
    }

    public void HideHintFor(InventoryItemClickDetail owner)
    {
        if (hintOwner == owner) HideHint();
    }

    public void HideFor(InventoryItemClickDetail owner)
    {
        HideHintFor(owner);
        if (previewOwner == owner) Hide();
    }

    // Prefer the dedicated picture caption, while preserving existing CG descriptions.
    public static string GetCaption(ItemData item)
    {
        if (item == null) return "";
        if (!string.IsNullOrWhiteSpace(item.itemInfo)) return item.itemInfo;
        if (!string.IsNullOrWhiteSpace(item.useDescription)) return item.useDescription;
        return item.description ?? "";
    }

    private void LateUpdate()
    {
        if (!initialized) return;
        if (modal.activeSelf && (previewOwner == null || !previewOwner.isActiveAndEnabled)) Hide();
        if (hint.gameObject.activeSelf)
        {
            if (hintOwner == null || !hintOwner.isActiveAndEnabled) HideHint();
            else PositionHint(Input.mousePosition);
        }
    }

    private void OnDisable()
    {
        Hide();
        HideHint();
    }

    private void HideHint()
    {
        hintOwner = null;
        if (hint != null) hint.gameObject.SetActive(false);
    }

    private void PositionHint(Vector2 screenPosition)
    {
        Camera camera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : rootCanvas.worldCamera;
        Vector2 localPosition;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, screenPosition, camera, out localPosition)) return;

        Rect bounds = canvasRect.rect;
        float left = bounds.xMin + 8f;
        float top = bounds.yMin + hint.rect.height + 8f;
        localPosition += new Vector2(18f, -18f);
        localPosition.x = Mathf.Clamp(localPosition.x, left,
            Mathf.Max(left, bounds.xMax - hint.rect.width - 8f));
        localPosition.y = Mathf.Clamp(localPosition.y, top,
            Mathf.Max(top, bounds.yMax - 8f));
        hint.anchoredPosition = localPosition;
    }

    private void Initialize(Canvas canvas, InventoryItemClickDetail source)
    {
        if (initialized) return;
        rootCanvas = canvas;
        canvasRect = (RectTransform)transform;
        font = Resources.Load<TMP_FontAsset>("InventoryCollectionPreviewFont");
        if (font == null) font = FindFont(source, canvas);

        Canvas overlay = gameObject.AddComponent<Canvas>();
        overlay.overrideSorting = true;
        overlay.sortingLayerID = canvas.sortingLayerID;
        overlay.sortingOrder = canvas.sortingOrder + 100;
        gameObject.AddComponent<GraphicRaycaster>();

        modal = CreateRect("PicturePreview", transform, Vector2.zero, Vector2.one).gameObject;
        RectTransform backdrop = CreateRect("Backdrop", modal.transform, Vector2.zero, Vector2.one);
        Image shade = backdrop.gameObject.AddComponent<Image>();
        shade.color = new Color(0f, 0f, 0f, 0.78f);
        Button backdropButton = backdrop.gameObject.AddComponent<Button>();
        backdropButton.targetGraphic = shade;
        backdropButton.transition = Selectable.Transition.None;
        backdropButton.onClick.AddListener(Hide);
        DisableNavigation(backdropButton);

        RectTransform card = CreateRect("PictureCard", modal.transform,
            new Vector2(0.07f, 0.06f), new Vector2(0.93f, 0.94f));
        card.gameObject.AddComponent<Image>().color = new Color(0.13f, 0.115f, 0.09f, 1f);
        titleText = CreateText("PictureTitle", card, new Vector2(0.04f, 0.9f),
            new Vector2(0.78f, 0.98f), 30f);
        titleText.alignment = TextAlignmentOptions.MidlineLeft;
        titleText.enableAutoSizing = true;
        titleText.fontSizeMin = 16f;
        titleText.fontSizeMax = 30f;

        RectTransform close = CreateRect("CloseButton", card,
            new Vector2(0.8f, 0.905f), new Vector2(0.97f, 0.975f));
        Image closeImage = close.gameObject.AddComponent<Image>();
        closeImage.color = new Color(0.28f, 0.24f, 0.18f, 1f);
        Button closeButton = close.gameObject.AddComponent<Button>();
        closeButton.targetGraphic = closeImage;
        closeButton.onClick.AddListener(Hide);
        DisableNavigation(closeButton);
        TextMeshProUGUI closeLabel = CreateText("Label", close, Vector2.zero, Vector2.one, 24f);
        closeLabel.text = "關閉 ×";
        closeLabel.alignment = TextAlignmentOptions.Center;
        closeLabel.enableAutoSizing = true;
        closeLabel.fontSizeMin = 12f;
        closeLabel.fontSizeMax = 24f;

        RectTransform photo = CreateRect("LargePicture", card,
            new Vector2(0.035f, 0.28f), new Vector2(0.965f, 0.88f));
        photoImage = photo.gameObject.AddComponent<Image>();
        photoImage.preserveAspect = true;
        photoImage.raycastTarget = false;

        RectTransform scroll = CreateRect("CaptionScroll", card,
            new Vector2(0.05f, 0.045f), new Vector2(0.95f, 0.25f));
        scroll.gameObject.AddComponent<Image>().color = Color.clear;
        captionScroll = scroll.gameObject.AddComponent<ScrollRect>();
        captionScroll.horizontal = false;
        captionScroll.vertical = true;
        captionScroll.movementType = ScrollRect.MovementType.Clamped;
        captionScroll.scrollSensitivity = 30f;
        RectTransform viewport = CreateRect("Viewport", scroll, Vector2.zero, Vector2.one);
        viewport.gameObject.AddComponent<RectMask2D>();
        captionText = CreateText("CaptionText", viewport,
            new Vector2(0f, 1f), new Vector2(1f, 1f), 26f);
        RectTransform captionRect = captionText.rectTransform;
        captionRect.pivot = new Vector2(0.5f, 1f);
        captionText.alignment = TextAlignmentOptions.TopLeft;
        captionText.textWrappingMode = TextWrappingModes.Normal;
        ContentSizeFitter fitter = captionText.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        captionScroll.viewport = viewport;
        captionScroll.content = captionRect;

        hint = CreateRect("CollectionHoverHint", transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        hint.pivot = new Vector2(0f, 1f);
        hint.sizeDelta = new Vector2(220f, 44f);
        Image hintBackground = hint.gameObject.AddComponent<Image>();
        hintBackground.color = new Color(0.08f, 0.07f, 0.055f, 0.95f);
        hintBackground.raycastTarget = false;
        hintText = CreateText("HintText", hint, Vector2.zero, Vector2.one, 22f);
        hintText.alignment = TextAlignmentOptions.Center;
        initialized = true;
        modal.SetActive(false);
        hint.gameObject.SetActive(false);
    }

    private TextMeshProUGUI CreateText(string objectName, Transform parent,
        Vector2 anchorMin, Vector2 anchorMax, float size)
    {
        RectTransform rect = CreateRect(objectName, parent, anchorMin, anchorMax);
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = size;
        text.color = new Color(1f, 0.97f, 0.86f, 1f);
        text.richText = false;
        text.raycastTarget = false;
        return text;
    }

    private static TMP_FontAsset FindFont(InventoryItemClickDetail source, Canvas canvas)
    {
        // Reuse the project's Chinese UI font, including inactive page labels.
        Transform current = source.transform.parent;
        while (current != null)
        {
            TMP_Text[] texts = current.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text text in texts)
                if (text.font != null) return text.font;
            if (current == canvas.transform) break;
            current = current.parent;
        }
        return TMP_Settings.defaultFontAsset;
    }

    private static void DisableNavigation(Selectable selectable)
    {
        Navigation navigation = selectable.navigation;
        navigation.mode = Navigation.Mode.None;
        selectable.navigation = navigation;
    }

    private static RectTransform CreateRect(string objectName, Transform parent,
        Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject obj = new GameObject(objectName, typeof(RectTransform));
        obj.layer = parent.gameObject.layer;
        RectTransform rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }
}
