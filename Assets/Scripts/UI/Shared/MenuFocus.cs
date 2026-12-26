using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Opening a panel should not make its keyboard entry point look hovered.
internal sealed class MenuFocus
{
    private Button entry;
    private int openedFrame;

    public void Reset(Button button)
    {
        entry = button;
        openedFrame = Time.frameCount;
        EventSystem.current?.SetSelectedGameObject(null);
    }

    public void LateUpdate()
    {
        var events = EventSystem.current;
        if (events == null || events.currentInputModule is not InputSystemUIInputModule input ||
            Time.frameCount == openedFrame || entry == null || !entry.isActiveAndEnabled) return;

        var selected = events.currentSelectedGameObject;
        if (selected != null && selected.TryGetComponent<Button>(out _) &&
            (input.leftClick?.action?.WasReleasedThisFrame() == true ||
             input.point?.action?.WasPerformedThisFrame() == true))
        {
            events.SetSelectedGameObject(null);
        }

        if (events.currentSelectedGameObject == null && entry.IsInteractable() &&
            input.move?.action?.WasPerformedThisFrame() == true &&
            input.move.action.ReadValue<Vector2>().sqrMagnitude > 0.25f)
        {
            entry.Select();
        }
    }
}
