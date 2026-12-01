using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PhotoPuzzleManager : MonoBehaviour
{
    [Serializable]
    public class PieceDefinition
    {
        public string label;
        public Sprite sprite;

        [Tooltip("Target row in the assembled photo (0 = top row, 1 = bottom row).")]
        public int targetRow;

        [Tooltip("Target column in the assembled photo (0 = left, 1 = middle, 2 = right).")]
        public int targetCol;

        [Tooltip("Clockwise 90-degree steps needed in the solution (0 = upright, 1 = 90 deg, 2 = 180 deg, 3 = 270 deg).")]
        [Range(0, 3)]
        public int targetRotationSteps = 0;

        [Header("Manual Start (used when Scramble On Start is false)")]
        public int startRow;
        public int startCol;
        [Range(0, 3)]
        public int startRotationSteps = 0;
    }

    [Header("Grid Settings")]
    public int gridRows = 3;
    public int gridColumns = 3;

    [Tooltip("If true, avoids starting with the 3x2 assembled photo in either the top two rows or bottom two rows of the 3x3 grid.")]
    public bool allowSolutionTranslation = true;

    [Tooltip("Randomly places and rotates the pieces at the start of the game.")]
    public bool scrambleOnStart = true;

    [Tooltip("If true, each piece only appears on the board after its NoteInteractable is viewed.")]
    public bool requireNotesToBeViewed = true;

    [Header("Puzzle Pieces (6 square images: 3 top, 3 bottom)")]
    public PieceDefinition[] pieces = new PieceDefinition[]
    {
        new PieceDefinition { label = "Top Left",      targetRow = 0, targetCol = 0, startRow = 0, startCol = 0 },
        new PieceDefinition { label = "Top Middle",    targetRow = 0, targetCol = 1, startRow = 0, startCol = 1 },
        new PieceDefinition { label = "Top Right",     targetRow = 0, targetCol = 2, startRow = 0, startCol = 2 },
        new PieceDefinition { label = "Bottom Left",   targetRow = 1, targetCol = 0, startRow = 1, startCol = 0 },
        new PieceDefinition { label = "Bottom Middle", targetRow = 1, targetCol = 1, startRow = 1, startCol = 1 },
        new PieceDefinition { label = "Bottom Right",  targetRow = 1, targetCol = 2, startRow = 1, startCol = 2 }
    };

    [Header("Grid & UI References")]
    public RectTransform gridContainer;
    public RectTransform dragLayer;
    public PhotoPuzzleSlot slotPrefab;
    public PhotoPuzzleTile tilePrefab;
    public Vector2 autoCellSize = new Vector2(150f, 150f);
    public Vector2 autoCellSpacing = Vector2.zero;
    public float tilePadding = 0f;
    public Color slotColor = new Color(0.14f, 0.14f, 0.18f, 0.8f);
    public Color selectionHighlightColor = new Color(1f, 0.85f, 0.3f, 0.95f);

    [Tooltip("Optional: assign 9 pre-placed slots in row-major order. Leave empty to auto-build inside Grid Container.")]
    public List<PhotoPuzzleSlot> slots = new List<PhotoPuzzleSlot>();

    [Header("Optional UI Controls & Instructions")]
    public PhotoPuzzleInteractable interactable;
    public Button rotateClockwiseButton;
    public Button rotateCounterClockwiseButton;
    public Button resetButton;
    public Button closeButton;
    public TMP_Text statusText;
    public string controlsPrompt = "Drag or click tiles to arrange. Right-click or press R to rotate.";

    [Header("Audio")]
    public AudioSource moveSound;
    public AudioSource rotateSound;

    public bool IsOpen { get; private set; }
    public bool CanInteract => IsOpen;

    private readonly List<PieceDefinition> runtimePieces = new List<PieceDefinition>();
    private readonly List<PhotoPuzzleTile> tiles = new List<PhotoPuzzleTile>();
    private readonly List<bool> unlockedFlags = new List<bool>();
    private readonly List<InitialTileState> initialStates = new List<InitialTileState>();
    private readonly HashSet<Sprite> unlockedSprites = new HashSet<Sprite>();
    private PhotoPuzzleTile selectedTile;
    private bool initialized;

    private struct InitialTileState
    {
        public int row;
        public int col;
        public int rotationSteps;
    }

    private void Awake()
    {
        WireButtons();
    }

    private void Start()
    {
        EnsureInitialized();
    }

    private void Update()
    {
        if (!CanInteract) return;
        if (Time.timeScale == 0f) return;

        if (selectedTile != null)
        {
            if (WasKeyPressed(UnityEngine.InputSystem.Key.R, KeyCode.R))
                RotateSelectedClockwise();
            else if (WasKeyPressed(UnityEngine.InputSystem.Key.Q, KeyCode.Q))
                RotateSelectedCounterClockwise();
        }
    }

    public void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;

        runtimePieces.Clear();
        if (pieces != null)
        {
            for (int i = 0; i < pieces.Length; i++)
            {
                if (pieces[i] == null) continue;
                if (requireNotesToBeViewed && pieces[i].sprite == null) continue;
                runtimePieces.Add(pieces[i]);
            }
        }

        BuildOrBindSlots();
        BuildTiles();
        ApplyInitialLayout();
        UpdateStatusText();
    }

    public void OnPuzzleOpened()
    {
        EnsureInitialized();
        IsOpen = true;
        UpdateStatusText();
    }

    public void OnPuzzleClosed()
    {
        IsOpen = false;
        SelectTile(null);
    }

    public Transform GetDragLayer()
    {
        if (dragLayer != null) return dragLayer;
        if (gridContainer != null && gridContainer.parent != null) return gridContainer.parent;
        return transform;
    }

    public void SelectTile(PhotoPuzzleTile tile)
    {
        if (selectedTile == tile) return;

        if (selectedTile != null)
            selectedTile.SetSelected(false);

        selectedTile = tile;

        if (selectedTile != null)
            selectedTile.SetSelected(true);
    }

    public void HandleTileClicked(PhotoPuzzleTile clickedTile)
    {
        if (!CanInteract || clickedTile == null) return;

        if (selectedTile == null)
        {
            SelectTile(clickedTile);
            return;
        }

        if (selectedTile == clickedTile)
        {
            SelectTile(null);
            return;
        }

        SwapTiles(selectedTile, clickedTile);
        SelectTile(null);
    }

    public void HandleSlotClicked(PhotoPuzzleSlot clickedSlot)
    {
        if (!CanInteract || clickedSlot == null || selectedTile == null) return;

        if (clickedSlot.Occupant == null)
            MoveTileToSlot(selectedTile, clickedSlot);
        else if (clickedSlot.Occupant != selectedTile)
            SwapTiles(selectedTile, clickedSlot.Occupant);

        SelectTile(null);
    }

    public void HandleTileDrop(PhotoPuzzleTile draggedTile, PhotoPuzzleSlot targetSlot)
    {
        if (!CanInteract || draggedTile == null || targetSlot == null) return;
        if (draggedTile.CurrentSlot == targetSlot) return;

        if (targetSlot.Occupant == null)
            MoveTileToSlot(draggedTile, targetSlot);
        else
            SwapTiles(draggedTile, targetSlot.Occupant);
    }

    public void RotateTile(PhotoPuzzleTile tile, int deltaSteps)
    {
        if (!CanInteract || tile == null) return;

        tile.Rotate(deltaSteps);
        PlaySound(rotateSound);
    }

    public void RotateSelectedClockwise()
    {
        RotateTile(selectedTile, 1);
    }

    public void RotateSelectedCounterClockwise()
    {
        RotateTile(selectedTile, -1);
    }

    public void UnlockPiece(Sprite puzzleSprite)
    {
        if (puzzleSprite == null) return;

        EnsureInitialized();
        if (!unlockedSprites.Add(puzzleSprite)) return;

        int index = -1;
        for (int i = 0; i < runtimePieces.Count; i++)
        {
            if (runtimePieces[i].sprite == puzzleSprite && !unlockedFlags[i])
            {
                index = i;
                break;
            }
        }

        if (index < 0)
        {
            runtimePieces.Add(new PieceDefinition
            {
                label = puzzleSprite.name,
                sprite = puzzleSprite
            });
            tiles.Add(CreateTile(runtimePieces.Count - 1));
            unlockedFlags.Add(false);
            initialStates.Add(new InitialTileState { row = -1, col = -1, rotationSteps = 0 });
            index = tiles.Count - 1;
        }

        PhotoPuzzleSlot slot = null;
        if (scrambleOnStart)
        {
            slot = FindRandomEmptySlot();
        }
        else
        {
            int targetRow = Mathf.Clamp(runtimePieces[index].startRow, 0, gridRows - 1);
            int targetCol = Mathf.Clamp(runtimePieces[index].startCol, 0, gridColumns - 1);
            slot = GetSlot(targetRow, targetCol);
            if (slot == null || slot.Occupant != null)
                slot = FindFirstEmptySlot();
        }

        if (slot == null)
        {
            Debug.LogWarning("PhotoPuzzleManager: No empty slot available for unlocked note sprite.", this);
            return;
        }

        int rot = scrambleOnStart
            ? UnityEngine.Random.Range(0, 4)
            : NormalizeRotation(runtimePieces[index].startRotationSteps);

        unlockedFlags[index] = true;
        slot.Occupant = tiles[index];
        tiles[index].gameObject.SetActive(true);
        tiles[index].Initialize(this, index, runtimePieces[index].sprite, rot, slot);

        if (scrambleOnStart && IsSolutionCorrect())
        {
            rot = (rot + 1) % 4;
            tiles[index].SetRotationSteps(rot, instant: true);
        }

        initialStates[index] = new InitialTileState
        {
            row = slot.Row,
            col = slot.Col,
            rotationSteps = rot
        };
    }

    public void ResetPuzzle()
    {
        EnsureInitialized();
        if (initialStates.Count != tiles.Count) return;

        SelectTile(null);
        ClearSlotOccupancy();

        for (int i = 0; i < tiles.Count; i++)
        {
            if (!unlockedFlags[i] || initialStates[i].row < 0)
            {
                tiles[i].gameObject.SetActive(false);
                continue;
            }

            InitialTileState state = initialStates[i];
            PhotoPuzzleSlot slot = GetSlot(state.row, state.col);
            if (slot == null) continue;

            slot.Occupant = tiles[i];
            tiles[i].gameObject.SetActive(true);
            tiles[i].SetSlot(slot);
            tiles[i].SetRotationSteps(state.rotationSteps, instant: true);
        }
    }

    public void ClosePuzzle()
    {
        if (interactable != null)
            interactable.ClosePuzzle();
    }

    public bool IsSolutionCorrect()
    {
        if (runtimePieces.Count == 0 || tiles.Count != runtimePieces.Count)
            return false;

        int minTargetRow = int.MaxValue;
        int maxTargetRow = int.MinValue;
        int minTargetCol = int.MaxValue;
        int maxTargetCol = int.MinValue;

        for (int i = 0; i < runtimePieces.Count; i++)
        {
            minTargetRow = Mathf.Min(minTargetRow, runtimePieces[i].targetRow);
            maxTargetRow = Mathf.Max(maxTargetRow, runtimePieces[i].targetRow);
            minTargetCol = Mathf.Min(minTargetCol, runtimePieces[i].targetCol);
            maxTargetCol = Mathf.Max(maxTargetCol, runtimePieces[i].targetCol);
        }

        int minRowOffset = allowSolutionTranslation ? -minTargetRow : 0;
        int maxRowOffset = allowSolutionTranslation ? (gridRows - 1 - maxTargetRow) : 0;
        int minColOffset = allowSolutionTranslation ? -minTargetCol : 0;
        int maxColOffset = allowSolutionTranslation ? (gridColumns - 1 - maxTargetCol) : 0;

        for (int rowOffset = minRowOffset; rowOffset <= maxRowOffset; rowOffset++)
        {
            for (int colOffset = minColOffset; colOffset <= maxColOffset; colOffset++)
            {
                if (MatchesWithOffset(rowOffset, colOffset))
                    return true;
            }
        }

        return false;
    }

    private bool MatchesWithOffset(int rowOffset, int colOffset)
    {
        for (int i = 0; i < runtimePieces.Count; i++)
        {
            if (!unlockedFlags[i]) return false;

            PhotoPuzzleSlot currentSlot = tiles[i].CurrentSlot;
            if (currentSlot == null) return false;

            int expectedRow = runtimePieces[i].targetRow + rowOffset;
            int expectedCol = runtimePieces[i].targetCol + colOffset;
            if (currentSlot.Row != expectedRow || currentSlot.Col != expectedCol)
                return false;

            int expectedRot = NormalizeRotation(runtimePieces[i].targetRotationSteps);
            if (tiles[i].RotationSteps != expectedRot)
                return false;
        }

        return true;
    }

    private void MoveTileToSlot(PhotoPuzzleTile tile, PhotoPuzzleSlot destinationSlot)
    {
        if (tile.CurrentSlot != null && tile.CurrentSlot.Occupant == tile)
            tile.CurrentSlot.Occupant = null;

        destinationSlot.Occupant = tile;
        tile.SetSlot(destinationSlot);
        PlaySound(moveSound);
    }

    private void SwapTiles(PhotoPuzzleTile tileA, PhotoPuzzleTile tileB)
    {
        PhotoPuzzleSlot slotA = tileA.CurrentSlot;
        PhotoPuzzleSlot slotB = tileB.CurrentSlot;
        if (slotA == null || slotB == null || slotA == slotB) return;

        slotA.Occupant = tileB;
        slotB.Occupant = tileA;

        tileA.SetSlot(slotB);
        tileB.SetSlot(slotA);
        PlaySound(moveSound);
    }

    private void BuildOrBindSlots()
    {
        int expectedSlots = gridRows * gridColumns;

        if (slots.Count == 0 && gridContainer != null)
            slots.AddRange(gridContainer.GetComponentsInChildren<PhotoPuzzleSlot>(true));

        if (slots.Count == expectedSlots)
        {
            for (int r = 0; r < gridRows; r++)
            {
                for (int c = 0; c < gridColumns; c++)
                {
                    int idx = r * gridColumns + c;
                    if (slots[idx] != null)
                        slots[idx].Initialize(this, r, c);
                }
            }
            return;
        }

        if (gridContainer == null)
        {
            Debug.LogError("PhotoPuzzleManager: Assign Grid Container or all grid slots in the Inspector.", this);
            return;
        }

        ConfigureGridLayout();
        slots.Clear();

        for (int r = 0; r < gridRows; r++)
        {
            for (int c = 0; c < gridColumns; c++)
            {
                PhotoPuzzleSlot slot = slotPrefab != null
                    ? Instantiate(slotPrefab, gridContainer)
                    : CreateDefaultSlot(r, c);

                slot.Initialize(this, r, c);
                slots.Add(slot);
            }
        }

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(gridContainer);
    }

    private void ConfigureGridLayout()
    {
        GridLayoutGroup layout = gridContainer.GetComponent<GridLayoutGroup>();
        if (layout == null)
        {
            layout = gridContainer.gameObject.AddComponent<GridLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
        }

        layout.cellSize = autoCellSize;
        layout.spacing = autoCellSpacing;
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = gridColumns;
    }

    private PhotoPuzzleSlot CreateDefaultSlot(int row, int col)
    {
        GameObject slotObj = new GameObject($"Slot_{row}_{col}", typeof(RectTransform), typeof(Image), typeof(PhotoPuzzleSlot));
        slotObj.transform.SetParent(gridContainer, false);

        Image img = slotObj.GetComponent<Image>();
        img.color = slotColor;
        img.raycastTarget = true;

        return slotObj.GetComponent<PhotoPuzzleSlot>();
    }

    private void BuildTiles()
    {
        tiles.Clear();
        for (int i = 0; i < runtimePieces.Count; i++)
            tiles.Add(CreateTile(i));
    }

    private PhotoPuzzleTile CreateTile(int index)
    {
        PhotoPuzzleTile tile = tilePrefab != null
            ? Instantiate(tilePrefab)
            : CreateDefaultTile(index);

        tile.tilePadding = tilePadding;
        tile.EnsureSelectionHighlight(selectionHighlightColor);
        return tile;
    }

    private PhotoPuzzleTile CreateDefaultTile(int index)
    {
        GameObject tileObj = new GameObject($"Tile_{index}", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(PhotoPuzzleTile));
        return tileObj.GetComponent<PhotoPuzzleTile>();
    }

    private void ApplyInitialLayout()
    {
        unlockedFlags.Clear();
        initialStates.Clear();
        unlockedSprites.Clear();
        ClearSlotOccupancy();

        if (tiles.Count != runtimePieces.Count || slots.Count < runtimePieces.Count)
            return;

        if (requireNotesToBeViewed)
        {
            Transform container = GetDragLayer();
            for (int i = 0; i < runtimePieces.Count; i++)
            {
                unlockedFlags.Add(false);
                initialStates.Add(new InitialTileState { row = -1, col = -1, rotationSteps = 0 });
                if (container != null)
                    tiles[i].transform.SetParent(container, false);
                tiles[i].gameObject.SetActive(false);
            }
            return;
        }

        if (scrambleOnStart)
        {
            List<PhotoPuzzleSlot> shuffledSlots = new List<PhotoPuzzleSlot>(slots);
            for (int i = shuffledSlots.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (shuffledSlots[i], shuffledSlots[j]) = (shuffledSlots[j], shuffledSlots[i]);
            }

            for (int i = 0; i < runtimePieces.Count; i++)
            {
                PhotoPuzzleSlot slot = shuffledSlots[i];
                int rot = UnityEngine.Random.Range(0, 4);

                unlockedFlags.Add(true);
                if (runtimePieces[i].sprite != null)
                    unlockedSprites.Add(runtimePieces[i].sprite);

                slot.Occupant = tiles[i];
                tiles[i].gameObject.SetActive(true);
                tiles[i].Initialize(this, i, runtimePieces[i].sprite, rot, slot);
                initialStates.Add(new InitialTileState { row = slot.Row, col = slot.Col, rotationSteps = rot });
            }

            // Guarantee the puzzle never starts already solved.
            if (IsSolutionCorrect())
            {
                int newRot = (tiles[0].RotationSteps + 1) % 4;
                tiles[0].SetRotationSteps(newRot, instant: true);
                initialStates[0] = new InitialTileState
                {
                    row = tiles[0].CurrentSlot.Row,
                    col = tiles[0].CurrentSlot.Col,
                    rotationSteps = newRot
                };
            }
        }
        else
        {
            for (int i = 0; i < runtimePieces.Count; i++)
            {
                int row = Mathf.Clamp(runtimePieces[i].startRow, 0, gridRows - 1);
                int col = Mathf.Clamp(runtimePieces[i].startCol, 0, gridColumns - 1);
                PhotoPuzzleSlot slot = GetSlot(row, col);

                if (slot == null || slot.Occupant != null)
                    slot = FindFirstEmptySlot();

                int rot = NormalizeRotation(runtimePieces[i].startRotationSteps);
                unlockedFlags.Add(true);
                if (runtimePieces[i].sprite != null)
                    unlockedSprites.Add(runtimePieces[i].sprite);

                if (slot != null)
                    slot.Occupant = tiles[i];

                tiles[i].gameObject.SetActive(true);
                tiles[i].Initialize(this, i, runtimePieces[i].sprite, rot, slot);
                initialStates.Add(new InitialTileState
                {
                    row = slot != null ? slot.Row : 0,
                    col = slot != null ? slot.Col : 0,
                    rotationSteps = rot
                });
            }
        }
    }

    private PhotoPuzzleSlot GetSlot(int row, int col)
    {
        int index = row * gridColumns + col;
        if (index < 0 || index >= slots.Count) return null;
        return slots[index];
    }

    private PhotoPuzzleSlot FindFirstEmptySlot()
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null && slots[i].Occupant == null)
                return slots[i];
        }
        return null;
    }

    private PhotoPuzzleSlot FindRandomEmptySlot()
    {
        List<PhotoPuzzleSlot> emptySlots = new List<PhotoPuzzleSlot>();
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null && slots[i].Occupant == null)
                emptySlots.Add(slots[i]);
        }

        if (emptySlots.Count == 0) return null;
        return emptySlots[UnityEngine.Random.Range(0, emptySlots.Count)];
    }

    private static int NormalizeRotation(int steps)
    {
        return ((steps % 4) + 4) % 4;
    }

    private void ClearSlotOccupancy()
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null)
                slots[i].Occupant = null;
        }
    }

    private void UpdateStatusText()
    {
        if (statusText == null) return;
        statusText.text = controlsPrompt;
    }

    private void WireButtons()
    {
        if (rotateClockwiseButton != null)
            rotateClockwiseButton.onClick.AddListener(RotateSelectedClockwise);

        if (rotateCounterClockwiseButton != null)
            rotateCounterClockwiseButton.onClick.AddListener(RotateSelectedCounterClockwise);

        if (resetButton != null)
            resetButton.onClick.AddListener(ResetPuzzle);

        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePuzzle);
    }

    private static void PlaySound(AudioSource source)
    {
        if (source != null && source.clip != null)
            source.Play();
    }

    private static bool WasKeyPressed(UnityEngine.InputSystem.Key newInputKey, KeyCode legacyKey)
    {
        if (Keyboard.current != null)
            return Keyboard.current[newInputKey].wasPressedThisFrame;

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(legacyKey);
#else
        return false;
#endif
    }
}
