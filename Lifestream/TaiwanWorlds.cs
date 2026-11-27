using Dalamud.Game;
using ECommons.ExcelServices;
using Lumina.Excel.Sheets;

namespace Lifestream;

// The Taiwan client's World sheet marks its eight production worlds (data center 151, rows 4028-4035)
// IsPublic = false, so ExcelWorldHelper's public-world queries return none of them there.
internal static class TaiwanWorlds
{
    private const uint DataCenter = 151;

    internal static bool IsTaiwanClient => Svc.Data.Language == ClientLanguage.TraditionalChinese;

    private static bool IsProductionWorld(World world)
        => IsTaiwanClient && world.DataCenter.RowId == DataCenter && world.RowId is >= 4028 and <= 4035;

    internal static bool IsPublic(World world) => world.IsPublic || IsProductionWorld(world);

    internal static World[] GetPublicWorlds(ExcelWorldHelper.Region? region = null)
        => [.. Svc.Data.GetExcelSheet<World>().Where(x => IsPublic(x) && (region == null || x.GetRegion() == region.Value))];

    internal static World[] GetPublicWorlds(uint dataCenter)
        => [.. Svc.Data.GetExcelSheet<World>().Where(x => IsPublic(x) && x.DataCenter.RowId == dataCenter)];

    // ExcelWorldHelper.Get(name) returns the first row with that name, and row 1160 shares 巴哈姆特 with Taiwan's 4033.
    internal static World? Get(string name, bool onlyPublic = false)
        => Svc.Data.GetExcelSheet<World>().FirstOrNull(x => IsProductionWorld(x) && x.Name.ToString().EqualsIgnoreCase(name))
            ?? ExcelWorldHelper.Get(name, onlyPublic);
}
