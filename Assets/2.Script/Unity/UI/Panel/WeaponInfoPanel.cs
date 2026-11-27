using SpaceCleaner.Core.Weapon;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class WeaponInfoPanel : BasePanel
{
    private static WeaponInfoPanel instance;
    public static WeaponInfoPanel Instance =>
        instance != null ? instance : instance = FindAnyObjectByType<WeaponInfoPanel>(FindObjectsInactive.Include);

    [SerializeField] private WeaponIcon weaponIcon;
    [SerializeField] private TMP_Text weaponNameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private GameObject awakeningLock;
    [SerializeField] private TMP_Text awakeningNameText;
    [SerializeField] private TMP_Text awakeningDescriptionText;
    [SerializeField] private Button closeButton;

    private void Awake() => closeButton.onClick.AddListener(Close);

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public void Open(WeaponType type)
    {
        var manager = GameManager.Instance;
        if (!manager.CanAcceptInput) return;

        var definition = manager.GetWeaponDefinition(type);
        if (definition == null) return;

        weaponIcon.SetWeapon(type);
        weaponNameText.text = definition.DisplayName;
        descriptionText.text = definition.Description;
        bool isAwakened = manager.Core.WeaponSystem.IsAwakened(type);
        awakeningLock.SetActive(!isAwakened);
        awakeningNameText.text = definition.AwakeningName;
        awakeningDescriptionText.text = definition.AwakeningDescription;
        base.Open();
    }
}
