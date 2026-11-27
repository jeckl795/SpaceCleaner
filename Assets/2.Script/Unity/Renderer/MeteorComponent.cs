using System;
using SpaceCleaner.Core.Map;
using UnityEngine;
using System.Collections.Generic;
using Random = UnityEngine.Random;

public class MeteorComponent : MonoBehaviour
{
    private const float HitFlashDuration = 0.12f;
    private static readonly int HealthTintId = Shader.PropertyToID("_HealthTint");
    private static readonly int HealthTintStrengthId = Shader.PropertyToID("_HealthTintStrength");
    private static readonly int HitFlashId = Shader.PropertyToID("_HitFlash");

    [SerializeField]
    private List<Sprite> meteorSprites = new List<Sprite>();
    private MeteorInstance instance;
    private float rotationSpeed;
    private float pendingRotation;
    private float hitFlashTimeRemaining;
    private int lastKnownHealth;
    private bool destructionScheduled;
    private SpriteRenderer spriteRenderer;
    private MaterialPropertyBlock propertyBlock;
    private Action<MeteorComponent> release;

    public void Initialize(Action<MeteorComponent> onRelease) => release = onRelease;

    public MeteorInstance Instance
    {
        get { return instance; }
        set
        {
            if (instance != null) instance.Updated -= OnInstanceUpdated;
            instance = value;
            if (instance != null)
            {
                destructionScheduled = false;
                hitFlashTimeRemaining = 0f;
                pendingRotation = 0f;
                float rotationDirection = Random.value < 0.5f ? -1f : 1f;
                rotationSpeed = Random.Range(30f, 180f) * rotationDirection;
                transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                AssignRandomMeteorSprite();
                instance.Updated += OnInstanceUpdated;
                lastKnownHealth = instance.CurHP;
            }
            Refresh();
            ApplyVisualProperties();
        }
    }

    private void Awake()
    {
        if (!TryInitializeRenderer())
        {
            Debug.LogError("MeteorComponent requires a SpriteRenderer.", this);
            enabled = false;
            return;
        }

        Refresh();
        ApplyVisualProperties();
    }

    private void Update()
    {
        if (hitFlashTimeRemaining > 0f)
        {
            hitFlashTimeRemaining = Mathf.Max(0f, hitFlashTimeRemaining - Time.deltaTime);
            ApplyVisualProperties();
        }

        if (destructionScheduled)
        {
            if (hitFlashTimeRemaining <= 0f) release?.Invoke(this);
            return;
        }
        pendingRotation = (pendingRotation + rotationSpeed * Time.deltaTime) % 360f;
        if (spriteRenderer.isVisible) ApplyPendingRotation();
    }

    private void OnBecameVisible()
    {
        if (!destructionScheduled) ApplyPendingRotation();
    }

    private void ApplyPendingRotation()
    {
        if (pendingRotation == 0f) return;

        transform.Rotate(0f, 0f, pendingRotation);
        pendingRotation = 0f;
    }

    private void OnDestroy()
    {
        if (instance != null) instance.Updated -= OnInstanceUpdated;
    }

    private void OnInstanceUpdated(MeteorInstance updatedInstance)
    {
        if (updatedInstance != instance) return;

        bool healthChanged = updatedInstance.CurHP != lastKnownHealth;
        if (healthChanged)
        {
            if (updatedInstance.CurHP < lastKnownHealth)
            {
                hitFlashTimeRemaining = HitFlashDuration;
            }

            lastKnownHealth = updatedInstance.CurHP;
        }

        Refresh();
        if (healthChanged) ApplyVisualProperties();
        if (updatedInstance.IsDestroyed)
        {
            updatedInstance.Updated -= OnInstanceUpdated;
            instance = null;
        }
    }

    private void Refresh()
    {
        if (instance == null) return;

        transform.position = new Vector3(instance.Position.X, instance.Position.Y, 0f);
        if (instance.IsDestroyed && !destructionScheduled)
        {
            ApplyPendingRotation();
            destructionScheduled = true;
        }
    }

    private bool TryInitializeRenderer()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) return false;
        if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();
        return true;
    }

    private void AssignRandomMeteorSprite()
    {
        if (meteorSprites == null || meteorSprites.Count == 0)
        {
            spriteRenderer.sprite = null;
            return;
        }

        spriteRenderer.sprite = meteorSprites[Random.Range(0, meteorSprites.Count)];
    }

    private void ApplyVisualProperties()
    {
        if (instance == null || !TryInitializeRenderer()) return;

        spriteRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor(HealthTintId, Color.red);
        propertyBlock.SetFloat(HealthTintStrengthId, GetHealthTintStrength());
        propertyBlock.SetFloat(HitFlashId, hitFlashTimeRemaining / HitFlashDuration);
        spriteRenderer.SetPropertyBlock(propertyBlock);
    }

    private float GetHealthTintStrength()
    {
        float healthRatio = instance.CurHP / (float)instance.MaxHP;

        if (healthRatio >= 1f) return 0f;
        if (healthRatio >= 0.8f) return 0.2f;
        if (healthRatio >= 0.6f) return 0.4f;
        if (healthRatio >= 0.4f) return 0.6f;
        if (healthRatio >= 0.2f) return 0.8f;
        return 1f;
    }
}
