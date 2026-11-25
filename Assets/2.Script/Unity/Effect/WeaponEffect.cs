using SpaceCleaner.Core.Events;
using UnityEngine;

public abstract class WeaponEffect : MonoBehaviour
{
    public abstract void Play(WeaponEffectInfo info);
}
