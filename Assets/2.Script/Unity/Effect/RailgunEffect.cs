using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using UnityEngine;

public sealed class RailgunEffect : WeaponEffect
{
    [SerializeField] private LineRenderer outerBeam;
    [SerializeField] private LineRenderer coreBeam;

    public override void Play(WeaponEffectInfo info)
    {
        if (info.EventType != WeaponEffectEventType.LightningAttack) return;

        DrawBeam(outerBeam, info.Position, info.TargetPosition);
        DrawBeam(coreBeam, info.Position, info.TargetPosition);
        Destroy(gameObject, 0.16f);
    }

    private static void DrawBeam(LineRenderer line, Position2D from, Position2D to)
    {
        line.SetPosition(0, new Vector3(from.X, from.Y, 0f));
        line.SetPosition(1, new Vector3(to.X, to.Y, 0f));
    }

}
