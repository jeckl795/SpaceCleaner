using SpaceCleaner.Core.Weapon;
using UnityEngine;

public sealed class AwakeningItem : MonoBehaviour
{
    [SerializeField] private GameObject randomBox;
    [SerializeField] private WeaponIcon weaponIcon;

    public void SetWeapon(WeaponType? type)
    {
        randomBox.SetActive(!type.HasValue);
        weaponIcon.gameObject.SetActive(type.HasValue);
        weaponIcon.SetWeapon(type);
    }
}
