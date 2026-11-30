using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(Image))]
[RequireComponent(typeof(CanvasGroup))]
public class PhotoPuzzleTile : MonoBehaviour,
    IPointerClickHandler,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler,
    IDropHandler
{
    [Header("Visuals")]
    public Image tileImage;
    public GameObject selectionHighlight;
    public float rotateSpeed = 720f;
    public float selectedScale = 1f;
    public float dragAlpha = 0.85f;
    public float tilePadding = 0f;

    public int PieceIndex { get; private set; }
    public PhotoPuzzleSlot CurrentSlot { get; private set; }
    public int RotationSteps { get; private set; }

    private PhotoPuzzleManager manager;
    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Quaternion targetRotation = Quaternion.identity;
    private bool isSelected;
    private bool isDragging;
    private Vector3 dragWorldOffset;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (tileImage == null)
            tileImage = GetComponent<Image>();

        if (selectionHighlight != null)
            selectionHighlight.SetActive(false);
    }

    private void Update()
    {
        if (rectTransform == null) return;

        if (Quaternion.Angle(rectTransform.localRotation, targetRotation) > 0.1f)
        {
            rectTransform.localRotation = Quaternion.RotateTowards(
                rectTransform.localRotation,
                targetRotation,
                rotateSpeed * Time.deltaTime
            );
        }
        else if (rectTransform.localRotation != targetRotation)
        {
            rectTransform.localRotation = targetRotation;
        }
    }

    public void Initialize(
        PhotoPuzzleManager puzzleManager,
        int pieceIndex,
        Sprite sprite,
        int initialRotationSteps,
        PhotoPuzzleSlot startSlot)
    {
        manager = puzzleManager;
        PieceIndex = pieceIndex;

        if (tileImage == null)
            tileImage = GetComponent<Image>();

        if (tileImage != null)
        {
            tileImage.sprite = sprite;
            tileImage.preserveAspect = true;
            tileImage.raycastTarget = true;
        }

        SetRotationSteps(initialRotationSteps, instant: true);
        SetSlot(startSlot);
        SetSelected(false);
    }

    public void EnsureSelectionHighlight(Color borderColor, float thickness = 5f)
    {
        if (selectionHighlight != null) return;

        GameObject highlightObj = new GameObject("SelectionHighlight", typeof(RectTransform));
        highlightObj.transform.SetParent(transform, false);
        highlightObj.transform.SetAsLastSibling();

        RectTransform highlightRect = highlightObj.GetComponent<RectTransform>();
        highlightRect.anchorMin = Vector2.zero;
        highlightRect.anchorMax = Vector2.one;
        highlightRect.offsetMin = Vector2.zero;
        highlightRect.offsetMax = Vector2.zero;

        CreateBorderEdge(highlightRect, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -thickness), Vector2.zero, borderColor);
        CreateBorderEdge(highlightRect, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, thickness), borderColor);
        CreateBorderEdge(highlightRect, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(thickness, 0f), borderColor);
        CreateBorderEdge(highlightRect, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-thickness, 0f), Vector2.zero, borderColor);

        selectionHighlight = highlightObj;
        selectionHighlight.SetActive(isSelected);
    }

    private static void CreateBorderEdge(
        RectTransform parent,
        string edgeName,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax,
        Color color)
    {
        GameObject edge = new GameObject(edgeName, typeof(RectTransform), typeof(Image));
        edge.transform.SetParent(parent, false);

        RectTransform rect = edge.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;

        Image img = edge.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    public void SetSlot(PhotoPuzzleSlot slot)
    {
        CurrentSlot = slot;
        if (slot == null || rectTransform == null) return;

        rectTransform.SetParent(slot.transform, false);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = new Vector2(tilePadding, tilePadding);
        rectTransform.offsetMax = new Vector2(-tilePadding, -tilePadding);
        rectTransform.anchoredPosition = Vector2.zero;
        ApplyScale();
    }

    public void SetRotationSteps(int steps, bool instant = false)
    {
        RotationSteps = ((steps % 4) + 4) % 4;
        targetRotation = Quaternion.Euler(0f, 0f, -90f * RotationSteps);

        if (instant && rectTransform != null)
            rectTransform.localRotation = targetRotation;
    }

    public void Rotate(int deltaSteps)
    {
        SetRotationSteps(RotationSteps + deltaSteps, instant: false);
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;

        if (selectionHighlight != null)
            selectionHighlight.SetActive(selected);

        if (!isDragging)
            ApplyScale();
    }

    private void ApplyScale()
    {
        if (rectTransform == null) return;
        float scale = isSelected ? selectedScale : 1f;
        rectTransform.localScale = new Vector3(scale, scale, 1f);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (manager == null || !manager.CanInteract) return;
        if (eventData.dragging) return;

        if (eventData.button == PointerEventData.InputButton.Right)
        {
            int dir = IsShiftHeld() ? -1 : 1;
            manager.SelectTile(this);
            manager.RotateTile(this, dir);
        }
        else if (eventData.button == PointerEventData.InputButton.Left)
        {
            manager.HandleTileClicked(this);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (manager == null || !manager.CanInteract) return;
        if (eventData.button != PointerEventData.InputButton.Left) return;

        isDragging = true;
        manager.SelectTile(this);
        ApplyScale();

        // Freeze pixel size before reparenting to the drag layer so stretched anchors don't resize the tile.
        Vector2 currentSize = rectTransform.rect.size;
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.sizeDelta = currentSize;

        Transform dragLayer = manager.GetDragLayer();
        if (dragLayer != null)
            rectTransform.SetParent(dragLayer, true);

        rectTransform.SetAsLastSibling();

        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = dragAlpha;

        RectTransform plane = GetDragPlane();
        Camera eventCam = GetEventCamera(eventData);
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(plane, eventData.position, eventCam, out Vector3 pointerWorld))
            dragWorldOffset = rectTransform.position - pointerWorld;
        else
            dragWorldOffset = Vector3.zero;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging) return;

        RectTransform plane = GetDragPlane();
        Camera eventCam = GetEventCamera(eventData);
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(plane, eventData.position, eventCam, out Vector3 pointerWorld))
            rectTransform.position = pointerWorld + dragWorldOffset;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging) return;

        isDragging = false;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 1f;

        if (CurrentSlot != null)
            SetSlot(CurrentSlot);
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (manager == null || !manager.CanInteract) return;
        if (eventData.pointerDrag == null) return;

        PhotoPuzzleTile draggedTile = eventData.pointerDrag.GetComponent<PhotoPuzzleTile>();
        if (draggedTile != null && draggedTile != this && CurrentSlot != null)
            manager.HandleTileDrop(draggedTile, CurrentSlot);
    }

    private RectTransform GetDragPlane()
    {
        Transform dragLayer = manager != null ? manager.GetDragLayer() : null;
        return dragLayer as RectTransform ?? rectTransform;
    }

    private Camera GetEventCamera(PointerEventData eventData)
    {
        if (eventData.pressEventCamera != null)
            return eventData.pressEventCamera;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            return canvas.worldCamera != null ? canvas.worldCamera : Camera.main;

        return null;
    }

    private static bool IsShiftHeld()
    {
        if (Keyboard.current != null)
            return Keyboard.current.shiftKey.isPressed;

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#else
        return false;
#endif
    }
}
