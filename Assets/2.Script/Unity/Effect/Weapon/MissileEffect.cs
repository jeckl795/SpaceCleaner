using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using UnityEngine;

public class MissileEffect : WeaponEffect
{
    private const int RingSegmentCount = 32;

    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private ParticleSystem particleSystem;
    [SerializeField] private LineRenderer blastRing;

    private Position2D explosionCenter;
    private float explosionRadius;
    private float explosionTime;
    private bool exploded;
    private bool initialLoop;
    private ParticleSystem.MinMaxCurve initialLifetime;
    private ParticleSystem.MinMaxCurve initialSpeed;
    private ParticleSystem.MinMaxCurve initialSize;
    private bool initialEmissionEnabled;
    private ParticleSystem.MinMaxCurve initialEmissionRate;
    private ParticleSystemShapeType initialShape;
    private float initialShapeRadius;

    private void Awake()
    {
        var main = particleSystem.main;
        initialLoop = main.loop;
        initialLifetime = main.startLifetime;
        initialSpeed = main.startSpeed;
        initialSize = main.startSize;
        var emission = particleSystem.emission;
        initialEmissionEnabled = emission.enabled;
        initialEmissionRate = emission.rateOverTime;
        var shape = particleSystem.shape;
        initialShape = shape.shapeType;
        initialShapeRadius = shape.radius;
    }

    public override void ResetEffect()
    {
        exploded = false;
        explosionTime = 0f;
        spriteRenderer.enabled = true;
        blastRing.enabled = false;
        particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particleSystem.main;
        main.loop = initialLoop;
        main.startLifetime = initialLifetime;
        main.startSpeed = initialSpeed;
        main.startSize = initialSize;
        var emission = particleSystem.emission;
        emission.enabled = initialEmissionEnabled;
        emission.rateOverTime = initialEmissionRate;
        var shape = particleSystem.shape;
        shape.shapeType = initialShape;
        shape.radius = initialShapeRadius;
    }

    private void Update()
    {
        if (!exploded || !blastRing.enabled) return;

        explosionTime += Time.deltaTime;
        float progress = Mathf.Clamp01(explosionTime / 0.32f);
        DrawRing(explosionRadius * progress);
        blastRing.startColor = new Color(1f, 0.45f, 0.08f, 1f - progress);
        if (progress >= 1f) blastRing.enabled = false;
    }

    public override void Play(WeaponEffectInfo info)
    {
        switch (info.EventType)
        {
            case WeaponEffectEventType.ProjectileLaunched:
            case WeaponEffectEventType.DeployablePlaced:
                blastRing.enabled = false;
                particleSystem.Play();
                break;
            case WeaponEffectEventType.ProjectileMoved:
                if (info.AttackInfo != null) particleSystem.Emit(8);
                break;
            case WeaponEffectEventType.ProjectileHit:
            case WeaponEffectEventType.DeployableTriggered:
            case WeaponEffectEventType.AreaAttack:
                Explode(info);
                break;
            case WeaponEffectEventType.ProjectileExpired:
            case WeaponEffectEventType.DeployableExpired:
                spriteRenderer.enabled = false;
                blastRing.enabled = false;
                particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                Release(0.1f);
                break;
        }
    }

    private void Explode(WeaponEffectInfo info)
    {
        if (exploded) return;
        exploded = true;
        spriteRenderer.enabled = false;
        particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        float radius = 0.5f;
        int particleCount = 24;
        if (info.AttackInfo != null)
        {
            radius = Mathf.Max(info.AttackInfo.ExplosionRadius, info.AttackInfo.AreaRadius);
            particleCount += info.AttackInfo.HitMeteors.Length * 4;
        }

        explosionCenter = info.Position;
        explosionRadius = radius;
        explosionTime = 0f;
        blastRing.enabled = explosionRadius > 0f;
        if (blastRing.enabled)
        {
            blastRing.startColor = new Color(1f, 0.45f, 0.08f, 1f);
            DrawRing(0f);
        }

        ParticleSystem.MainModule main = particleSystem.main;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startSpeed = Mathf.Max(0.5f, radius * 2f);
        main.startSize = Mathf.Max(0.06f, radius * 0.12f);

        ParticleSystem.EmissionModule emission = particleSystem.emission;
        emission.rateOverTime = 0f;
        emission.enabled = false;

        ParticleSystem.ShapeModule shape = particleSystem.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = Mathf.Max(0.05f, radius * 0.15f);

        particleSystem.Play();
        particleSystem.Emit(particleCount);
        Release(1f);
    }

    private void DrawRing(float radius)
    {
        for (int i = 0; i < RingSegmentCount; i++)
        {
            float angle = Mathf.PI * 2f * i / RingSegmentCount;
            blastRing.SetPosition(i, new Vector3(
                explosionCenter.X + Mathf.Cos(angle) * radius,
                explosionCenter.Y + Mathf.Sin(angle) * radius,
                0f));
        }
    }
}
