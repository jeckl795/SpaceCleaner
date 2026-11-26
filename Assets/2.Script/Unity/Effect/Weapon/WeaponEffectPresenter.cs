using System;
using System.Collections.Generic;
using SpaceCleaner.Core;
using SpaceCleaner.Core.Events;
using UnityEngine;

public class WeaponEffectPresenter : MonoBehaviour
{
    private GameCore gameCore;
    private Transform effectContainer;
    private readonly Dictionary<string, WeaponDefinitionSO> definitions =
        new Dictionary<string, WeaponDefinitionSO>(StringComparer.Ordinal);
    private readonly Dictionary<int, WeaponEffect> projectileEffects = new Dictionary<int, WeaponEffect>();
    private readonly Dictionary<int, WeaponEffect> deployableEffects = new Dictionary<int, WeaponEffect>();

    public void Initialize(GameCore core, WeaponDefinitionSO[] weaponDefinitions)
    {
        Unsubscribe();
        definitions.Clear();
        ClearEffects();
        if (effectContainer == null)
        {
            effectContainer = new GameObject("Weapon Effects").transform;
            effectContainer.SetParent(transform, false);
        }
        gameCore = core;

        for (int i = 0; i < weaponDefinitions.Length; i++)
        {
            WeaponDefinitionSO definition = weaponDefinitions[i];
            definitions[definition.WeaponId] = definition;
        }

        gameCore.WeaponSystem.WeaponEffectTriggered += OnWeaponEffectTriggered;
        gameCore.PrestigeCompleted += ClearEffects;
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void OnWeaponEffectTriggered(WeaponEffectInfo info)
    {
        switch (info.EventType)
        {
            case WeaponEffectEventType.ProjectileLaunched:
                CreateTrackedEffect(projectileEffects, info);
                break;
            case WeaponEffectEventType.ProjectileMoved:
                UpdateTrackedEffect(projectileEffects, info);
                break;
            case WeaponEffectEventType.ProjectileHit:
            case WeaponEffectEventType.ProjectileExpired:
                FinishTrackedEffect(projectileEffects, info);
                break;
            case WeaponEffectEventType.DeployablePlaced:
                CreateTrackedEffect(deployableEffects, info);
                break;
            case WeaponEffectEventType.DeployableTriggered:
                FinishTrackedEffect(deployableEffects, info);
                break;
            case WeaponEffectEventType.DeployableExpired:
                FinishTrackedEffect(deployableEffects, info);
                break;
            case WeaponEffectEventType.AreaAttack:
            case WeaponEffectEventType.LightningAttack:
                PlayEffect(info);
                break;
        }
    }

    private void CreateTrackedEffect(Dictionary<int, WeaponEffect> effects, WeaponEffectInfo info)
    {
        WeaponEffect effect = CreateEffect(info);
        if (effect == null) return;

        effects[info.InstanceId] = effect;
        effect.Play(info);
    }

    private void UpdateTrackedEffect(Dictionary<int, WeaponEffect> effects, WeaponEffectInfo info)
    {
        WeaponEffect effect;
        if (!effects.TryGetValue(info.InstanceId, out effect) || effect == null) return;

        UpdateTransform(effect, info);
        effect.Play(info);
    }

    private void FinishTrackedEffect(Dictionary<int, WeaponEffect> effects, WeaponEffectInfo info)
    {
        WeaponEffect effect;
        if (!effects.TryGetValue(info.InstanceId, out effect)) return;

        effects.Remove(info.InstanceId);
        if (effect == null) return;

        UpdateTransform(effect, info);
        effect.Play(info);
    }

    private void PlayEffect(WeaponEffectInfo info)
    {
        WeaponEffect effect = CreateEffect(info);
        if (effect != null) effect.Play(info);
    }

    private WeaponEffect CreateEffect(WeaponEffectInfo info)
    {
        WeaponDefinitionSO definition = GetDefinition(info.WeaponId);
        if (definition == null || definition.WeaponEffectPrefab == null) return null;

        return Instantiate(
            definition.WeaponEffectPrefab,
            ToVector3(info.Position),
            GetRotation(info.DirectionX, info.DirectionY),
            effectContainer);
    }

    private WeaponDefinitionSO GetDefinition(string weaponId)
    {
        WeaponDefinitionSO definition;
        if (definitions.TryGetValue(weaponId, out definition)) return definition;

        Debug.LogError("No weapon definition found for id '" + weaponId + "'.", this);
        return null;
    }

    private static void UpdateTransform(WeaponEffect effect, WeaponEffectInfo info)
    {
        effect.transform.position = ToVector3(info.Position);
        effect.transform.rotation = GetRotation(info.DirectionX, info.DirectionY);
    }

    private static Quaternion GetRotation(float directionX, float directionY)
    {
        if (directionX == 0f && directionY == 0f) return Quaternion.identity;

        float angle = Mathf.Atan2(directionY, directionX) * Mathf.Rad2Deg - 90f;
        return Quaternion.Euler(0f, 0f, angle);
    }

    private static Vector3 ToVector3(Position2D position)
    {
        return new Vector3(position.X, position.Y, 0f);
    }

    private void Unsubscribe()
    {
        if (gameCore == null) return;

        gameCore.WeaponSystem.WeaponEffectTriggered -= OnWeaponEffectTriggered;
        gameCore.PrestigeCompleted -= ClearEffects;
        gameCore = null;
    }

    private void ClearEffects()
    {
        projectileEffects.Clear();
        deployableEffects.Clear();
        if (effectContainer == null) return;

        for (int i = effectContainer.childCount - 1; i >= 0; i--)
        {
            GameObject effect = effectContainer.GetChild(i).gameObject;
            effect.SetActive(false);
            Destroy(effect);
        }
    }
}
