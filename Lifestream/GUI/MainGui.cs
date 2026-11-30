using ECommons.Funding;

namespace Lifestream.GUI;

internal static unsafe class MainGui
{
    internal static void Draw()
    {
        PatreonBanner.DrawRight();
        ImGuiEx.EzTabBar("LifestreamTabs", PatreonBanner.Text,
            (Loc.T("Address Book"), TabAddressBook.Draw, null, true),
            (Loc.T("House Registration"), UIHouseReg.Draw, null, true),
            (Loc.T("Custom Alias"), TabCustomAlias.Draw, null, true),
            (Loc.T("Utility"), TabUtility.Draw, null, true),
            (Loc.T("Settings"), UISettings.Draw, null, true),
            (Loc.T("Help"), DrawHelp, null, true),
            (Loc.T("Debug"), UIDebug.Draw, ImGuiColors.DalamudGrey3, true)
            );
    }

    private static void DrawHelp()
    {
        ImGuiEx.TextWrapped(Loc.T(Lang.Help));
    }
}
