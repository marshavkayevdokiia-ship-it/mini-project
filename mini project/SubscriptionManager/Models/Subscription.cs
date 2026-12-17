using System;
using System.Globalization;
using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SubscriptionManager.Models;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(StreamingSubscription), "streaming")]
[JsonDerivedType(typeof(MusicSubscription), "music")]
[JsonDerivedType(typeof(CloudSubscription), "cloud")]
public abstract class Subscription : ObservableObject, IDiscountable
{
    private Guid id = Guid.NewGuid();
    private string platform = "";
    private string name = "";
    private string category = "Інше";
    private decimal basePrice;
    private string planType = "Щомісяця";
    private string userEmail = "";
    private DateTime renewalDate = DateTime.Today;
    private decimal discount;
    private bool isActive = true;
    private string accent = "#7C5CFC";
    private string paymentMethod = "";

    public Guid Id { get => id; set => SetProperty(ref id, value); }
    public string Platform
    {
        get => platform;
        set
        {
            if (SetProperty(ref platform, value))
                OnPropertyChanged(nameof(DisplayInfo));
        }
    }

    public string Name
    {
        get => name;
        set
        {
            if (SetProperty(ref name, value))
                OnPropertyChanged(nameof(Icon));
        }
    }

    public string Category { get => category; set => SetProperty(ref category, value); }

    public decimal BasePrice
    {
        get => basePrice;
        set
        {
            if (SetProperty(ref basePrice, value))
                NotifyPricingChanged();
        }
    }

    public string PlanType
    {
        get => planType;
        set
        {
            if (SetProperty(ref planType, value))
                OnPropertyChanged(nameof(DisplayInfo));
        }
    }

    public string UserEmail { get => userEmail; set => SetProperty(ref userEmail, value); }

    public DateTime RenewalDate
    {
        get => renewalDate;
        set
        {
            if (SetProperty(ref renewalDate, value))
                OnPropertyChanged(nameof(RenewalLabel));
        }
    }

    public decimal Discount
    {
        get => discount;
        set
        {
            if (SetProperty(ref discount, value))
            {
                NotifyPricingChanged();
                OnPropertyChanged(nameof(DiscountLabel));
            }
        }
    }

    public bool IsActive { get => isActive; set => SetProperty(ref isActive, value); }
    public string Accent { get => accent; set => SetProperty(ref accent, value); }
    public string PaymentMethod { get => paymentMethod; set => SetProperty(ref paymentMethod, value); }

    [JsonIgnore]
    public string Icon => string.IsNullOrWhiteSpace(Name) ? "?" : Name[..1].ToUpperInvariant();

    [JsonIgnore]
    public string RenewalLabel => RenewalDate.ToString("dd MMMM", CultureInfo.GetCultureInfo("uk-UA"));

    [JsonIgnore]
    public decimal FinalPrice => GetFinalPrice();

    [JsonIgnore]
    public string DiscountLabel => Discount > 0 ? $"Знижка {Discount:0.##}%" : "";

    [JsonIgnore]
    public decimal Price { get => BasePrice; set => BasePrice = value; }

    [JsonIgnore]
    public decimal DiscountPercent { get => Discount; set => Discount = value; }

    [JsonIgnore]
    public decimal DiscountedPrice => FinalPrice;

    [JsonIgnore]
    public string Cycle { get => PlanType; set => PlanType = value; }

    [JsonIgnore]
    public virtual string DisplayInfo => $"{Platform} · {PlanType}";

    public void ApplyDiscount(decimal percent)
    {
        if (percent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(percent), "Discount must be between 0 and 100 percent.");
        Discount = percent;
    }

    public virtual decimal GetFinalPrice() => decimal.Round(BasePrice * (100 - Discount) / 100, 2);

    public void Renew(int months) => Renew(months, PaymentMethod);

    public void Renew(int months, string method)
    {
        if (months <= 0)
            throw new ArgumentOutOfRangeException(nameof(months), "Renewal period must be positive.");

        RenewalDate = RenewalDate.AddMonths(months);
        PaymentMethod = method ?? "";
    }

    private void NotifyPricingChanged()
    {
        OnPropertyChanged(nameof(FinalPrice));
        OnPropertyChanged(nameof(DiscountedPrice));
    }
}
