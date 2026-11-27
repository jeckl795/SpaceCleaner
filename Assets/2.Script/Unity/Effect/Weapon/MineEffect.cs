using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using UnityEngine;

public sealed class MineEffect : WeaponEffect
{
    private const int RingSegmentCount = 32;

    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private ParticleSystem explosion;
    [SerializeField] private LineRenderer blastRing;
    private Position2D center;
    private float blastRadius;
    private float blastTime;
    private bool exploding;
    private Vector3 baseScale;

    private void Awake() => baseScale = transform.localScale;

    public override void ResetEffect()
    {
        exploding = false;
        transform.localScale = baseScale;
        blastTime = 0f;
        spriteRenderer.enabled = true;
        blastRing.enabled = false;
        explosion.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void Update()
    {
        if (!exploding)
        {
            transform.Rotate(0f, 0f, 120f * Time.deltaTime);
            return;
        }

        blastTime += Time.deltaTime;
        float progress = Mathf.Clamp01(blastTime / 0.32f);
        DrawRing(blastRadius * progress);
        blastRing.startColor = new Color(1f, 0.45f, 0.08f, 1f - progress);
        if (progress >= 1f) blastRing.enabled = false;
    }

    public override void Play(WeaponEffectInfo info)
    {
        switch (info.EventType)
        {
            case WeaponEffectEventType.ProjectileLaunched:
                transform.localScale = baseScale * 0.35f;
                spriteRenderer.enabled = true;
                blastRing.enabled = false;
                break;
            case WeaponEffectEventType.ProjectileHit:
            case WeaponEffectEventType.ProjectileExpired:
                Release();
                break;
            case WeaponEffectEventType.DeployablePlaced:
                spriteRenderer.enabled = true;
                blastRing.enabled = false;
                break;
            case WeaponEffectEventType.DeployableTriggered:
                BeginExplosion(info);
                break;
            case WeaponEffectEventType.DeployableExpired:
                Release();
                break;
        }
    }

    private void BeginExplosion(WeaponEffectInfo info)
    {
        spriteRenderer.enabled = false;
        center = info.Position;
        blastRadius = info.AttackInfo == null
            ? 1f
            : info.AttackInfo.ExplosionRadius;
        blastTime = 0f;
        exploding = true;
        blastRing.enabled = blastRadius > 0f;
        blastRing.startColor = new Color(1f, 0.45f, 0.08f, 1f);

        ParticleSystem.MainModule main = explosion.main;
        main.startSpeed = Mathf.Max(1f, blastRadius * 2f);
        explosion.transform.position = new Vector3(center.X, center.Y, 0f);
        explosion.Play();
        explosion.Emit(32);
        Release(0.8f);
    }

    private void DrawRing(float radius)
    {
        for (int i = 0; i < RingSegmentCount; i++)
        {
            float angle = Mathf.PI * 2f * i / RingSegmentCount;
            blastRing.SetPosition(i, new Vector3(
                center.X + Mathf.Cos(angle) * radius,
                center.Y + Mathf.Sin(angle) * radius,
                0f));
        }
    }

}
