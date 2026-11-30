using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerPickup : MonoBehaviour
{
    [Header("Raycast")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float interactionRange = 3f;
    [SerializeField] private LayerMask pickupLayer;

    [Header("Holding")]
    [SerializeField] private Transform holdPoint;

    [Header("Inspect")]
    [SerializeField] private float inspectSensitivity = 8f;
    [SerializeField] private bool invertInspectY;
    [SerializeField] private KontrolPemain playerLook;

    [Header("UI")]
    [SerializeField] private InteractionPrompt interactionPrompt;
    [SerializeField] private string pickupMessage = "Press E to Pick Up";

    
    private InteractableDoorWindow pointedDoor;
    private SimpleDoorWindow pointedSimpleDoor;
private PickupObject pointedObject;
    private PickupObject heldObject;
    private bool isInspecting;

    private void Update()
    {
        if (playerCamera == null || holdPoint == null)
        {
            return;
        }

        UpdateRaycastTarget();
        HandleInput();

        if (isInspecting && heldObject != null)
        {
            RotateHeldObject();
        }
    }

    private void UpdateRaycastTarget()
    {
        pointedObject = null;
        pointedDoor = null;
        pointedSimpleDoor = null;
        Ray interactionRay = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        Debug.DrawRay(interactionRay.origin, interactionRay.direction * interactionRange, Color.red);

        int mask = pickupLayer.value == 0 ? ~0 : pickupLayer.value;

        if (heldObject == null && Physics.Raycast(interactionRay, out RaycastHit hit, interactionRange, mask, QueryTriggerInteraction.Ignore))
        {
            pointedObject = hit.collider.GetComponentInParent<PickupObject>();
            pointedDoor = hit.collider.GetComponentInParent<InteractableDoorWindow>();
            pointedSimpleDoor = hit.collider.GetComponentInParent<SimpleDoorWindow>();
        }

        if (pointedObject != null)
        {
            interactionPrompt?.Show(pickupMessage);
        }
        else if (pointedDoor != null)
        {
            interactionPrompt?.Show($"[E] {pointedDoor.InteractLabel}");
        }
        else if (pointedSimpleDoor != null)
        {
            interactionPrompt?.Show($"[E] {pointedSimpleDoor.InteractLabel}");
        }
        else
        {
            interactionPrompt?.Hide();
        }
    }

    private void HandleInput()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard != null && keyboard.eKey.wasPressedThisFrame && heldObject == null)
        {
            if (pointedObject != null)
            {
                heldObject = pointedObject;
                heldObject.PickUp(holdPoint);
                interactionPrompt?.Hide();
            }
            else if (pointedDoor != null)
            {
                pointedDoor.Interact(transform);
                if (pointedDoor != null)
                {
                    interactionPrompt?.Show($"[E] {pointedDoor.InteractLabel}");
                }
            }
            else if (pointedSimpleDoor != null)
            {
                pointedSimpleDoor.Interact(transform);
                if (pointedSimpleDoor != null)
                {
                    interactionPrompt?.Show($"[E] {pointedSimpleDoor.InteractLabel}");
                }
            }
        }

        if (keyboard != null && keyboard.qKey.wasPressedThisFrame)
        {
            DropHeldObject();
        }

        bool inspectButtonHeld = mouse != null && mouse.rightButton.isPressed;
        isInspecting = heldObject != null && inspectButtonHeld;
        playerLook?.SetInspecting(isInspecting);
    }

    private void RotateHeldObject()
    {
        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        float verticalDelta = invertInspectY ? mouseDelta.y : -mouseDelta.y;
        heldObject.transform.Rotate(Vector3.up, -mouseDelta.x * inspectSensitivity * Time.deltaTime, Space.World);
        heldObject.transform.Rotate(Vector3.right, verticalDelta * inspectSensitivity * Time.deltaTime, Space.Self);
    }

    private void DropHeldObject()
    {
        if (heldObject == null)
        {
            return;
        }

        isInspecting = false;
        playerLook?.SetInspecting(false);
        heldObject.Drop();
        heldObject = null;
    }
}
