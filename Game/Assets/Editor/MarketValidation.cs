using System;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

public static class MarketValidation
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception("Market validation failed: " + message);
    }

    private static bool Unexpected(long price) => throw new Exception("Unexpected purchase at " + price);

    [MenuItem("Echi/Check Village Market")]
    public static void Check()
    {
        var market = new VillageMarket();
        string empty = market.ExportJson();
        Require(market.PriceCents == 100 && VillageMarket.IsValid(empty), "initial price");
        Require(!market.TryBuy(0, 100, 1, Unexpected) && !market.TryBuy(-1, 100, 1, Unexpected) &&
            !market.TryBuy(1, 100, 1, null) && !market.TryBuy(1, 100, 1, price => false) &&
            market.ExportJson() == empty, "invalid or declined transaction");

        for (int i = 0; i < 3; i++)
            Require(!market.TryBuy(1, 99, 0, Unexpected) && !market.TryBuy(2, 100, 0, Unexpected),
                "no purchase without funds or bread");
        Require(market.BlockedByPrice == 1 && market.BlockedByStock == 1, "unique requests");
        Require(!market.TryBuy(1, 105, 0, Unexpected) && market.BlockedByStock == 2 &&
            market.BlockedByPrice == 0, "change of funding");
        Require(market.TryBuy(1, 100, 1, price => price == 100 &&
            !market.TryBuy(1, 100, 1, Unexpected)) && market.Sales == 1 &&
            market.BlockedByStock == 1 && !market.TryBuy(1, 500, 1, Unexpected), "one sale per person");
        Require(!market.TryBuy(3, 0, 1, Unexpected), "unaffordable");
        Require(market.TrySchedulePrices(null, 105, null) && market.PriceCents == 100, "pending cap");

        string saved = market.ExportJson();
        market = new VillageMarket();
        Require(market.TryRestore(saved) && market.ExportJson() == saved &&
            !market.TryBuy(1, 200, 1, Unexpected), "midday reload");
        foreach (string invalid in new[] { "{", "{}", " ", saved.Replace("\"market\":100", "\"market\":201"),
            saved.Replace("[2]", "[1]"), saved.Replace("[3]", "[0]"), saved.Replace("105", "-1") })
            Require(!VillageMarket.IsValid(invalid) && !market.TryRestore(invalid) &&
                market.ExportJson() == saved, "atomic rejection of invalid state");

        market.CloseDay(true, 0);
        Require(market.MarketPriceCents == 110 && market.PriceCents == 105 && market.Sales == 0 &&
            market.BlockedByPrice == 0 && market.BlockedByStock == 0, "scarcity and cap");
        Require(market.TryBuy(1, 105, 1, price => price == 105), "new day and capped sale");
        market.CloseDay(true, 1);
        Require(market.MarketPriceCents == 110 && market.PriceCents == 105, "equal sales and surplus");
        Require(!market.TryBuy(1, 104, 0, Unexpected), "unaffordable at cap");
        market.CloseDay(true, 0);
        Require(market.MarketPriceCents == 110, "price alone cannot cause scarcity");
        Require(market.TrySchedulePrices(102, 120, null) &&
            !market.TrySchedulePrices(120, 110, null) && !market.TrySchedulePrices(0, null, null) &&
            !market.TrySchedulePrices(null, -1, null) && !market.TrySchedulePrices(null, null, 0) &&
            !market.TrySchedulePrices(100, null, 105), "validate pending limits");
        market.CloseDay(true, 1);
        Require(market.MarketPriceCents == 99 && market.PriceCents == 102, "surplus and floor");
        Require(market.TrySchedulePrices(null, null, 250), "fixed price");
        market.CloseDay(false, 50);
        Require(market.MarketPriceCents == 99 && market.PriceCents == 250, "closed day");
        for (int i = 0; i < 12; i++)
        {
            market.TryBuy(1, 250, 0, Unexpected);
            market.CloseDay(true, 0);
        }
        Require(market.MarketPriceCents == 200 && market.PriceCents == 250, "upper bound under control");
        Require(market.TrySchedulePrices(null, null, null) && market.PriceCents == 250, "pending release");
        market.CloseDay(false, 0);
        Require(market.PriceCents == 200, "free price");
        for (int i = 0; i < 20; i++) market.CloseDay(true, 1);
        Require(market.PriceCents == 50, "lower bound");
        foreach (string legacy in new[] { null, "" })
            Require(market.TryRestore(saved) && VillageMarket.IsValid(legacy) &&
                market.TryRestore(legacy) && market.ExportJson() == empty, "legacy reset");
        Debug.Log("MARKET_PASS daily purchases, demand, market prices, controls and saves");
    }
}
