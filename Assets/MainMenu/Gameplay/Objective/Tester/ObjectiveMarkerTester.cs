
using UnityEngine;
using UnityEngine.InputSystem;

public class ObjectiveMarkerTester : MonoBehaviour
{
    [Header("Demo Target")]
    public Transform target;

    [Header("Movement Settings")]
    public float moveSpeed = 10f;

    void Update()
    {
        if (target == null || Keyboard.current == null)
            return;

        Vector3 movement = Vector3.zero;

        if (Keyboard.current.leftArrowKey.isPressed)
            movement.x -= 1f;

        if (Keyboard.current.rightArrowKey.isPressed)
            movement.x += 1f;

        if (Keyboard.current.upArrowKey.isPressed)
            movement.z += 1f;

        if (Keyboard.current.downArrowKey.isPressed)
            movement.z -= 1f;

        target.position +=
            movement.normalized *
            moveSpeed *
            Time.unscaledDeltaTime;
    }

    [ContextMenu("TEST - Reset Target")]
    public void ResetTarget()
    {
        if (target != null)
            target.position = new Vector3(0, 0, 25);
    }
}
