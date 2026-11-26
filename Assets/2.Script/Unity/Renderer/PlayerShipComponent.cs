using SpaceCleaner.Core.Player;
using UnityEngine;

public class PlayerShipComponent : MonoBehaviour
{
    private const float movementSmoothTime = 0.06f;

    private PlayerInstance instance;
    private Vector3 targetPosition;
    private Vector3 movementSmoothVelocity;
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
    }

    private void OnDestroy()
    {
        if (instance != null) instance.Updated -= OnInstanceUpdated;
    }

    private void OnInstanceUpdated(PlayerInstance updatedInstance)
    {
        if (updatedInstance != instance) return;
        Refresh();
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
    }
}
