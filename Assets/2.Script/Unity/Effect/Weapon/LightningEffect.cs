using System.Collections.Generic;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using UnityEngine;

public class LightningEffect : WeaponEffect
{
    [SerializeField] private LineRenderer[] lines;
    private readonly List<LineRenderer> extraLines = new List<LineRenderer>();

    public override void Play(WeaponEffectInfo info)
    {
        if (info.EventType != WeaponEffectEventType.LightningAttack) return;

        int chainCount = info.AttackInfo == null ? 0 : info.AttackInfo.ChainLinks.Length;
        int requiredLineCount = chainCount + 1;
        if (lines == null || lines.Length == 0 || lines[0] == null ||
            (requiredLineCount > lines.Length && (lines.Length < 2 || lines[1] == null)))
        {
            int availableLineCount = lines == null ? 0 : lines.Length;
            Debug.LogError(
                "LightningEffect prefab has " + availableLineCount +
                " line renderers but the attack requires " + requiredLineCount + ".",
                this);
            Release();
            return;
        }

        while (lines.Length + extraLines.Count < requiredLineCount)
            extraLines.Add(Instantiate(lines[1], lines[1].transform.parent));
        for (int i = 0; i < lines.Length; i++) lines[i].enabled = i < requiredLineCount;
        for (int i = 0; i < extraLines.Count; i++)
            extraLines[i].enabled = lines.Length + i < requiredLineCount;
        DrawLine(0, info.Position, info.TargetPosition);

        if (info.AttackInfo != null)
        {
            for (int i = 0; i < chainCount; i++)
            {
                DrawLine(
                    i + 1,
                    info.AttackInfo.ChainLinks[i].FromPosition,
                    info.AttackInfo.ChainLinks[i].ToPosition);
            }
        }

        Release(0.2f);
    }

    private void DrawLine(int index, Position2D from, Position2D to)
    {
        LineRenderer line = index < lines.Length ? lines[index] : extraLines[index - lines.Length];
        line.enabled = true;
        line.SetPosition(0, new Vector3(from.X, from.Y, 0f));
        line.SetPosition(1, new Vector3(to.X, to.Y, 0f));
    }
}
