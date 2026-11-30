using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(Image))]
public class PhotoPuzzleSlot : MonoBehaviour, IPointerClickHandler, IDropHandler
{
    public int Row { get; private set; }
    public int Col { get; private set; }
    public PhotoPuzzleTile Occupant { get; set; }

    private PhotoPuzzleManager manager;

    public void Initialize(PhotoPuzzleManager puzzleManager, int row, int col)
    {
        manager = puzzleManager;
        Row = row;
        Col = col;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (manager == null || !manager.CanInteract) return;
        if (eventData.dragging || eventData.button != PointerEventData.InputButton.Left) return;

        manager.HandleSlotClicked(this);
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (manager == null || !manager.CanInteract) return;
        if (eventData.pointerDrag == null) return;

        PhotoPuzzleTile draggedTile = eventData.pointerDrag.GetComponent<PhotoPuzzleTile>();
        if (draggedTile != null)
            manager.HandleTileDrop(draggedTile, this);
    }
}
