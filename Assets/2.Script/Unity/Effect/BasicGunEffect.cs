using SpaceCleaner.Core.Events;
using UnityEngine;

public class BasicGunEffect : WeaponEffect
{
    [SerializeField] private SpriteRenderer spriteRenderer;

    public override void Play(WeaponEffectInfo info)
    {
        if (info.EventType == WeaponEffectEventType.ProjectileHit ||
            info.EventType == WeaponEffectEventType.ProjectileExpired)
        {
            Destroy(gameObject);
        }
    }
}
