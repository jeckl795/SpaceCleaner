using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class RepeatButton : Button
{
    private const float RepeatDelay = 0.3f;
    private const float RepeatInterval = 0.1f;

    private Coroutine repeatRoutine;
    private bool isRepeated;

    public override void OnPointerDown(PointerEventData eventData)
    {
        base.OnPointerDown(eventData);
        if (eventData.button != PointerEventData.InputButton.Left || !IsActive() || !IsInteractable()) return;

        StopRepeat();
        isRepeated = false;
        repeatRoutine = StartCoroutine(RepeatRoutine());
    }

    public override void OnPointerUp(PointerEventData eventData)
    {
        base.OnPointerUp(eventData);
        StopRepeat();
    }

    public override void OnPointerExit(PointerEventData eventData)
    {
        base.OnPointerExit(eventData);
        StopRepeat();
    }

    public override void OnPointerClick(PointerEventData eventData)
    {
        if (isRepeated)
        {
            isRepeated = false;
            return;
        }

        base.OnPointerClick(eventData);
    }

    protected override void OnDisable()
    {
        StopRepeat();
        isRepeated = false;
        base.OnDisable();
    }

    private IEnumerator RepeatRoutine()
    {
        float delay = RepeatDelay;
        while (true)
        {
            yield return new WaitForSecondsRealtime(delay);
            delay = RepeatInterval;
            if (!IsActive() || !IsInteractable()) break;

            isRepeated = true;
            onClick.Invoke();
        }

        repeatRoutine = null;
    }

    private void StopRepeat()
    {
        if (repeatRoutine == null) return;

        StopCoroutine(repeatRoutine);
        repeatRoutine = null;
    }
}
