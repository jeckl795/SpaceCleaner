using SpaceCleaner.Core.Events;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(ParticleSystem))]
public sealed class OrbitalBladeEffect : WeaponEffect
{
    [SerializeField] private SpriteRenderer blade;
    [SerializeField] private ParticleSystem sparks;

    public override void ResetEffect()
    {
        blade.enabled = true;
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void Update()
    {
        transform.Rotate(0f, 0f, 540f * Time.deltaTime);
    }

    public override void Play(WeaponEffectInfo info)
    {
        switch (info.EventType)
        {
            case WeaponEffectEventType.ProjectileLaunched:
                blade.enabled = true;
                sparks.Play();
                break;
            case WeaponEffectEventType.ProjectileMoved:
                if (info.AttackInfo != null) sparks.Emit(6);
                break;
            case WeaponEffectEventType.ProjectileExpired:
                blade.enabled = false;
                sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                Release();
                break;
        }
    }
}
