using SpaceCleaner.Core;
using SpaceCleaner.Core.Map;
using UnityEngine;
using UnityEngine.UI;

[AddComponentMenu("Space Cleaner/UI/Mini Map Graphic")]
public sealed class MiniMapGraphic : MaskableGraphic
{
    private static readonly Vector2[] DotDirections =
    {
        new Vector2(1f, 0f),
        new Vector2(0.7071068f, 0.7071068f),
        new Vector2(0f, 1f),
        new Vector2(-0.7071068f, 0.7071068f),
        new Vector2(-1f, 0f),
        new Vector2(-0.7071068f, -0.7071068f),
        new Vector2(0f, -1f),
        new Vector2(0.7071068f, -0.7071068f)
    };

    [SerializeField, Min(0.02f)] private float updateInterval = 0.05f;
    [SerializeField, Min(0f)] private float worldPadding = 3f;
    [SerializeField, Min(0.5f)] private float meteorDotSize = 2f;
    [SerializeField, Min(0.5f)] private float gravityDotSize = 7f;
    [SerializeField, Min(0.5f)] private float playerDotSize = 5f;
    [SerializeField] private Color meteorColor = new Color(0.76f, 0.81f, 0.88f, 1f);
    [SerializeField] private Color gravityColor = new Color(1f, 0.58f, 0.18f, 1f);
    [SerializeField] private Color playerColor = new Color(0.28f, 0.88f, 1f, 1f);

    private GameCore core;
    private float refreshTimer;

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    public void Initialize(GameCore gameCore)
    {
        if (gameCore == null)
        {
            Debug.LogError("MiniMapGraphic requires a GameCore.", this);
            return;
        }

        core = gameCore;
        refreshTimer = updateInterval;
        SetVerticesDirty();
    }

    private void LateUpdate()
    {
        if (core == null) return;

        refreshTimer += Time.deltaTime;
        if (refreshTimer < updateInterval) return;

        refreshTimer = 0f;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vertexHelper)
    {
        vertexHelper.Clear();
        if (core == null) return;

        Rect rect = rectTransform.rect;
        float diameter = Mathf.Min(rect.width, rect.height);
        if (diameter <= 0f) return;

        Position2D gravityPosition = core.LevelSystem.LevelData.GravityFieldPosition;
        float worldRadius = Mathf.Max(
            core.LevelSystem.LevelData.BaseGenerationSettings.MaxOrbitRadius + worldPadding,
            0.01f);
        float pixelsPerWorldUnit = diameter / (worldRadius * 2f);

        for (int i = 0; i < core.MeteorSystem.MeteorCount; i++)
        {
            MeteorInstance meteor = core.MeteorSystem.GetMeteor(i);
            if (meteor.IsDestroyed) continue;

            AddDot(
                vertexHelper,
                ToMapPosition(meteor.Position, gravityPosition, rect, pixelsPerWorldUnit, meteorDotSize),
                meteorDotSize,
                meteorColor);
        }

        AddDot(
            vertexHelper,
            ToMapPosition(gravityPosition, gravityPosition, rect, pixelsPerWorldUnit, gravityDotSize),
            gravityDotSize,
            gravityColor);
        AddDot(
            vertexHelper,
            ToMapPosition(
                core.PlayerSystem.PlayerInstance.Position,
                gravityPosition,
                rect,
                pixelsPerWorldUnit,
                playerDotSize),
            playerDotSize,
            playerColor);
    }

    private static Vector2 ToMapPosition(
        Position2D position,
        Position2D center,
        Rect rect,
        float pixelsPerWorldUnit,
        float dotSize)
    {
        float halfDotSize = dotSize * 0.5f;
        float minX = rect.xMin + halfDotSize;
        float maxX = rect.xMax - halfDotSize;
        float minY = rect.yMin + halfDotSize;
        float maxY = rect.yMax - halfDotSize;

        float x = rect.center.x + (position.X - center.X) * pixelsPerWorldUnit;
        float y = rect.center.y + (position.Y - center.Y) * pixelsPerWorldUnit;
        return new Vector2(
            Mathf.Clamp(x, minX, maxX),
            Mathf.Clamp(y, minY, maxY));
    }

    private static void AddDot(VertexHelper vertexHelper, Vector2 center, float size, Color dotColor)
    {
        float radius = size * 0.5f;
        int centerVertex = vertexHelper.currentVertCount;
        UIVertex vertex = UIVertex.simpleVert;
        vertex.color = dotColor;
        vertex.position = center;
        vertexHelper.AddVert(vertex);

        for (int i = 0; i < DotDirections.Length; i++)
        {
            Vector2 point = center + DotDirections[i] * radius;
            vertex.position = point;
            vertexHelper.AddVert(vertex);
        }

        for (int i = 0; i < DotDirections.Length; i++)
        {
            int currentVertex = centerVertex + 1 + i;
            int nextVertex = centerVertex + 1 + (i + 1) % DotDirections.Length;
            vertexHelper.AddTriangle(centerVertex, currentVertex, nextVertex);
        }
    }
}
