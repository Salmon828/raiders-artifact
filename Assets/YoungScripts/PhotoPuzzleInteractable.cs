using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;

public class PhotoPuzzleInteractable : Interactable
{
    [Header("Interaction")]
    public Transform playerCameraTransform;
    public float interactRange = 4f;
    [SerializeField] private string promptMessage = "Press E to arrange notes";

    [Header("Puzzle & Zoom")]
    public PhotoPuzzleManager puzzleManager;
    [Tooltip("Optional Cinemachine Virtual Camera for zooming into a 3D/World-Space puzzle board.")]
    public GameObject closeCam;
    [Tooltip("Optional 2D UI panel to show while the puzzle is open.")]
    public GameObject puzzlePanel;
    public bool allowEscapeToClose = true;

    [Header("Player Lock While Open")]
    public MonoBehaviour movementScript;
    public MonoBehaviour cameraLookScript;
    public PickUpScript pickUpScript;

    protected override string DefaultMessage => promptMessage;

    private bool isOpen;
    private int openedFrame = -1;

    private void Awake()
    {
        if (playerCameraTransform == null && Camera.main != null)
            playerCameraTransform = Camera.main.transform;

        if (movementScript == null)
            movementScript = FindFirstObjectByType<FirstPersonController>();

        if (pickUpScript == null)
            pickUpScript = FindFirstObjectByType<PickUpScript>();
    }

    private void Start()
    {
        if (closeCam != null)
            closeCam.SetActive(false);

        if (puzzlePanel != null)
            puzzlePanel.SetActive(false);
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        if (NoteUI.Current != null && (NoteUI.Current.IsOpen() || NoteUI.Current.ClosedThisFrame()))
            return;

        if (isOpen)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (openedFrame == Time.frameCount) return;

            bool closePressed = IsInteractPressed() || (allowEscapeToClose && IsEscapePressed());
            if (closePressed)
                ClosePuzzle();

            return;
        }

        if (pickUpScript != null && pickUpScript.IsHoldingObject())
            return;

        if (!IsInteractPressed()) return;

        if (playerCameraTransform == null)
        {
            if (Camera.main == null) return;
            playerCameraTransform = Camera.main.transform;
        }

        if (Physics.Raycast(playerCameraTransform.position, playerCameraTransform.forward, out RaycastHit hit, interactRange))
        {
            if (hit.collider.GetComponentInParent<PhotoPuzzleInteractable>() == this)
                OpenPuzzle();
        }
    }

    public bool IsOpen()
    {
        return isOpen;
    }

    public void OpenPuzzle()
    {
        if (isOpen) return;

        isOpen = true;
        openedFrame = Time.frameCount;

        if (closeCam != null)
            closeCam.SetActive(true);

        if (puzzlePanel != null)
            puzzlePanel.SetActive(true);

        SetPlayerControlEnabled(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (puzzleManager != null)
        {
            puzzleManager.interactable = this;
            puzzleManager.OnPuzzleOpened();
        }
    }

    public void ClosePuzzle()
    {
        if (!isOpen) return;

        isOpen = false;

        if (closeCam != null)
            closeCam.SetActive(false);

        if (puzzlePanel != null)
            puzzlePanel.SetActive(false);

        SetPlayerControlEnabled(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (puzzleManager != null)
            puzzleManager.OnPuzzleClosed();
    }

    private void SetPlayerControlEnabled(bool enabledState)
    {
        FirstPersonController.LookBlocked = !enabledState;

        if (movementScript != null)
            movementScript.enabled = enabledState;

        if (cameraLookScript != null)
            cameraLookScript.enabled = enabledState;

        if (pickUpScript != null)
            pickUpScript.enabled = enabledState;
    }

    private void OnDisable()
    {
        if (isOpen)
            ClosePuzzle();
    }

    private void OnDestroy()
    {
        if (isOpen)
            FirstPersonController.LookBlocked = false;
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

    private static bool IsEscapePressed()
    {
        if (Keyboard.current != null)
            return Keyboard.current.escapeKey.wasPressedThisFrame;

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Escape);
#else
        return false;
#endif
    }
}
