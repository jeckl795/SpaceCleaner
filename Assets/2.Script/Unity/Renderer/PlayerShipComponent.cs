using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using SpaceCleaner.Core.Player;
using UnityEngine;

public class PlayerShipComponent : MonoBehaviour
{
    private const float laserDuration = 0.35f;
    private const float movementSmoothTime = 0.06f;

    private PlayerInstance instance;
    private PlayerSystem playerSystem;
    private Vector3 targetPosition;
    private Vector3 movementSmoothVelocity;
    private Position2D laserStartPosition;
    private Position2D laserTargetPosition;
    private int laserTargetMeteorId;
    private float laserTimer;
    private bool hasTargetPosition;

    public PlayerInstance Instance
    {
        get { return instance; }
        set
        {
            if (instance != null) instance.Updated -= OnInstanceUpdated;
            instance = value;
            if (instance != null) instance.Updated += OnInstanceUpdated;
            Refresh();
        }
    }

    public PlayerSystem System
    {
        get { return playerSystem; }
        set
        {
            if (playerSystem != null)
            {
                playerSystem.WeaponAttacked -= OnWeaponAttacked;
                playerSystem.GameCore.MeteorDestroyed -= OnTargetMeteorDestroyed;
            }
            playerSystem = value;
            if (playerSystem != null)
            {
                playerSystem.WeaponAttacked += OnWeaponAttacked;
                playerSystem.GameCore.MeteorDestroyed += OnTargetMeteorDestroyed;
            }
        }
    }

    private void Update()
    {
        if (hasTargetPosition)
        {
            transform.position = Vector3.SmoothDamp(
                transform.position,
                targetPosition,
                ref movementSmoothVelocity,
                movementSmoothTime);
        }

        if (instance != null)
        {
            transform.rotation = Quaternion.Euler(0f, 0f, instance.FacingAngleDegrees);
        }

        if (laserTimer > 0f) laserTimer -= Time.deltaTime;
    }

    private void OnDestroy()
    {
        if (instance != null) instance.Updated -= OnInstanceUpdated;
        if (playerSystem != null)
        {
            playerSystem.WeaponAttacked -= OnWeaponAttacked;
            playerSystem.GameCore.MeteorDestroyed -= OnTargetMeteorDestroyed;
        }
    }

    private void OnWeaponAttacked(PlayerAttackEventArgs args)
    {
        laserStartPosition = args.PlayerPosition;
        laserTargetPosition = args.MeteorPosition;
        laserTargetMeteorId = args.MeteorId;
        laserTimer = laserDuration;
    }

    private void OnTargetMeteorDestroyed(MeteorDestroyedEventArgs args)
    {
        if (laserTimer > 0f && args.MeteorId == laserTargetMeteorId)
        {
            laserTimer = 0f;
        }
    }

    private void OnInstanceUpdated(PlayerInstance updatedInstance)
    {
        if (updatedInstance != instance) return;
        Refresh();
    }

    private void OnDrawGizmos()
    {
        if (laserTimer <= 0f) return;

        Gizmos.color = Color.red;
        Gizmos.DrawLine(ToVector3(laserStartPosition), ToVector3(laserTargetPosition));
    }

    private void Refresh()
    {
        if (instance == null) return;

        targetPosition = new Vector3(instance.Position.X, instance.Position.Y, 0f);
        hasTargetPosition = true;
    }

    public void ResetPosition()
    {
        if (instance == null) return;

        Refresh();
        transform.position = targetPosition;
        transform.rotation = Quaternion.Euler(0f, 0f, instance.FacingAngleDegrees);
        movementSmoothVelocity = Vector3.zero;
        laserTimer = 0f;
    }

    private static Vector3 ToVector3(Position2D position) => new Vector3(position.X, position.Y, 0f);
}
