using System;
using System.Collections;
using SpaceCleaner.Core.Events;
using UnityEngine;

public abstract class WeaponEffect : MonoBehaviour
{
    private Action<WeaponEffect> release;

    public void Initialize(Action<WeaponEffect> onRelease) => release = onRelease;

    public virtual void ResetEffect() { }

    protected void Release()
    {
        if (release == null)
        {
            Debug.LogError("Weapon effect pool is not initialized.", this);
            return;
        }

        release(this);
    }

    protected void Release(float delay) => StartCoroutine(ReleaseAfter(delay));

    private IEnumerator ReleaseAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        Release();
    }

    public void StopRelease() => StopAllCoroutines();

    public abstract void Play(WeaponEffectInfo info);
}
