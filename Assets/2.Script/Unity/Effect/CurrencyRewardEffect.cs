using System;
using TMPro;
using UnityEngine;

public sealed class CurrencyRewardEffect : MonoBehaviour
{
    [SerializeField] private TMP_Text rewardText;
    [SerializeField, Min(0.1f)] private float duration = 0.9f;
    [SerializeField, Min(0f)] private float riseDistance = 70f;

    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Vector2 startPosition;
    private float elapsedTime;
    private Action<CurrencyRewardEffect> release;

    public void Initialize(Action<CurrencyRewardEffect> onRelease) => release = onRelease;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (rectTransform == null || canvasGroup == null || rewardText == null || duration <= 0f)
        {
            Debug.LogError("Assign the effect text and CanvasGroup, and set a positive duration.", this);
            enabled = false;
        }
    }

    public void Play(long reward, Vector2 position)
    {
        if (!enabled) return;

        rewardText.text = "+" + reward.ToStringKMB();
        rectTransform.anchoredPosition = position;
        startPosition = position;
        elapsedTime = 0f;
        canvasGroup.alpha = 1f;
    }

    private void Update()
    {
        elapsedTime += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsedTime / duration);
        rectTransform.anchoredPosition = startPosition + Vector2.up * (riseDistance * progress);
        canvasGroup.alpha = 1f - progress;

        if (progress >= 1f)
        {
            if (release != null) release(this);
            else Debug.LogError("Currency effect pool is not initialized.", this);
        }
    }
}
