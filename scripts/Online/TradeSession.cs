using ArpgBase.Items;

namespace ArpgBase.Online;

public sealed class TradeSession(int partnerId)
{
    public const int MaximumOfferSize = 8;

    private readonly List<ItemInstance> _ownOffer = [];
    private List<ItemInstance> _partnerOffer = [];

    public int PartnerId => partnerId;
    public bool IsPartnerPresent { get; set; }
    public bool HasPartnerRefused { get; set; }
    public bool IsOwnConfirmed { get; private set; }
    public bool IsPartnerConfirmed { get; private set; }
    public bool IsSettling { get; private set; }
    public bool IsAgreed => IsPartnerPresent && IsOwnConfirmed && IsPartnerConfirmed;
    public bool CanConfirm => IsPartnerPresent && !IsOwnConfirmed && !IsSettling && !IsEmpty;
    public IReadOnlyList<ItemInstance> OwnOffer => _ownOffer;
    public IReadOnlyList<ItemInstance> PartnerOffer => _partnerOffer;

    private bool IsEmpty => _ownOffer.Count + _partnerOffer.Count == 0;

    public bool TryToggle(ItemInstance item)
    {
        if (IsSettling || (!_ownOffer.Contains(item) && _ownOffer.Count >= MaximumOfferSize))
        {
            return false;
        }

        if (!_ownOffer.Remove(item))
        {
            _ownOffer.Add(item);
        }

        ClearConfirmations();
        return true;
    }

    public bool RemoveMissing(IReadOnlyCollection<ItemInstance> availableItems)
    {
        if (_ownOffer.RemoveAll(item => !availableItems.Contains(item)) == 0)
        {
            return false;
        }

        ClearConfirmations();
        return true;
    }

    public void ReplacePartnerOffer(List<ItemInstance> items)
    {
        _partnerOffer = items;
        ClearConfirmations();
    }

    public void Confirm()
    {
        IsOwnConfirmed = true;
    }

    public void ConfirmPartner(string agreement)
    {
        IsPartnerConfirmed = agreement == DescribeAgreement(_partnerOffer, _ownOffer);
    }

    public string DescribeOwnAgreement() => DescribeAgreement(_ownOffer, _partnerOffer);

    public void BeginSettlement()
    {
        IsSettling = true;
    }

    public void Clear()
    {
        _ownOffer.Clear();
        _partnerOffer = [];
        IsSettling = false;
        HasPartnerRefused = false;
        ClearConfirmations();
    }

    private static string DescribeAgreement(IEnumerable<ItemInstance> given, IEnumerable<ItemInstance> received)
    {
        return $"{string.Join(",", given.Select(item => item.Id))}|{string.Join(",", received.Select(item => item.Id))}";
    }

    private void ClearConfirmations()
    {
        IsOwnConfirmed = false;
        IsPartnerConfirmed = false;
    }
}
