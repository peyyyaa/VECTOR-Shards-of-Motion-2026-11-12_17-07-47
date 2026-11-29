using UnityEngine;

/// <summary>
/// Builds the Village Fund ledger (FundPanel) into UI_Canvas. Called by UIPrefabBuilder (Create UI Prefabs).
/// The layout lives in PaperMenuBuilder.Fund, next to Pause and Settings, so it shares their card, title ribbon,
/// buttons, focus look and key hints. Names and prices live in VillageFund, not here.
/// </summary>
public static class FundUIBuilder
{
    public static FundPanel Build(Transform canvas) => PaperMenuBuilder.Fund(canvas);
}
