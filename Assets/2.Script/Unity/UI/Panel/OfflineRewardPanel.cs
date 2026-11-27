using TMPro;
using UnityEngine;

public sealed class OfflineRewardPanel : BasePanel
{
    [SerializeField] private TMP_Text amountText;

    public void Open(long amount)
    {
        amountText.text = amount.ToStringKMB();
        transform.SetAsLastSibling();
        base.Open();
    }
}
