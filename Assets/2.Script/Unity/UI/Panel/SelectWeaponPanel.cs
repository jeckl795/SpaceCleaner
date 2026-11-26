using SpaceCleaner.Core;
using SpaceCleaner.Core.Weapon;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SelectWeaponPanel : BasePanel
{
    [SerializeField] private Button firstWeaponButton;
    [SerializeField] private Image firstWeaponIcon;
    [SerializeField] private TMP_Text firstWeaponNameText;
    [SerializeField] private TMP_Text firstWeaponDescriptionText;
    [SerializeField] private Button secondWeaponButton;
    [SerializeField] private Image secondWeaponIcon;
    [SerializeField] private TMP_Text secondWeaponNameText;
    [SerializeField] private TMP_Text secondWeaponDescriptionText;

    private GameCore core;
    private GameManager gameManager;
    private SelectRequest selectRequest;

    public void Initialize(GameCore gameCore, GameManager manager)
    {
        if (gameCore == null || manager == null)
        {
            Debug.LogError("GameCore and GameManager are required to initialize SelectWeaponPanel.", this);
            return;
        }

        Deinitialize();

        core = gameCore;
        gameManager = manager;
        core.WeaponSystem.SelectPopupOpened += OnSelectPopupOpened;
        core.PrestigeCompleted += OnPrestigeCompleted;
        Close();
        if (core.WeaponSystem.PendingSelectRequest != null)
            OnSelectPopupOpened(core.WeaponSystem.PendingSelectRequest);
    }

    public void Deinitialize()
    {
        if (core != null)
        {
            core.WeaponSystem.SelectPopupOpened -= OnSelectPopupOpened;
            core.PrestigeCompleted -= OnPrestigeCompleted;
        }

        core = null;
        gameManager = null;
        selectRequest = null;
    }

    private void Awake()
    {
        if (firstWeaponButton == null || firstWeaponIcon == null ||
            firstWeaponNameText == null || firstWeaponDescriptionText == null ||
            secondWeaponButton == null || secondWeaponIcon == null ||
            secondWeaponNameText == null || secondWeaponDescriptionText == null)
        {
            Debug.LogError("Assign all weapon selection UI references in the Inspector.", this);
            enabled = false;
            return;
        }

        firstWeaponButton.onClick.AddListener(OnClickFirstWeapon);
        secondWeaponButton.onClick.AddListener(OnClickSecondWeapon);
    }

    private void OnDestroy()
    {
        Deinitialize();
        if (firstWeaponButton != null) firstWeaponButton.onClick.RemoveListener(OnClickFirstWeapon);
        if (secondWeaponButton != null) secondWeaponButton.onClick.RemoveListener(OnClickSecondWeapon);
    }

    private void OnSelectPopupOpened(SelectRequest request)
    {
        if (request == null || request.Options.Count != 2)
        {
            Debug.LogError("Weapon selection requires exactly two options.", this);
            return;
        }

        selectRequest = request;
        Open();
        if (!enabled) return;

        SetWeaponInfo(
            request.Options[0],
            firstWeaponIcon,
            firstWeaponNameText,
            firstWeaponDescriptionText);
        SetWeaponInfo(
            request.Options[1],
            secondWeaponIcon,
            secondWeaponNameText,
            secondWeaponDescriptionText);
    }

    private void OnPrestigeCompleted()
    {
        selectRequest = null;
        Close();
    }

    private void OnClickFirstWeapon() => ChooseWeapon(0);

    private void OnClickSecondWeapon() => ChooseWeapon(1);

    private void ChooseWeapon(int optionIndex)
    {
        if (gameManager == null || !gameManager.CanAcceptInput || selectRequest == null) return;
        if (!selectRequest.Choose(optionIndex))
        {
            Debug.LogWarning("Unable to select the chosen weapon.", this);
            return;
        }

        selectRequest = null;
        Close();
    }

    private void SetWeaponInfo(
        IWeaponData weaponData,
        Image icon,
        TMP_Text nameText,
        TMP_Text descriptionText)
    {
        WeaponDefinitionSO definition = gameManager.GetWeaponDefinition(weaponData.Type);
        if (definition == null) return;

        if (definition.DisplayIcon == null)
        {
            Debug.LogError("No icon assigned for weapon '" + definition.WeaponId + "'.", definition);
        }

        icon.sprite = definition.DisplayIcon;
        nameText.text = weaponData.Common.DisplayName;
        descriptionText.text = definition.Description;
    }
}
