
using UnityEngine;

public class PlayerInteractor : MonoBehaviour
{
    [Header("INTERACTION SETTINGS")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float interactionDistance = 3f;
    [SerializeField] private KeyCode interactionKey = KeyCode.E;
    [SerializeField] private LayerMask interactionLayers = ~0;

    private void Update()
    {
        if (playerCamera == null)
            return;

        // Ban tia tu giua Camera
        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        Debug.DrawRay(
            ray.origin,
            ray.direction * interactionDistance,
            Color.yellow
        );

        if (!Input.GetKeyDown(interactionKey))
            return;

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactionDistance,
            interactionLayers,
            QueryTriggerInteraction.Ignore))
        {
            // Tim script tuong tac tren vat the
            IInteractable interactable =
                hit.collider.GetComponentInParent<IInteractable>();

            if (interactable != null)
            {
                interactable.Interact();
            }
            else
            {
                Debug.Log("Vat the nay khong the tuong tac.");
            }
        }
        else
        {
            Debug.Log("Khong co vat the trong tam tuong tac.");
        }
    }
}

// Cac vat the tuong tac phai co ham nay
public interface IInteractable
{
    void Interact();
}
