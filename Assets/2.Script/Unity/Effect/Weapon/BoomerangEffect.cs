using SpaceCleaner.Core.Events;
using UnityEngine;

public sealed class BoomerangEffect : WeaponEffect
{
    [SerializeField] private SpriteRenderer disc;
    [SerializeField] private ParticleSystem trail;
    [SerializeField] private LineRenderer rim;

    public override void ResetEffect()
    {
        disc.enabled = true;
        rim.enabled = true;
        trail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void Update()
    {
        transform.Rotate(0f, 0f, 720f * Time.deltaTime);
    }

    public override void Play(WeaponEffectInfo info)
    {
        switch (info.EventType)
        {
            case WeaponEffectEventType.ProjectileLaunched:
                disc.enabled = true;
                rim.enabled = true;
                trail.Play();
                break;
            case WeaponEffectEventType.ProjectileMoved:
                if (info.AttackInfo != null) trail.Emit(8);
                break;
            case WeaponEffectEventType.ProjectileExpired:
                disc.enabled = false;
                rim.enabled = false;
                trail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                Release();
                break;
        }
    }

}
