namespace SubscriptionManager.Models;

public interface IDiscountable
{
    void ApplyDiscount(decimal percent);
    decimal GetFinalPrice();
}
