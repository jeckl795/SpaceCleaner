using SpaceCleaner.Core.Weapon;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class WeaponIcon : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private bool clickOpenInfoPanel = true;

    private WeaponType? weaponType;

    private void Awake() => iconImage.raycastTarget = clickOpenInfoPanel;

    public void SetWeapon(WeaponType? type)
    {
        weaponType = null;
        iconImage.sprite = null;
        if (!type.HasValue) return;

        var definition = GameManager.Instance.GetWeaponDefinition(type.Value);
        if (definition == null) return;
        if (definition.DisplayIcon == null)
            Debug.LogError("No icon assigned for weapon '" + definition.WeaponId + "'.", definition);

        weaponType = type;
        iconImage.sprite = definition.DisplayIcon;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!clickOpenInfoPanel || !weaponType.HasValue ||
            eventData.button != PointerEventData.InputButton.Left) return;

        WeaponInfoPanel.Instance.Open(weaponType.Value);
    }
}
