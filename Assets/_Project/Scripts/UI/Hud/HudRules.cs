/// <summary>
/// When the game HUD (quest tracker, minimap, ability medallions) steps aside: while a full-screen menu, the pause
/// menu, the credits, a cutscene or the dialogue box is up. Shared so every HUD piece fades out at the same moments.
/// </summary>
public static class HudRules
{
    public static bool MenuUp =>
        MenuFreeze.Active || PauseMenu.IsPaused || CreditsRoll.Playing || CutscenePlayer.Playing
        || (UIRoot.Instance != null && UIRoot.Instance.Dialogue != null && UIRoot.Instance.Dialogue.IsOpen);
}
