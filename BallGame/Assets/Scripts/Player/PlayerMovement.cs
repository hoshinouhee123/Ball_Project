using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public class PlayerMovement : MonoBehaviour
{
    [Header("시스템 연결")]
    [SerializeField] private TurnManager turnManager;

    [SerializeField] private InventoryUI inventoryUI;

    [Header("입력 설정")]
    [SerializeField] private bool holdToMove = true;

    [SerializeField] private ProgressUI progressUI;

    private void Update()
    {
        if (turnManager == null)
            return;

        if (!turnManager.CanAcceptInput)
            return;

        if (inventoryUI != null &&
            inventoryUI.IsOpen)
        {
            return;
        }

        if (progressUI != null && progressUI.IsOpen)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        if (keyboard.iKey.wasPressedThisFrame ||
    keyboard.tabKey.wasPressedThisFrame ||
    keyboard.qKey.wasPressedThisFrame ||
    keyboard.jKey.wasPressedThisFrame ||
    keyboard.escapeKey.wasPressedThisFrame)
        {
            return;
        }

        Vector3Int direction = Vector3Int.zero;

        if (Pressed(keyboard.wKey) ||
            Pressed(keyboard.upArrowKey))
        {
            direction = Vector3Int.up;
        }
        else if (Pressed(keyboard.sKey) ||
                 Pressed(keyboard.downArrowKey))
        {
            direction = Vector3Int.down;
        }
        else if (Pressed(keyboard.aKey) ||
                 Pressed(keyboard.leftArrowKey))
        {
            direction = Vector3Int.left;
        }
        else if (Pressed(keyboard.dKey) ||
                 Pressed(keyboard.rightArrowKey))
        {
            direction = Vector3Int.right;
        }
        else if (keyboard.spaceKey.wasPressedThisFrame)
        {
            turnManager.TryPlayerAction(
                Vector3Int.zero
            );

            return;
        }

        if (direction != Vector3Int.zero)
        {
            turnManager.TryPlayerAction(direction);
        }
    }

    private bool Pressed(KeyControl key)
    {
        return holdToMove
            ? key.isPressed
            : key.wasPressedThisFrame;
    }
}