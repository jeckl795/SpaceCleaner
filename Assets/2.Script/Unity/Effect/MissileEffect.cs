using SpaceCleaner.Core.Events;
using UnityEngine;

public class MissileEffect : WeaponEffect
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private ParticleSystem particleSystem;
    private bool exploded;

    public override void Play(WeaponEffectInfo info)
    {
        switch (info.EventType)
        {
            case WeaponEffectEventType.ProjectileLaunched:
            case WeaponEffectEventType.DeployablePlaced:
                particleSystem.Play();
                break;
            case WeaponEffectEventType.ProjectileHit:
            case WeaponEffectEventType.DeployableTriggered:
            case WeaponEffectEventType.AreaAttack:
                Explode(info);
                break;
            case WeaponEffectEventType.ProjectileExpired:
            case WeaponEffectEventType.DeployableExpired:
                spriteRenderer.enabled = false;
                particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                Destroy(gameObject, 0.1f);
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
        Destroy(gameObject, 1f);
    }
}
