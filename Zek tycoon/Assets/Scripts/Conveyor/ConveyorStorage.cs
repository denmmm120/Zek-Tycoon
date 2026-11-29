using UnityEngine;

public class ConveyorStorage : MonoBehaviour
{
    private Workshop workshop;

    /// <summary>Скільки досвіду дала остання здача ресурсу (для підпису «+XP» над складом).</summary>
    public double LastXp { get; private set; }

    // Awake, а не Start: зек у своєму Start рахує, де стати, за розмірами складу — картинка вже має бути потрібна
    private void Awake()
    {
        PrisonResources.ApplyLook(this);
    }

    /// <summary>
    /// Ціна дерева в цьому цеху. Дорожчий цех платить більше, але слабше, ніж росте його ціна
    /// (workshopIncomeExponent у GameBalance: 1 — пропорційно ціні цеху, менше — повільніше).
    /// </summary>
    public double PricePerWood
    {
        get
        {
            if (workshop == null) workshop = GetComponentInParent<Workshop>();
            return GameBalance.Default.woodPrice * PrisonResources.Current.valueMultiplier * WorkshopManager.IncomeFactorOf(workshop);
        }
    }

    /// <summary>
    /// Зараховує гроші за здані ресурси і повертає, скільки заробив гравець.
    /// incomeMultiplier / xpMultiplier — від риси зека (наприклад, «Везунчик» приносить більше).
    /// </summary>
    public double ReceiveResources(int amount, float incomeMultiplier = 1f, float xpMultiplier = 1f)
    {
        LastXp = 0;
        if (amount <= 0 || EconomyManager.Instance == null) return 0;

        if (workshop == null) workshop = GetComponentInParent<Workshop>();
        double earnedMoney = amount * PricePerWood * EconomyManager.Instance.LiveIncomeMultiplier * System.Math.Max(0f, incomeMultiplier);
        EconomyManager.Instance.AddMoney(earnedMoney);
        IncomeRate.Register(earnedMoney, workshop != null && workshop.HasGuard);
        LastXp = PlayerLevel.OnWoodDelivered(amount, workshop, xpMultiplier);
        MetaProgress.Add(StatId.ResourcesDelivered, amount);
        return earnedMoney;
    }
}
