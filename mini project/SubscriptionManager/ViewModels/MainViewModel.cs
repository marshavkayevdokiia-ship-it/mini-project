using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SubscriptionManager.Models;

namespace SubscriptionManager.ViewModels;

public class MainViewModel : ViewModelBase
{
    private static readonly string DataDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SubscriptionManager");
    private static readonly string DataFile = Path.Combine(DataDirectory, "subscriptions.json");
    private static readonly string[] SupportedCycles = ["Щомісяця", "Щороку", "Щотижня"];
    private static readonly string[] SupportedSubscriptionTypes = ["Стримінг", "Музика", "Хмарне сховище"];
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private Subscription? editingSubscription;
    private string newName = "";
    private string newCategory = "Розваги";
    private decimal newPrice = 9.99m;
    private decimal newDiscountPercent;
    private string newCycle = "Щомісяця";
    private string newRenewalDate = DateTime.Today.AddMonths(1).ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
    private string newPlatform = "";
    private string newSubscriptionType = SupportedSubscriptionTypes[0];
    private string newUserEmail = "";
    private int newMaxScreens = 1;
    private bool newSupports4K;
    private int newFamilyMembers = 1;
    private bool newOfflineListening;
    private int newAudioQualityKbps = 320;
    private int newStorageGb = 50;
    private bool newIncludesSharing;
    private string searchText = "";
    private string selectedCategory = "Усі категорії";
    private Subscription? selectedSubscription;
    private string statusMessage = "";
    private bool isEditing;
    private bool isLoading;

    public ObservableCollection<Subscription> Subscriptions { get; } = [];
    public ObservableCollection<Subscription> VisibleSubscriptions { get; } = [];
    public string[] Categories { get; } =
        ["Усі категорії", "Розваги", "Музика", "Творчість", "Хмарне сховище", "Продуктивність", "Інше"];
    public string[] BillingCycles => SupportedCycles;
    public string[] SubscriptionTypes => SupportedSubscriptionTypes;

    public string NewName { get => newName; set => SetProperty(ref newName, value); }
    public string NewCategory { get => newCategory; set => SetProperty(ref newCategory, value); }
    public decimal NewPrice { get => newPrice; set => SetProperty(ref newPrice, value); }
    public decimal NewDiscountPercent { get => newDiscountPercent; set => SetProperty(ref newDiscountPercent, value); }
    public string NewCycle { get => newCycle; set => SetProperty(ref newCycle, value); }
    public string NewRenewalDate { get => newRenewalDate; set => SetProperty(ref newRenewalDate, value); }
    public string NewPlatform { get => newPlatform; set => SetProperty(ref newPlatform, value); }
    public string NewSubscriptionType
    {
        get => newSubscriptionType;
        set
        {
            if (!SetProperty(ref newSubscriptionType, value))
                return;
            OnPropertyChanged(nameof(IsStreamingType));
            OnPropertyChanged(nameof(IsMusicType));
            OnPropertyChanged(nameof(IsCloudType));
        }
    }
    public string NewUserEmail { get => newUserEmail; set => SetProperty(ref newUserEmail, value); }
    public int NewMaxScreens { get => newMaxScreens; set => SetProperty(ref newMaxScreens, value); }
    public bool NewSupports4K { get => newSupports4K; set => SetProperty(ref newSupports4K, value); }
    public int NewFamilyMembers { get => newFamilyMembers; set => SetProperty(ref newFamilyMembers, value); }
    public bool NewOfflineListening { get => newOfflineListening; set => SetProperty(ref newOfflineListening, value); }
    public int NewAudioQualityKbps { get => newAudioQualityKbps; set => SetProperty(ref newAudioQualityKbps, value); }
    public int NewStorageGb { get => newStorageGb; set => SetProperty(ref newStorageGb, value); }
    public bool NewIncludesSharing { get => newIncludesSharing; set => SetProperty(ref newIncludesSharing, value); }
    public string SearchText
    {
        get => searchText;
        set
        {
            if (SetProperty(ref searchText, value))
                RefreshVisibleSubscriptions();
        }
    }
    public string SelectedCategory
    {
        get => selectedCategory;
        set
        {
            if (SetProperty(ref selectedCategory, value))
                RefreshVisibleSubscriptions();
        }
    }
    public Subscription? SelectedSubscription
    {
        get => selectedSubscription;
        set
        {
            if (!SetProperty(ref selectedSubscription, value))
                return;
            if (value is null)
            {
                editingSubscription = null;
                IsEditing = false;
                return;
            }

            editingSubscription = value;
            NewName = value.Name;
            NewCategory = value.Category;
            NewPrice = value.Price;
            NewDiscountPercent = value.DiscountPercent;
            NewCycle = value.Cycle;
            NewRenewalDate = value.RenewalDate.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
            NewPlatform = value.Platform;
            NewUserEmail = value.UserEmail;
            NewSubscriptionType = value switch
            {
                MusicSubscription => SupportedSubscriptionTypes[1],
                CloudSubscription => SupportedSubscriptionTypes[2],
                _ => SupportedSubscriptionTypes[0]
            };
            NewMaxScreens = value is StreamingSubscription streaming ? streaming.MaxScreens : 1;
            NewSupports4K = value is StreamingSubscription streaming4K && streaming4K.Supports4K;
            NewFamilyMembers = value is StreamingSubscription family ? family.FamilyMembers : 1;
            NewOfflineListening = value is MusicSubscription music && music.OfflineListening;
            NewAudioQualityKbps = value is MusicSubscription quality ? quality.AudioQualityKbps : 320;
            NewStorageGb = value is CloudSubscription cloud ? cloud.StorageGb : 50;
            NewIncludesSharing = value is CloudSubscription sharing && sharing.IncludesSharing;
            IsEditing = true;
            StatusMessage = $"Редагування: {value.Name}";
        }
    }
    public string StatusMessage { get => statusMessage; set => SetProperty(ref statusMessage, value); }
    public bool IsEditing
    {
        get => isEditing;
        set
        {
            if (SetProperty(ref isEditing, value))
            {
                OnPropertyChanged(nameof(SaveButtonText));
                OnPropertyChanged(nameof(IsTypeEditable));
            }
        }
    }
    public bool IsTypeEditable => !IsEditing;
    public bool IsStreamingType => NewSubscriptionType == SupportedSubscriptionTypes[0];
    public bool IsMusicType => NewSubscriptionType == SupportedSubscriptionTypes[1];
    public bool IsCloudType => NewSubscriptionType == SupportedSubscriptionTypes[2];

    public RelayCommand SaveSubscriptionCommand { get; }
    public RelayCommand RemoveSelectedCommand { get; }
    public RelayCommand ClearFormCommand { get; }
    public RelayCommand<Subscription?> ToggleActiveCommand { get; }

    public string SaveButtonText => IsEditing ? "Зберегти зміни" : "Додати підписку";
    public decimal MonthlyTotal => Subscriptions.Where(x => x.IsActive).Sum(MonthlyCost);
    public decimal YearlyTotal => MonthlyTotal * 12;
    public int ActiveCount => Subscriptions.Count(x => x.IsActive);
    public int TotalCount => Subscriptions.Count;
    public string NextPaymentText
    {
        get
        {
            var next = Subscriptions.Where(x => x.IsActive)
                .OrderBy(x => NextRenewal(x.RenewalDate, x.Cycle))
                .FirstOrDefault();
            return next is null
                ? "Немає запланованих списань"
                : $"{next.Name} · {NextRenewal(next.RenewalDate, next.Cycle).ToString("dd MMMM", CultureInfo.GetCultureInfo("uk-UA"))} · {next.GetFinalPrice():F2} €";
        }
    }

    public MainViewModel()
    {
        SaveSubscriptionCommand = new RelayCommand(SaveSubscription);
        RemoveSelectedCommand = new RelayCommand(RemoveSelected);
        ClearFormCommand = new RelayCommand(ClearForm);
        ToggleActiveCommand = new RelayCommand<Subscription?>(ToggleActive);

        Subscriptions.CollectionChanged += (_, e) =>
        {
            if (e.OldItems is not null)
                foreach (Subscription item in e.OldItems)
                    item.PropertyChanged -= OnSubscriptionChanged;
            if (e.NewItems is not null)
                foreach (Subscription item in e.NewItems)
                    item.PropertyChanged += OnSubscriptionChanged;

            RefreshDashboard();
            RefreshVisibleSubscriptions();
            if (!isLoading)
                SaveData();
        };

        LoadData();
    }

    private void SaveSubscription()
    {
        var name = NewName.Trim();
        if (name.Length == 0)
        {
            StatusMessage = "Введіть назву підписки.";
            return;
        }

        if (NewPrice <= 0)
        {
            StatusMessage = "Вартість має бути більшою за нуль.";
            return;
        }

        if (NewDiscountPercent < 0 || NewDiscountPercent > 100)
        {
            StatusMessage = "Знижка має бути в межах від 0 до 100%.";
            return;
        }

        if (!DateTime.TryParseExact(NewRenewalDate.Trim(), "dd.MM.yyyy",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var renewalDate))
        {
            StatusMessage = "Введіть дату наступного списання у форматі ДД.ММ.РРРР.";
            return;
        }

        if (!SupportedCycles.Contains(NewCycle))
        {
            StatusMessage = "Оберіть період оплати зі списку.";
            return;
        }

        if (editingSubscription is null)
        {
            var item = CreateSubscription();
            item.Name = name;
            item.Platform = NewPlatform.Trim().Length == 0 ? name : NewPlatform.Trim();
            item.Category = NewCategory;
            item.BasePrice = NewPrice;
            item.ApplyDiscount(NewDiscountPercent);
            item.PlanType = NewCycle;
            item.UserEmail = NewUserEmail.Trim();
            item.RenewalDate = renewalDate;
            item.Accent = "#7C5CFC";
            Subscriptions.Add(item);
            StatusMessage = $"Підписку «{name}» додано.";
        }
        else
        {
            editingSubscription.Name = name;
            editingSubscription.Category = NewCategory;
            editingSubscription.Price = NewPrice;
            editingSubscription.DiscountPercent = NewDiscountPercent;
            editingSubscription.Cycle = NewCycle;
            editingSubscription.RenewalDate = renewalDate;
            editingSubscription.Platform = NewPlatform.Trim().Length == 0 ? name : NewPlatform.Trim();
            editingSubscription.UserEmail = NewUserEmail.Trim();
            ApplySubtypeFields(editingSubscription);
            StatusMessage = $"Зміни для «{name}» збережено.";
        }

        if (SaveData())
            StatusMessage = editingSubscription is null
                ? $"Підписку «{name}» додано."
                : $"Зміни для «{name}» збережено.";
        SelectedSubscription = null;
        ResetForm(keepStatus: true);
    }

    private void RemoveSelected()
    {
        if (SelectedSubscription is null)
        {
            StatusMessage = "Спочатку виберіть підписку зі списку.";
            return;
        }

        var name = SelectedSubscription.Name;
        Subscriptions.Remove(SelectedSubscription);
        SelectedSubscription = null;
        ResetForm(keepStatus: true);
        if (SaveData())
            StatusMessage = $"Підписку «{name}» видалено.";
    }

    private void ClearForm()
    {
        SelectedSubscription = null;
        ResetForm();
    }

    private Subscription CreateSubscription() => NewSubscriptionType switch
    {
        "Музика" => new MusicSubscription
        {
            OfflineListening = NewOfflineListening,
            AudioQualityKbps = NewAudioQualityKbps
        },
        "Хмарне сховище" => new CloudSubscription
        {
            StorageGb = NewStorageGb,
            IncludesSharing = NewIncludesSharing
        },
        _ => new StreamingSubscription
        {
            MaxScreens = NewMaxScreens,
            Supports4K = NewSupports4K,
            FamilyMembers = NewFamilyMembers
        }
    };

    private void ApplySubtypeFields(Subscription subscription)
    {
        if (subscription is StreamingSubscription streaming)
        {
            streaming.MaxScreens = NewMaxScreens;
            streaming.Supports4K = NewSupports4K;
            streaming.FamilyMembers = NewFamilyMembers;
        }
        else if (subscription is MusicSubscription music)
        {
            music.OfflineListening = NewOfflineListening;
            music.AudioQualityKbps = NewAudioQualityKbps;
        }
        else if (subscription is CloudSubscription cloud)
        {
            cloud.StorageGb = NewStorageGb;
            cloud.IncludesSharing = NewIncludesSharing;
        }
    }

    private void ToggleActive(Subscription? item)
    {
        if (item is null)
            return;

        StatusMessage = !item.IsActive
            ? $"Підписку «{item.Name}» активовано."
            : $"Підписку «{item.Name}» призупинено.";
        item.IsActive = !item.IsActive;
    }

    private void ResetForm(bool keepStatus = false)
    {
        editingSubscription = null;
        IsEditing = false;
        NewName = "";
        NewCategory = "Розваги";
        NewPrice = 9.99m;
        NewDiscountPercent = 0;
        NewCycle = "Щомісяця";
        NewPlatform = "";
        NewSubscriptionType = SupportedSubscriptionTypes[0];
        NewUserEmail = "";
        NewMaxScreens = 1;
        NewSupports4K = false;
        NewFamilyMembers = 1;
        NewOfflineListening = false;
        NewAudioQualityKbps = 320;
        NewStorageGb = 50;
        NewIncludesSharing = false;
        NewRenewalDate = DateTime.Today.AddMonths(1).ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        if (!keepStatus)
            StatusMessage = "Дані зберігаються автоматично на цьому пристрої.";
        OnPropertyChanged(nameof(SaveButtonText));
    }

    private void OnSubscriptionChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        RefreshDashboard();
        RefreshVisibleSubscriptions();
        SaveData();
    }

    private void RefreshDashboard()
    {
        OnPropertyChanged(nameof(MonthlyTotal));
        OnPropertyChanged(nameof(YearlyTotal));
        OnPropertyChanged(nameof(ActiveCount));
        OnPropertyChanged(nameof(TotalCount));
        OnPropertyChanged(nameof(NextPaymentText));
    }

    private void RefreshVisibleSubscriptions()
    {
        var query = SearchText.Trim();
        var filtered = Subscriptions
            .Where(item => SelectedCategory == "Усі категорії" || item.Category == SelectedCategory)
            .Where(item => query.Length == 0
                || item.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase)
                || item.Category.Contains(query, StringComparison.CurrentCultureIgnoreCase))
            .OrderBy(item => !item.IsActive)
            .ThenBy(item => NextRenewal(item.RenewalDate, item.Cycle))
            .ToArray();

        VisibleSubscriptions.Clear();
        foreach (var item in filtered)
            VisibleSubscriptions.Add(item);
    }

    private static decimal MonthlyCost(Subscription item) => item.Cycle switch
    {
        "Щороку" => item.GetFinalPrice() / 12,
        "Щотижня" => item.GetFinalPrice() * 52 / 12,
        _ => item.GetFinalPrice()
    };

    private static DateTime NextRenewal(DateTime date, string cycle)
    {
        var next = date.Date;
        if (cycle == "Щороку")
        {
            while (next < DateTime.Today)
                next = next.AddYears(1);
        }
        else if (cycle == "Щотижня")
        {
            while (next < DateTime.Today)
                next = next.AddDays(7);
        }
        else
        {
            while (next < DateTime.Today)
                next = next.AddMonths(1);
        }

        return next;
    }

    private void LoadData()
    {
        try
        {
            if (File.Exists(DataFile))
            {
                var json = File.ReadAllText(DataFile);
                using var document = JsonDocument.Parse(json);
                var loaded = new List<Subscription>();
                var migrated = false;
                foreach (var element in document.RootElement.EnumerateArray())
                {
                    if (element.TryGetProperty("$type", out _))
                    {
                        var subscription = JsonSerializer.Deserialize<Subscription>(element.GetRawText(), JsonOptions);
                        if (subscription is not null)
                            loaded.Add(subscription);
                    }
                    else
                    {
                        loaded.Add(MigrateLegacySubscription(
                            JsonSerializer.Deserialize<LegacySubscriptionRecord>(element.GetRawText(), JsonOptions)
                            ?? new LegacySubscriptionRecord()));
                        migrated = true;
                    }
                }

                isLoading = true;
                foreach (var item in loaded)
                    Subscriptions.Add(item);
                isLoading = false;
                StatusMessage = $"Завантажено підписок: {Subscriptions.Count}.";
                if (migrated)
                    SaveData();
            }
            else
            {
                LoadSampleData();
                if (SaveData())
                    StatusMessage = "Додано приклади підписок. Вони зберігаються автоматично.";
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            isLoading = false;
            StatusMessage = $"Не вдалося завантажити збережені дані: {ex.Message}";
        }

        RefreshVisibleSubscriptions();
        RefreshDashboard();
    }

    private void LoadSampleData()
    {
        var today = DateTime.Today;
        Subscriptions.Add(new StreamingSubscription { Name = "Netflix", Platform = "Netflix", Category = "Розваги", BasePrice = 16.99m, PlanType = "Щомісяця", RenewalDate = today.AddDays(4), Accent = "#E50914", MaxScreens = 4, Supports4K = true });
        Subscriptions.Add(new MusicSubscription { Name = "Spotify", Platform = "Spotify", Category = "Музика", BasePrice = 5.99m, PlanType = "Щомісяця", RenewalDate = today.AddDays(8), Accent = "#1DB954", OfflineListening = true });
        Subscriptions.Add(new StreamingSubscription { Name = "Adobe CC", Platform = "Adobe", Category = "Творчість", BasePrice = 29.99m, PlanType = "Щомісяця", RenewalDate = today.AddDays(12), Accent = "#FF0000" });
        Subscriptions.Add(new CloudSubscription { Name = "iCloud", Platform = "iCloud", Category = "Хмарне сховище", BasePrice = 2.99m, PlanType = "Щомісяця", RenewalDate = today.AddDays(16), Accent = "#5AC8FA", StorageGb = 50 });
        Subscriptions.Add(new CloudSubscription { Name = "ChatGPT Plus", Platform = "ChatGPT", Category = "Продуктивність", BasePrice = 20m, PlanType = "Щомісяця", RenewalDate = today.AddDays(20), Accent = "#10A37F", StorageGb = 0 });
    }

    private static Subscription MigrateLegacySubscription(LegacySubscriptionRecord old)
    {
        Subscription subscription = old.Category.Contains("муз", StringComparison.CurrentCultureIgnoreCase)
            ? new MusicSubscription()
            : old.Category.Contains("хмар", StringComparison.CurrentCultureIgnoreCase)
                ? new CloudSubscription()
                : new StreamingSubscription();
        subscription.Name = old.Name;
        subscription.Platform = old.Name;
        subscription.Category = old.Category;
        subscription.BasePrice = old.Price;
        subscription.Discount = old.DiscountPercent;
        subscription.PlanType = old.Cycle;
        subscription.RenewalDate = old.RenewalDate;
        subscription.Accent = old.Accent;
        subscription.IsActive = old.IsActive;
        return subscription;
    }

    private sealed class LegacySubscriptionRecord
    {
        public string Name { get; set; } = "";
        public string Category { get; set; } = "Інше";
        public decimal Price { get; set; }
        public decimal DiscountPercent { get; set; }
        public string Cycle { get; set; } = "Щомісяця";
        public DateTime RenewalDate { get; set; } = DateTime.Today;
        public string Accent { get; set; } = "#7C5CFC";
        public bool IsActive { get; set; } = true;
    }

    private bool SaveData()
    {
        try
        {
            Directory.CreateDirectory(DataDirectory);
            var json = JsonSerializer.Serialize(Subscriptions.ToArray(), JsonOptions);
            File.WriteAllText(DataFile, json);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            StatusMessage = $"Не вдалося зберегти дані: {ex.Message}";
            return false;
        }
    }
}
