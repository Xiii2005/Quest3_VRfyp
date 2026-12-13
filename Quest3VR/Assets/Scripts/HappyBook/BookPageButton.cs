using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class BookPageButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, ICancelHandler
{
    [SerializeField] private BookPageController controller;
    [SerializeField] private Button button;
    [SerializeField] private bool nextPage = true;

    private readonly Dictionary<int, int> acceptedPresses = new Dictionary<int, int>();
    private int releasedPointer = int.MinValue;

    public void OnPointerDown(PointerEventData eventData)
    {
        acceptedPresses.Remove(eventData.pointerId);
        releasedPointer = int.MinValue;
        if (eventData.button != PointerEventData.InputButton.Left || !controller || !button || !button.IsInteractable()) return;
        if (controller.CanTurn(nextPage ? 1 : -1)) acceptedPresses[eventData.pointerId] = controller.InputVersion;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) releasedPointer = eventData.pointerId;
    }

    public void Click()
    {
        int pointer = releasedPointer;
        releasedPointer = int.MinValue;
        if (!acceptedPresses.TryGetValue(pointer, out int version)) return;
        acceptedPresses.Remove(pointer);
        if (controller && version == controller.InputVersion) controller.TryTurn(nextPage ? 1 : -1);
    }

    public void OnCancel(BaseEventData eventData) { ClearPresses(); }
    private void OnDisable() { ClearPresses(); }
    private void ClearPresses()
    {
        acceptedPresses.Clear();
        releasedPointer = int.MinValue;
    }
}
