using SpaceCleaner.Core.Events;
using UnityEngine;

public class BasicGunEffect : WeaponEffect
{
    private void Awake()
    {
        SpriteRenderer spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = WhiteSprite;
        spriteRenderer.color = new Color(1f, 0.8f, 0.2f);
        spriteRenderer.sortingOrder = 2;
        transform.localScale = new Vector3(0.12f, 0.3f, 1f);
    }

    public override void Play(WeaponEffectInfo info)
    {
        if (info.EventType == WeaponEffectEventType.ProjectileHit ||
            info.EventType == WeaponEffectEventType.ProjectileExpired)
        {
            Destroy(gameObject);
        }
    }
}
