using SpaceCleaner.Core.Events;
using UnityEngine;

public sealed class RicochetEffect : WeaponEffect
{
    [SerializeField] private SpriteRenderer orb;
    [SerializeField] private ParticleSystem trail;
    private int currentTargetId = -1;

    public override void ResetEffect()
    {
        currentTargetId = -1;
        orb.enabled = true;
        trail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    public override void Play(WeaponEffectInfo info)
    {
        switch (info.EventType)
        {
            case WeaponEffectEventType.ProjectileLaunched:
                currentTargetId = info.TargetMeteorId;
                orb.enabled = true;
                trail.Play();
                break;
            case WeaponEffectEventType.ProjectileMoved:
                if (currentTargetId != info.TargetMeteorId)
                {
                    currentTargetId = info.TargetMeteorId;
                    trail.Emit(12);
                }
                break;
            case WeaponEffectEventType.ProjectileHit:
                trail.Emit(24);
                orb.enabled = false;
                trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                Release(0.35f);
                break;
            case WeaponEffectEventType.ProjectileExpired:
                orb.enabled = false;
                trail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                Release();
                break;
        }
    }
}
