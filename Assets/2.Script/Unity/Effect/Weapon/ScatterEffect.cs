using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using UnityEngine;

public sealed class ScatterEffect : WeaponEffect
{
    [SerializeField] private LineRenderer[] pellets;

    public override void Play(WeaponEffectInfo info)
    {
        if (info.EventType != WeaponEffectEventType.LightningAttack ||
            info.AttackInfo == null)
        {
            Release();
            return;
        }

        WeaponChainLinkInfo[] hits = info.AttackInfo.ChainLinks;
        if (pellets == null || hits.Length > pellets.Length)
        {
            int availablePelletCount = pellets == null ? 0 : pellets.Length;
            Debug.LogError(
                "ScatterEffect prefab has " + availablePelletCount +
                " pellet trails but the attack requires " + hits.Length + ".",
                this);
            Release();
            return;
        }

        for (int i = 0; i < hits.Length; i++)
        {
            DrawPellet(pellets[i], hits[i].FromPosition, hits[i].ToPosition);
        }

        for (int i = hits.Length; i < pellets.Length; i++) pellets[i].enabled = false;
        Release(0.14f);
    }

    private static void DrawPellet(LineRenderer line, Position2D from, Position2D to)
    {
        line.enabled = true;
        line.SetPosition(0, new Vector3(from.X, from.Y, 0f));
        line.SetPosition(1, new Vector3(to.X, to.Y, 0f));
    }
}
