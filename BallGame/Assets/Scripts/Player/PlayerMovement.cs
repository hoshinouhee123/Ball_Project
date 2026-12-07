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

    private void Update()
    {
        if (turnManager == null)
            return;

        if (!turnManager.CanAcceptInput)
            return;

        // 인벤토리가 열려 있으면 이동 불가
        if (inventoryUI != null &&
            inventoryUI.IsOpen)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        // 인벤토리를 여는 프레임에도 이동 방지
        if (keyboard.iKey.wasPressedThisFrame ||
            keyboard.tabKey.wasPressedThisFrame ||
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