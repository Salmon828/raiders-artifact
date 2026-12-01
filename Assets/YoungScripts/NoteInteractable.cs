using UnityEngine;
using UnityEngine.InputSystem;

public class NoteInteractable : MonoBehaviour
{
    public Transform playerCameraTransform;
    public float interactRange = 4f;
    public NoteUI noteUI;
    public Sprite noteSprite;

    [Header("Photo Puzzle")]
    [Tooltip("Optional: auto-found in the scene if left empty.")]
    public PhotoPuzzleManager photoPuzzleManager;

    private bool hasAddedToPuzzle;

    private void Awake()
    {
        if (playerCameraTransform == null && Camera.main != null)
            playerCameraTransform = Camera.main.transform;

        if (photoPuzzleManager == null)
            photoPuzzleManager = FindFirstObjectByType<PhotoPuzzleManager>(FindObjectsInactive.Include);
    }

    private void Update()
    {
        // NoteUI handles E to close; skip if open or if this E press just closed it
        if (noteUI != null && (noteUI.IsOpen() || noteUI.ClosedThisFrame())) return;

        if (!IsInteractPressed()) return;

        if (playerCameraTransform == null)
        {
            if (Camera.main == null) return;
            playerCameraTransform = Camera.main.transform;
        }

        if (Physics.Raycast(playerCameraTransform.position, playerCameraTransform.forward, out RaycastHit hit, interactRange))
        {
            if (hit.collider.gameObject == gameObject || hit.collider.GetComponentInParent<NoteInteractable>() == this)
            {
                if (noteUI != null)
                    noteUI.OpenNote(noteSprite);

                TryAddPuzzlePiece();
            }
        }
    }

    private void TryAddPuzzlePiece()
    {
        if (hasAddedToPuzzle || noteSprite == null) return;
        hasAddedToPuzzle = true;

        if (photoPuzzleManager == null)
            photoPuzzleManager = FindFirstObjectByType<PhotoPuzzleManager>(FindObjectsInactive.Include);

        if (photoPuzzleManager != null)
            photoPuzzleManager.UnlockPiece(noteSprite);
    }

    private static bool IsInteractPressed()
    {
        if (Keyboard.current != null)
            return Keyboard.current.eKey.wasPressedThisFrame;

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.E);
#else
        return false;
#endif
    }
}