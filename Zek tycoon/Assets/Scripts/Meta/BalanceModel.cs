using System;
using System.Collections.Generic;

/// <summary>
/// Розрахунок темпу гри: «гравець-бот» купує те, що найшвидше окупається, і модель записує,
/// коли він відкриває кожен цех і кожну в'язницю, який у нього тоді рівень і дохід.
/// Формули ті самі, що й у грі (ConveyorStorage, ConveyorManager, ZekUpgradeUI, GuardHire, PlayerLevel).
/// Клас не залежить від Unity: його викликає вікно Tools → Zek Tycoon → Balance Simulator.
/// Рахується лише активна гра (без офлайну, бустів, престижу й рис зеків) — це «чистий» темп.
/// </summary>
public static class BalanceModel
{
    // ---------- Вхідні дані ----------

    public class ZekLevel
    {
        public double cost;
        public double speed;
        public double capacity;
        public double chop;
    }

    public class GuardLevel
    {
        public double cost;
        public double speedMultiplier = 1;
    }

    public class Prison
    {
        public string name;
        public double incomeMultiplier = 1;
        public double costMultiplier = 1;
        public double resourceValue = 1;
        public double[] workshopCosts = { 500, 1000, 5000, 50000 };
        public int[] workshopLevels = Array.Empty<int>();
    }

    public class Input
    {
        public double woodPrice = 4;
        public double workshopIncomeExponent = 0.75;
        public double conveyorBasePrice = 50;
        public double conveyorPriceGrowth = 1.5;
        public int maxConveyors = 5;
        public double guardHireCostGrowth = 1.5;
        public ZekLevel[] zekLevels = Array.Empty<ZekLevel>();
        public GuardLevel[] guardLevels = Array.Empty<GuardLevel>();
        public Prison[] prisons = Array.Empty<Prison>();

        public double levelBaseXp = 200;
        public double levelXpGrowth = 1.28;
        public int maxPlayerLevel = 100;
        public double xpPerWood = 0.6;
        public double xpWoodWorkshopBonus = 0.1;
        public double xpWoodPrisonBonus = 0.25;
        public double xpConveyorBought = 10;
        public double xpZekUpgrade = 5;
        public double xpGuardHired = 20;
        public double xpGuardUpgrade = 10;
        public double xpWorkshopBought = 50;
        public double xpPrisonBought = 150;

        public double prestigeBaseEarnings = 1000000;

        // Поведінка гравця
        /// <summary>Відстань між деревом і складом (одиниць світу).</summary>
        public double walkDistance = 3.5;
        public double unloadSeconds = 0.5;
        /// <summary>Яку частку часу зек без охоронця працює (гравець не встигає тиснути RUN одразу і дивиться лише на один цех).</summary>
        public double manualEfficiency = 0.5;
        /// <summary>Межа розрахунку (годин активної гри).</summary>
        public double maxHours = 200;
    }

    // ---------- Результат ----------

    public class Milestone
    {
        public string title;
        public double seconds;
        public int playerLevel;
        public double incomePerSecond;
        /// <summary>Скільки секунд гравець чекав рівня, хоча гроші вже були.</summary>
        public double waitedForLevel;
    }

    public class Result
    {
        public List<Milestone> milestones = new List<Milestone>();
        public double firstPrestigeSeconds = -1;
        public bool finished;
        public double totalSeconds;
        public int finalLevel;
    }

    // ---------- Стан ----------

    private class WorkshopState
    {
        public bool owned;
        public List<int> zekLevels = new List<int>(); // індекс рівня (0 = 1-й рівень)
        public int guardLevel = -1;                   // -1 — немає охоронця
    }

    private class PrisonState
    {
        public bool owned;
        public WorkshopState[] workshops;
    }

    private enum ActionType { Workshop, Conveyor, ZekUpgrade, HireGuard, GuardUpgrade }

    private struct Action
    {
        public ActionType type;
        public int prison, workshop, line;
        public double cost;
        public int requiredLevel;
        public string title;
    }

    public static Result Run(Input input)
    {
        var result = new Result();
        if (input.prisons == null || input.prisons.Length == 0 || input.zekLevels == null || input.zekLevels.Length == 0)
            return result;

        var thresholds = BuildThresholds(input);
        var prisons = new PrisonState[input.prisons.Length];
        for (int p = 0; p < prisons.Length; p++)
        {
            int count = input.prisons[p].workshopCosts.Length;
            prisons[p] = new PrisonState { workshops = new WorkshopState[count] };
            for (int w = 0; w < count; w++) prisons[p].workshops[w] = new WorkshopState();
        }

        // Старт: перша в'язниця з першим цехом і одним зеком 1-го рівня
        prisons[0].owned = true;
        prisons[0].workshops[0].owned = true;
        prisons[0].workshops[0].zekLevels.Add(0);

        double time = 0, money = 0, xp = 0, earned = 0;
        double limit = input.maxHours * 3600.0;
        int safety = 0;

        while (time < limit && safety++ < 20000)
        {
            int level = LevelFor(thresholds, xp);
            double income = Income(input, prisons, out double xpRate);

            Action? milestone = NextMilestone(input, prisons);
            if (milestone == null) { result.finished = true; break; }
            Action next = milestone.Value;

            // Найвигідніше покращення: найкоротша окупність
            Action? best = null;
            double bestPayback = double.MaxValue;
            foreach (Action action in Upgrades(input, prisons))
            {
                double gain = Gain(input, prisons, action, income);
                if (gain <= 0) continue;
                double payback = action.cost / gain;
                if (payback < bestPayback) { bestPayback = payback; best = action; }
            }

            double moneyWait = income > 0 ? Math.Max(0, (next.cost - money) / income) : double.MaxValue;
            double levelWait = level >= next.requiredLevel ? 0
                : xpRate > 0 ? Math.Max(0, (thresholds[Math.Min(next.requiredLevel, thresholds.Length - 1)] - xp) / xpRate) : double.MaxValue;
            double milestoneWait = Math.Max(moneyWait, levelWait);

            Action chosen;
            double waitedForLevel = 0;
            double dt;
            // Покращення беремо, якщо воно окупиться раніше, ніж ми встигнемо до наступного цеху
            if (best != null && (bestPayback < milestoneWait || milestoneWait == double.MaxValue))
            {
                chosen = best.Value;
                dt = income > 0 ? Math.Max(0, (chosen.cost - money) / income) : double.MaxValue;
            }
            else
            {
                chosen = next;
                dt = milestoneWait;
                if (levelWait > moneyWait) waitedForLevel = levelWait - moneyWait;
            }
            if (double.IsInfinity(dt) || dt == double.MaxValue) break;

            time += dt;
            money += income * dt;
            earned += income * dt;
            xp += xpRate * dt;
            if (result.firstPrestigeSeconds < 0 && earned >= input.prestigeBaseEarnings)
                result.firstPrestigeSeconds = time - (earned - input.prestigeBaseEarnings) / Math.Max(1e-9, income);

            money -= chosen.cost;
            xp += Apply(input, prisons, chosen);

            if (chosen.type == ActionType.Workshop)
            {
                result.milestones.Add(new Milestone
                {
                    title = chosen.title,
                    seconds = time,
                    playerLevel = LevelFor(thresholds, xp),
                    incomePerSecond = Income(input, prisons, out _),
                    waitedForLevel = waitedForLevel
                });
            }
        }

        result.totalSeconds = time;
        result.finalLevel = LevelFor(thresholds, xp);
        return result;
    }

    // ---------- Рівні ----------

    private static double[] BuildThresholds(Input input)
    {
        int max = Math.Max(1, input.maxPlayerLevel);
        var thresholds = new double[max + 1];
        double step = Math.Max(1, input.levelBaseXp);
        double growth = Math.Max(1, input.levelXpGrowth);
        for (int level = 2; level <= max; level++)
        {
            thresholds[level] = thresholds[level - 1] + Math.Round(step);
            step *= growth;
        }
        return thresholds;
    }

    private static int LevelFor(double[] thresholds, double xp)
    {
        int level = 1;
        while (level < thresholds.Length - 1 && xp >= thresholds[level + 1]) level++;
        return level;
    }

    // ---------- Економіка (ті самі формули, що в грі) ----------

    private static double CostFactor(Prison prison, int workshop)
    {
        double cheapest = double.MaxValue;
        foreach (double cost in prison.workshopCosts) if (cost > 0 && cost < cheapest) cheapest = cost;
        if (cheapest == double.MaxValue) return 1;
        return Math.Max(1, prison.workshopCosts[workshop] / cheapest);
    }

    private static double IncomeFactor(Input input, Prison prison, int workshop) =>
        Math.Pow(CostFactor(prison, workshop), Math.Max(0, input.workshopIncomeExponent));

    private static double GuardSpeed(Input input, int guardLevel) =>
        guardLevel < 0 || input.guardLevels.Length == 0 ? 1
            : Math.Max(1, input.guardLevels[Math.Min(guardLevel, input.guardLevels.Length - 1)].speedMultiplier);

    /// <summary>Ресурсу на секунду від одного зека.</summary>
    private static double WoodPerSecond(Input input, int zekLevel, int guardLevel)
    {
        ZekLevel z = input.zekLevels[Math.Min(zekLevel, input.zekLevels.Length - 1)];
        double gs = GuardSpeed(input, guardLevel);
        double cycle = 2 * input.walkDistance / Math.Max(0.01, z.speed * gs) + z.chop / gs + input.unloadSeconds / gs;
        return z.capacity / Math.Max(0.01, cycle);
    }

    private static double Income(Input input, PrisonState[] prisons, out double xpRate)
    {
        double total = 0;
        xpRate = 0;
        double bestManual = 0, bestManualXp = 0;

        for (int p = 0; p < prisons.Length; p++)
        {
            if (!prisons[p].owned) continue;
            Prison prison = input.prisons[p];
            for (int w = 0; w < prisons[p].workshops.Length; w++)
            {
                WorkshopState ws = prisons[p].workshops[w];
                if (!ws.owned) continue;

                double wood = 0;
                foreach (int zek in ws.zekLevels) wood += WoodPerSecond(input, zek, ws.guardLevel);
                double money = wood * input.woodPrice * prison.resourceValue * IncomeFactor(input, prison, w) * prison.incomeMultiplier;
                double xp = wood * input.xpPerWood * (1 + w * input.xpWoodWorkshopBonus) * (1 + p * input.xpWoodPrisonBonus);

                if (ws.guardLevel >= 0)
                {
                    total += money;
                    xpRate += xp;
                }
                else if (money > bestManual)
                {
                    // Без охоронця гравець тисне RUN лише в тому цеху, на який дивиться
                    bestManual = money;
                    bestManualXp = xp;
                }
            }
        }

        total += bestManual * input.manualEfficiency;
        xpRate += bestManualXp * input.manualEfficiency;
        return total;
    }

    // ---------- Можливі покупки ----------

    private static Action? NextMilestone(Input input, PrisonState[] prisons)
    {
        for (int p = 0; p < prisons.Length; p++)
        {
            Prison prison = input.prisons[p];
            for (int w = 0; w < prisons[p].workshops.Length; w++)
            {
                if (prisons[p].workshops[w].owned) continue;
                return new Action
                {
                    type = ActionType.Workshop,
                    prison = p,
                    workshop = w,
                    cost = prison.workshopCosts[w] * prison.costMultiplier,
                    requiredLevel = w < prison.workshopLevels.Length ? Math.Max(1, prison.workshopLevels[w]) : 1,
                    title = w == 0 ? $"{prison.name}: в'язниця" : $"{prison.name}: цех {w + 1}"
                };
            }
        }
        return null;
    }

    private static IEnumerable<Action> Upgrades(Input input, PrisonState[] prisons)
    {
        for (int p = 0; p < prisons.Length; p++)
        {
            if (!prisons[p].owned) continue;
            Prison prison = input.prisons[p];
            int guards = 0;
            foreach (WorkshopState ws in prisons[p].workshops) if (ws.owned && ws.guardLevel >= 0) guards++;

            for (int w = 0; w < prisons[p].workshops.Length; w++)
            {
                WorkshopState ws = prisons[p].workshops[w];
                if (!ws.owned) continue;
                double incomeFactor = IncomeFactor(input, prison, w);

                if (ws.zekLevels.Count < input.maxConveyors)
                    yield return new Action
                    {
                        type = ActionType.Conveyor, prison = p, workshop = w,
                        cost = Math.Round(input.conveyorBasePrice * Math.Pow(input.conveyorPriceGrowth, ws.zekLevels.Count - 1) *
                                          prison.costMultiplier * incomeFactor)
                    };

                for (int line = 0; line < ws.zekLevels.Count; line++)
                {
                    int next = ws.zekLevels[line] + 1;
                    if (next >= input.zekLevels.Length) continue;
                    yield return new Action
                    {
                        type = ActionType.ZekUpgrade, prison = p, workshop = w, line = line,
                        cost = Math.Round(input.zekLevels[next].cost * prison.costMultiplier * incomeFactor)
                    };
                }

                if (ws.guardLevel < 0 && input.guardLevels.Length > 0)
                    yield return new Action
                    {
                        type = ActionType.HireGuard, prison = p, workshop = w,
                        cost = input.guardLevels[0].cost * prison.costMultiplier *
                               Math.Pow(Math.Max(1, input.guardHireCostGrowth), guards) * CostFactor(prison, w)
                    };
                else if (ws.guardLevel >= 0 && ws.guardLevel + 1 < input.guardLevels.Length)
                    yield return new Action
                    {
                        type = ActionType.GuardUpgrade, prison = p, workshop = w,
                        cost = Math.Round(input.guardLevels[ws.guardLevel + 1].cost * prison.costMultiplier * incomeFactor)
                    };
            }
        }
    }

    private static double Gain(Input input, PrisonState[] prisons, Action action, double incomeNow)
    {
        WorkshopState ws = prisons[action.prison].workshops[action.workshop];
        switch (action.type)
        {
            case ActionType.Conveyor:
                ws.zekLevels.Add(0);
                double afterConveyor = Income(input, prisons, out _);
                ws.zekLevels.RemoveAt(ws.zekLevels.Count - 1);
                return afterConveyor - incomeNow;
            case ActionType.ZekUpgrade:
                ws.zekLevels[action.line]++;
                double afterZek = Income(input, prisons, out _);
                ws.zekLevels[action.line]--;
                return afterZek - incomeNow;
            default:
                int old = ws.guardLevel;
                ws.guardLevel = action.type == ActionType.HireGuard ? 0 : old + 1;
                double afterGuard = Income(input, prisons, out _);
                ws.guardLevel = old;
                return afterGuard - incomeNow;
        }
    }

    /// <summary>Виконує покупку і повертає досвід за неї.</summary>
    private static double Apply(Input input, PrisonState[] prisons, Action action)
    {
        PrisonState prison = prisons[action.prison];
        WorkshopState ws = prison.workshops[action.workshop];
        switch (action.type)
        {
            case ActionType.Workshop:
                bool newPrison = !prison.owned;
                prison.owned = true;
                ws.owned = true;
                ws.zekLevels.Add(0);
                return newPrison ? input.xpPrisonBought : input.xpWorkshopBought;
            case ActionType.Conveyor:
                ws.zekLevels.Add(0);
                return input.xpConveyorBought;
            case ActionType.ZekUpgrade:
                ws.zekLevels[action.line]++;
                return input.xpZekUpgrade;
            case ActionType.HireGuard:
                ws.guardLevel = 0;
                return input.xpGuardHired;
            default:
                ws.guardLevel++;
                return input.xpGuardUpgrade;
        }
    }

    // ---------- Звіт ----------

    public static string FormatTime(double seconds)
    {
        if (seconds < 0) return "—";
        var t = TimeSpan.FromSeconds(seconds);
        if (t.TotalHours >= 1) return $"{(int)t.TotalHours} год {t.Minutes:00} хв";
        return $"{t.Minutes} хв {t.Seconds:00} с";
    }

    public static string FormatNumber(double value)
    {
        string[] suffixes = { "", "K", "M", "B", "T", "Qa", "Qi" };
        int i = 0;
        while (Math.Abs(value) >= 1000 && i < suffixes.Length - 1) { value /= 1000; i++; }
        return (i == 0 ? Math.Round(value).ToString() : value.ToString("0.##")) + suffixes[i];
    }
}
