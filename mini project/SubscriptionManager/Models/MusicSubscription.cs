using System.Text.Json.Serialization;

namespace SubscriptionManager.Models;

public sealed class MusicSubscription : Subscription
{
    private bool offlineListening;
    private int audioQualityKbps = 320;

    public bool OfflineListening
    {
        get => offlineListening;
        set
        {
            if (SetProperty(ref offlineListening, value))
                OnPropertyChanged(nameof(DisplayInfo));
        }
    }

    public int AudioQualityKbps
    {
        get => audioQualityKbps;
        set
        {
            if (SetProperty(ref audioQualityKbps, value))
                OnPropertyChanged(nameof(DisplayInfo));
        }
    }

    [JsonIgnore]
    public override string DisplayInfo =>
        $"{Platform} · {PlanType} · {AudioQualityKbps} кбіт/с · {(OfflineListening ? "офлайн" : "онлайн")}";
}
