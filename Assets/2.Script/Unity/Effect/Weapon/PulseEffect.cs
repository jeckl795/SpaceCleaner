using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using UnityEngine;

public sealed class PulseEffect : WeaponEffect
{
    private const int SegmentCount = 48;

    [SerializeField] private LineRenderer ring;
    private Position2D center;
    private float radius;
    private float elapsed;
    private bool expanding;

    private void Update()
    {
        if (!expanding) return;

        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / 0.3f);
        DrawRing(radius * progress);
        ring.startColor = new Color(0.25f, 0.9f, 1f, 1f - progress);
        ring.endColor = new Color(1f, 1f, 1f, 1f - progress);

        if (progress >= 1f) Destroy(gameObject);
    }

    public override void Play(WeaponEffectInfo info)
    {
        if (info.EventType != WeaponEffectEventType.AreaAttack) return;

        center = info.Position;
        radius = info.AttackInfo == null ? 2f : info.AttackInfo.AreaRadius;
        elapsed = 0f;
        expanding = true;
        ring.enabled = true;
        DrawRing(0f);
    }

    private void DrawRing(float currentRadius)
    {
        for (int i = 0; i < SegmentCount; i++)
        {
            float angle = Mathf.PI * 2f * i / SegmentCount;
            ring.SetPosition(i, new Vector3(
                center.X + Mathf.Cos(angle) * currentRadius,
                center.Y + Mathf.Sin(angle) * currentRadius,
                0f));
        }
    }

}
