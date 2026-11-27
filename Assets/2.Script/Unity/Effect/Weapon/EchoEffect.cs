using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using UnityEngine;

public sealed class EchoEffect : WeaponEffect
{
    private const int RingSegmentCount = 40;

    [SerializeField] private SpriteRenderer charge;
    [SerializeField] private ParticleSystem detonation;
    [SerializeField] private LineRenderer echoRing;
    private Position2D center;
    private float maxRadius;
    private float pulseTime;
    private float ringTime;
    private bool detonating;
    private Vector3 baseScale;

    private void Awake()
    {
        baseScale = transform.localScale;
    }

    public override void ResetEffect()
    {
        detonating = false;
        pulseTime = 0f;
        ringTime = 0f;
        transform.localScale = baseScale;
        charge.enabled = true;
        echoRing.enabled = false;
        detonation.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void Update()
    {
        if (!detonating)
        {
            pulseTime += Time.deltaTime * 6f;
            float scale = 1f + Mathf.Sin(pulseTime) * 0.13f;
            transform.localScale = baseScale * scale;
            return;
        }

        ringTime += Time.deltaTime;
        float progress = Mathf.Clamp01(ringTime / 0.38f);
        DrawRing(maxRadius * progress);
        echoRing.startColor = new Color(0.75f, 0.35f, 1f, 1f - progress);
        if (progress >= 1f) echoRing.enabled = false;
    }

    public override void Play(WeaponEffectInfo info)
    {
        switch (info.EventType)
        {
            case WeaponEffectEventType.DeployablePlaced:
                charge.enabled = true;
                echoRing.enabled = false;
                break;
            case WeaponEffectEventType.DeployableTriggered:
                Detonate(info);
                break;
            case WeaponEffectEventType.DeployableExpired:
                Release();
                break;
        }
    }

    private void Detonate(WeaponEffectInfo info)
    {
        charge.enabled = false;
        center = info.Position;
        maxRadius = info.AttackInfo == null
            ? 1f
            : info.AttackInfo.ExplosionRadius;
        ringTime = 0f;
        detonating = true;
        echoRing.enabled = maxRadius > 0f;
        echoRing.startColor = new Color(0.75f, 0.35f, 1f, 1f);
        detonation.transform.position = new Vector3(center.X, center.Y, 0f);
        detonation.Play();
        int hitCount = info.AttackInfo == null ? 0 : info.AttackInfo.HitMeteors.Length;
        detonation.Emit(Mathf.Clamp(20 + hitCount * 3, 20, 56));
        Release(0.9f);
    }

    private void DrawRing(float radius)
    {
        for (int i = 0; i < RingSegmentCount; i++)
        {
            float angle = Mathf.PI * 2f * i / RingSegmentCount;
            echoRing.SetPosition(i, new Vector3(
                center.X + Mathf.Cos(angle) * radius,
                center.Y + Mathf.Sin(angle) * radius,
                0f));
        }
    }

}
