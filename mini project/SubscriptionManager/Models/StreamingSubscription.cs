using System.Text.Json.Serialization;

namespace SubscriptionManager.Models;

public sealed class StreamingSubscription : Subscription
{
    private int maxScreens = 1;
    private bool supports4K;
    private int familyMembers = 1;

    public int MaxScreens
    {
        get => maxScreens;
        set
        {
            if (SetProperty(ref maxScreens, value))
                OnPropertyChanged(nameof(DisplayInfo));
        }
    }

    public bool Supports4K
    {
        get => supports4K;
        set
        {
            if (SetProperty(ref supports4K, value))
                OnPropertyChanged(nameof(DisplayInfo));
        }
    }

    public int FamilyMembers { get => familyMembers; set => SetProperty(ref familyMembers, value); }

    [JsonIgnore]
    public override string DisplayInfo =>
        $"{Platform} · {PlanType} · до {MaxScreens} екранів · {(Supports4K ? "4K" : "HD")}";

    public decimal GetFamilyCostPerMember()
    {
        if (FamilyMembers <= 0)
            return GetFinalPrice();
        return decimal.Round(GetFinalPrice() / FamilyMembers, 2);
    }
}
