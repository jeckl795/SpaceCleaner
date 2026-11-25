using System.Collections.Generic;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using UnityEngine;

public class LightningEffect : WeaponEffect
{
    private static Material lineMaterial;
    private readonly List<LineRenderer> lines = new List<LineRenderer>();

    private void Awake()
    {
        CreateLineRenderer(gameObject);
    }

    public override void Play(WeaponEffectInfo info)
    {
        if (info.EventType != WeaponEffectEventType.LightningAttack) return;

        DrawLine(0, info.Position, info.TargetPosition);
        if (info.AttackInfo != null)
        {
            DrawChain(info.AttackInfo.ChainLinks, 1);
        }

        Destroy(gameObject, 0.2f);
    }

    private void DrawChain(WeaponChainLinkInfo[] chainLinks, int firstLineIndex)
    {
        EnsureLineCount(chainLinks.Length + firstLineIndex);
        for (int i = 0; i < chainLinks.Length; i++)
        {
            DrawLine(firstLineIndex + i, chainLinks[i].FromPosition, chainLinks[i].ToPosition);
        }

        for (int i = chainLinks.Length + firstLineIndex; i < lines.Count; i++)
        {
            lines[i].enabled = false;
        }
    }

    private void DrawLine(int index, Position2D from, Position2D to)
    {
        EnsureLineCount(index + 1);
        LineRenderer line = lines[index];
        line.enabled = true;
        line.positionCount = 2;
        line.SetPosition(0, new Vector3(from.X, from.Y, 0f));
        line.SetPosition(1, new Vector3(to.X, to.Y, 0f));
    }

    private void EnsureLineCount(int count)
    {
        while (lines.Count < count)
        {
            GameObject lineObject = lines.Count == 0
                ? gameObject
                : new GameObject("Chain Link");
            if (lineObject != gameObject) lineObject.transform.SetParent(transform, false);
            CreateLineRenderer(lineObject);
        }
    }

    private void CreateLineRenderer(GameObject lineObject)
    {
        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.startWidth = 0.05f;
        line.endWidth = 0.015f;
        line.numCapVertices = 4;
        line.sortingOrder = 10;
        line.startColor = new Color(0.45f, 0.9f, 1f);
        line.endColor = new Color(0.9f, 0.98f, 1f);
        line.sharedMaterial = GetLineMaterial();
        lines.Add(line);
    }

    private static Material GetLineMaterial()
    {
        if (lineMaterial == null)
        {
            lineMaterial = new Material(Shader.Find("Sprites/Default"));
            lineMaterial.name = "Lightning Effect Material";
        }

        return lineMaterial;
    }
}
