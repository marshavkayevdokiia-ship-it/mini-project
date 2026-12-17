using System.Text.Json.Serialization;

namespace SubscriptionManager.Models;

public sealed class CloudSubscription : Subscription
{
    private int storageGb = 50;
    private bool includesSharing;

    public int StorageGb
    {
        get => storageGb;
        set
        {
            if (SetProperty(ref storageGb, value))
                OnPropertyChanged(nameof(DisplayInfo));
        }
    }

    public bool IncludesSharing
    {
        get => includesSharing;
        set
        {
            if (SetProperty(ref includesSharing, value))
                OnPropertyChanged(nameof(DisplayInfo));
        }
    }

    [JsonIgnore]
    public override string DisplayInfo =>
        $"{Platform} · {PlanType} · {StorageGb} ГБ · {(IncludesSharing ? "спільний доступ" : "особистий")}";
}
