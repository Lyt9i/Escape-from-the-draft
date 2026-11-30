using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;

public class SwipeInput : MonoBehaviour
{
    [SerializeField] private ShiftPuzzleGame game;
    [SerializeField] private float minimumSwipePixels = 30f;

    private Vector2 pointerStart;
    private bool pointerActive;
    private readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    private void Awake()
    {
        if (game == null)
            game = GetComponent<ShiftPuzzleGame>();
    }

    private void Update()
    {
        if (game == null || !game.CanAcceptInput)
        {
            pointerActive = false;
            return;
        }

        if (Touchscreen.current != null)
        {
            var touch = Touchscreen.current.primaryTouch;

            if (touch.press.wasPressedThisFrame)
            {
                BeginSwipe(touch.position.ReadValue());
            }

            if (touch.press.wasReleasedThisFrame)
                TrySendSwipe(touch.position.ReadValue());

            if (touch.press.isPressed)
                return;
        }

        if (Mouse.current == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            BeginSwipe(Mouse.current.position.ReadValue());
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame)
            TrySendSwipe(Mouse.current.position.ReadValue());
    }

    private void BeginSwipe(Vector2 position)
    {
        pointerActive = false;
        if (EventSystem.current != null)
        {
            var pointer = new PointerEventData(EventSystem.current) { position = position };
            EventSystem.current.RaycastAll(pointer, uiHits);
            foreach (RaycastResult hit in uiHits)
                if (hit.gameObject.GetComponentInParent<Button>() != null)
                    return;
        }
        pointerStart = position;
        pointerActive = true;
        game.SelectCell(position);
    }

    private void TrySendSwipe(Vector2 pointerEnd)
    {
        if (!pointerActive)
            return;

        pointerActive = false;
        if ((pointerEnd - pointerStart).sqrMagnitude <
            minimumSwipePixels * minimumSwipePixels)
        {
            return;
        }

        game.TryShiftFromSwipe(pointerStart, pointerEnd);
    }
}
