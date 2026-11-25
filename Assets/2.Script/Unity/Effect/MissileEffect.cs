using SpaceCleaner.Core.Events;
using UnityEngine;

public class MissileEffect : WeaponEffect
{
    private SpriteRenderer spriteRenderer;
    private ParticleSystem particleSystem;
    private bool exploded;

    private void Awake()
    {
        spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = WhiteSprite;
        spriteRenderer.color = new Color(1f, 0.25f, 0.08f);
        spriteRenderer.sortingOrder = 3;
        transform.localScale = new Vector3(0.16f, 0.42f, 1f);

        particleSystem = gameObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particleSystem.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.2f, 0.02f),
            new Color(1f, 0.85f, 0.15f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = particleSystem.emission;
        emission.rateOverTime = 18f;

        ParticleSystem.ShapeModule shape = particleSystem.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 12f;
        shape.radius = 0.02f;

        ParticleSystemRenderer particleRenderer = particleSystem.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sortingOrder = 2;
    }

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
