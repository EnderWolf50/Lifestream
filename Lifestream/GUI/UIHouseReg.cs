using ECommons.Configuration;
using ECommons.ExcelServices;
using ECommons.GameHelpers;
using ECommons.Reflection;
using ECommons.SplatoonAPI;
using FFXIVClientStructs.FFXIV.Client.Game;
using Lifestream.Data;
using Lifestream.Enums;
using Lifestream.Services;
using NightmareUI;
using NightmareUI.ImGuiElements;
using NightmareUI.PrimaryUI;

namespace Lifestream.GUI;
#nullable enable
public static unsafe class UIHouseReg
{
    public static ImGuiEx.RealtimeDragDrop<Vector3> PathDragDrop = new("UIHouseReg", (x) => x.ToString());

    public static void Draw()
    {
        if(Player.Available)
        {
            NuiTools.ButtonTabs([[new(Loc.T("Private House"), DrawPrivate), new(Loc.T("Free Company House"), DrawFC), new(Loc.T("Custom House"), DrawCustom), new(Loc.T("Overview"), DrawOverview)]]);
        }
        else
        {
            ImGuiEx.TextWrapped(Loc.T("Please log in to be able to create and edit registrations. "));
            DrawOverview();
        }
    }

    private static ImGuiEx.RealtimeDragDrop<(ulong CID, HousePathData? Private, HousePathData? FC)> DragDropPathData = new("DragDropHPD", (x) => x.CID.ToString());
    private static string Search = "";
    private static int World = 0;
    private static WorldSelector WorldSelector = new()
    {
        DisplayCurrent = true,
        ShouldHideWorld = (x) => !C.HousePathDatas.Any(s => Utils.GetWorldFromCID(s.CID) == ExcelWorldHelper.GetName(x)),
        EmptyName = Loc.T("All Worlds"),
        DefaultAllOpen = true,
    };

    private static void DrawOverview()
    {
        ImGuiEx.InputWithRightButtonsArea(() =>
        {
            ImGui.InputTextWithHint("##search", Loc.T("Search..."), ref Search, 50);
        }, () =>
        {
            ImGui.SetNextItemWidth(200f.Scale());
            WorldSelector.Draw(ref World);
        });
        List<(ulong CID, HousePathData? Private, HousePathData? FC)> charaDatas = [];
        foreach(var x in C.HousePathDatas.Select(x => x.CID).Distinct())
        {
            charaDatas.Add((x, C.HousePathDatas.FirstOrDefault(z => z.IsPrivate && z.CID == x), C.HousePathDatas.FirstOrDefault(z => !z.IsPrivate && z.CID == x)));
        }
        DragDropPathData.Begin();
        if(ImGuiEx.BeginDefaultTable("##charaTable", ["##move", Loc.T("~Name or CID"), Loc.T("Private"), "##privateCtl", "##privateCtl2", "##privateDlm", Loc.T("FC"), "##FCCtl", Loc.T("Workshop"), "##workshopCtl", "##fcCtl", "##fcCtl2"]))
        {
            for(var i = 0; i < charaDatas.Count; i++)
            {
                var charaData = charaDatas[i];
                var charaName = Utils.GetCharaName(charaData.CID);
                if(Search != "" && !charaName.Contains(Search, StringComparison.OrdinalIgnoreCase)) continue;
                if(World != 0 && Utils.GetWorldFromCID(charaData.CID) != ExcelWorldHelper.GetName(World)) continue;
                ImGui.PushID($"{charaData}");
                var priv = charaData.Private;
                var fc = charaData.FC;
                var entry = (priv ?? fc)!;
                ImGui.TableNextRow();
                DragDropPathData.SetRowColor(entry.CID.ToString());
                ImGui.TableNextColumn();
                DragDropPathData.NextRow();
                DragDropPathData.DrawButtonDummy(charaData.CID.ToString(), charaDatas, i);
                ImGui.TableNextColumn();
                ImGuiEx.TextV($"{charaName}");
                ImGui.TableNextColumn();
                if(priv != null)
                {
                    NuiTools.RenderResidentialIcon((uint)priv.ResidentialDistrict.GetResidentialTerritory());
                    ImGui.SameLine();
                    ImGuiEx.Text(Loc.F("W{0}, P{1}{2}", priv.Ward + 1, priv.Plot + 1, (priv.PathToEntrance.Count > 0 ? Loc.T(", +path") : "")));
                    ImGui.TableNextColumn();
                    if(ImGuiEx.IconButton((FontAwesomeIcon)'\ue50b', "DelePrivate", enabled: ImGuiEx.Ctrl))
                    {
                        new TickScheduler(() => C.HousePathDatas.RemoveAll(z => z.IsPrivate && z.CID == charaData.CID));
                    }
                    ImGuiEx.Tooltip(Loc.T("Remove private house registration. Hold CTRL and click."));
                    if(priv.PathToEntrance.Count > 0)
                    {
                        ImGui.SameLine();
                        if(ImGuiEx.IconButton((FontAwesomeIcon)'\ue566', "DelePrivatePath", enabled: ImGuiEx.Ctrl))
                        {
                            priv.PathToEntrance.Clear();
                        }
                        ImGuiEx.Tooltip(Loc.T("Remove path to private house. Hold CTRL and click."));
                    }

                    ImGui.SameLine();
                    if(ImGuiEx.IconButton(FontAwesomeIcon.Copy, "CopyPrivatePath"))
                    {
                        Copy(EzConfig.DefaultSerializationFactory.Serialize(priv)!);
                    }
                    ImGuiEx.Tooltip(Loc.T("Copy private registration data to clipboard"));
                    ImGui.SameLine();
                }
                else
                {
                    ImGuiEx.TextV(ImGuiColors.DalamudGrey3, Loc.T("Not registered"));
                    ImGui.TableNextColumn();
                }

                ImGui.TableNextColumn();

                if(ImGuiEx.IconButton(FontAwesomeIcon.Paste, "PastePriva"))
                {
                    ImportFromClipboard(charaData.CID, true);
                }
                ImGuiEx.Tooltip(Loc.T("Paste private registration data from clipboard"));

                ImGui.TableNextColumn();
                //delimiter
                ImGui.TableSetBgColor(ImGuiTableBgTarget.CellBg, ImGui.GetStyle().Colors[(int)ImGuiCol.TableBorderLight].ToUint());

                ImGui.TableNextColumn();
                if(fc != null)
                {
                    NuiTools.RenderResidentialIcon((uint)fc.ResidentialDistrict.GetResidentialTerritory());
                    ImGui.SameLine();
                    ImGuiEx.Text(Loc.F("W{0}, P{1}{2}", fc.Ward + 1, fc.Plot + 1, (fc.PathToEntrance.Count > 0 ? Loc.T(", +path") : "")));
                    ImGui.TableNextColumn();
                    if(ImGuiEx.IconButton((FontAwesomeIcon)'\ue50b', "DeleFc", enabled: ImGuiEx.Ctrl))
                    {
                        new TickScheduler(() => C.HousePathDatas.RemoveAll(z => !z.IsPrivate && z.CID == charaData.CID));
                    }
                    ImGuiEx.Tooltip(Loc.T("Remove FC house registration. Hold CTRL and click."));
                    if(fc.PathToEntrance.Count > 0)
                    {
                        ImGui.SameLine();
                        if(ImGuiEx.IconButton((FontAwesomeIcon)'\ue566', "DeleFcPath", enabled: ImGuiEx.Ctrl))
                        {
                            fc.PathToEntrance.Clear();
                        }
                        ImGuiEx.Tooltip(Loc.T("Remove path to FC house. Hold CTRL and click."));
                    }
                }
                else
                {
                    ImGuiEx.TextV(ImGuiColors.DalamudGrey3, Loc.T("Not registered"));
                    ImGui.TableNextColumn();
                }

                ImGui.TableNextColumn();
                if(fc == null || fc.PathToWorkshop.Count == 0)
                {
                    ImGuiEx.TextV(ImGuiColors.DalamudGrey3, Loc.T("Not registered"));
                    ImGui.TableNextColumn();
                }
                else
                {
                    ImGuiEx.TextV(Loc.F("{0} points", fc.PathToWorkshop.Count));
                    ImGui.TableNextColumn();
                    if(ImGuiEx.IconButton((FontAwesomeIcon)'\ue566', "DeleFcWorkshopPath", enabled: ImGuiEx.Ctrl))
                    {
                        fc.PathToWorkshop.Clear();
                    }
                    ImGuiEx.Tooltip(Loc.T("Remove path to workshop. Hold CTRL and click."));
                }

                ImGui.TableNextColumn();

                if(fc != null)
                {
                    if(ImGuiEx.IconButton(FontAwesomeIcon.Copy, "CopyFCPath"))
                    {
                        Copy(EzConfig.DefaultSerializationFactory.Serialize(fc)!);
                    }
                    ImGuiEx.Tooltip(Loc.T("Copy free company registration data to clipboard"));
                    ImGui.SameLine();
                }

                ImGui.TableNextColumn();
                if(ImGuiEx.IconButton(FontAwesomeIcon.Paste, "PasteFC"))
                {
                    ImportFromClipboard(charaData.CID, false);
                }
                ImGuiEx.Tooltip(Loc.T("Paste free company registration data from clipboard"));
                ImGui.PopID();
            }

            ImGui.EndTable();
            DragDropPathData.End();
        }
        C.HousePathDatas.Clear();
        foreach(var x in charaDatas)
        {
            if(x.Private != null) C.HousePathDatas.Add(x.Private);
            if(x.FC != null) C.HousePathDatas.Add(x.FC);
        }
    }

    private static void ImportFromClipboard(ulong cid, bool isPrivate)
    {
        new TickScheduler(() =>
        {
            try
            {
                var data = EzConfig.DefaultSerializationFactory.Deserialize<HousePathData>(Paste()!) ?? throw new NullReferenceException("No suitable data forund in clipboard");
                if(!data.GetType().GetFieldPropertyUnions().All(x => x.GetValue(data) != null)) throw new NullReferenceException("Clipboard contains invalid data");
                var existingData = C.HousePathDatas.FirstOrDefault(x => x.CID == cid && x.IsPrivate == isPrivate);
                var same = existingData != null && existingData.Ward == data.Ward && existingData.Plot == data.Plot && existingData.ResidentialDistrict == data.ResidentialDistrict;
                if(same || ImGuiEx.Ctrl)
                {
                    data.CID = cid;
                    var index = C.HousePathDatas.IndexOf(s => s.CID == data.CID && s.IsPrivate == isPrivate);
                    if(index == -1)
                    {
                        C.HousePathDatas.Add(data);
                    }
                    else
                    {
                        C.HousePathDatas[index] = data;
                    }
                }
                else
                {
                    Notify.Error(Loc.F("A different {0} is already registered for this character. If you want to override it, hold CTRL and click paste button.", (isPrivate ? Loc.T("private house plot") : Loc.T("FC house plot"))));
                }
            }
            catch(Exception e)
            {
                Notify.Error(e.Message);
                e.Log();
            }
        });
    }

    private static void DrawFC()
    {
        var data = Utils.GetFCPathData();
        DrawHousingData(data, false);
    }

    private static void DrawPrivate()
    {
        var data = Utils.GetPrivatePathData();
        DrawHousingData(data, true);
    }

    private static void DrawCustom()
    {
        if(TryGetCurrentPlotInfo(out var kind, out var ward, out var plot))
        {
            if(C.HousePathDatas.TryGetFirst(x => x.ResidentialDistrict == kind && x.Ward == ward && x.Plot == plot, out var regData))
            {
                ImGuiEx.TextWrapped(Loc.F("This house is already registered as {0} for character {1} and can not be registered as a custom house.", (regData.IsPrivate ? Loc.T("private house") : Loc.T("FC house")), Utils.GetCharaName(regData.CID)));
            }
            else
            {
                var data = C.CustomHousePathDatas.FirstOrDefault(x => x.Ward == ward && x.Plot == plot && x.ResidentialDistrict == kind);
                if(data == null)
                {
                    if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Plus, Loc.T("Register this house as custom house")))
                    {
                        C.CustomHousePathDatas.Add(new()
                        {
                            ResidentialDistrict = kind,
                            Plot = plot,
                            Ward = ward
                        });
                    }
                }
                else
                {
                    if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Trash, Loc.T("Unregister this house"), ImGuiEx.Ctrl))
                    {
                        new TickScheduler(() => C.CustomHousePathDatas.Remove(data));
                    }
                    ImGuiEx.Tooltip(Loc.T("Hold CTRL and click"));
                    DrawHousingData_DrawPath(data, false, kind, ward, plot);
                }
            }
        }
        else
        {
            ImGuiEx.TextWrapped(Loc.T($"Please navigate to the plot to register it as custom house. Registering custom house will allow it's path to be used for shared estate teleports and address book teleports."));
        }
    }

    private static void DrawHousingData(HousePathData? data, bool isPrivate)
    {
        var plotDataAvailable = TryGetCurrentPlotInfo(out var kind, out var ward, out var plot);
        if(data == null)
        {
            ImGuiEx.Text(Loc.T($"No data found. "));
            if(plotDataAvailable && Player.IsInHomeWorld)
            {
                if(ImGui.Button(Loc.F("Register {0}, ward {1}, plot {2} as {3} house.", kind.GetName(), ward + 1, plot + 1, (isPrivate ? Loc.T("private") : Loc.T("free company")))))
                {
                    var newData = new HousePathData()
                    {
                        CID = Player.CID,
                        Plot = plot,
                        Ward = ward,
                        ResidentialDistrict = kind,
                        IsPrivate = isPrivate
                    };
                    C.HousePathDatas.Add(newData);
                }
            }
            else
            {
                ImGuiEx.Text(Loc.T($"Go to your plot to register the data."));
            }
        }
        else
        {
            ImGuiEx.TextWrapped(ImGuiColors.ParsedGreen, Loc.F("{0}, Ward {1}, Plot {2} is registered as {3} house.", data.ResidentialDistrict.GetName(), data.Ward + 1, data.Plot + 1, (data.IsPrivate ? Loc.T("private") : Loc.T("free company"))));
            if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Trash, Loc.T("Remove registration"), ImGuiEx.Ctrl))
            {
                C.HousePathDatas.Remove(data);
            }
            ImGuiEx.Tooltip(Loc.T("Hold CTRL and click"));
            ImGui.Checkbox(Loc.T("Override teleport behavior"), ref data.EnableHouseEnterModeOverride);
            if(data.EnableHouseEnterModeOverride)
            {
                ImGui.SameLine();
                ImGui.SetNextItemWidth(150f.Scale());
                ImGuiEx.EnumCombo("##override", ref data.EnterModeOverride, UISettings.HouseEnterModeNames());
            }
            DrawHousingData_DrawPath(data, isPrivate, kind, ward, plot);
        }
    }

    public static void DrawHousingData_DrawPath(HousePathData data, bool isPrivate, ResidentialAetheryteKind kind, int ward, int plot)
    {
        if(data.ResidentialDistrict == kind && data.Ward == ward && data.Plot == plot)
        {
            if(!Utils.IsInsideHouse())
            {
                var path = data.PathToEntrance;
                new NuiBuilder()
                    .Section(Loc.T("Path to house"))
                    .Widget(() =>
                    {
                        ImGuiEx.TextWrapped(Loc.T($"Create path from plot entrance to house entrance. A path should have it's first point slightly inside your plot to which you can run in a straight line after teleporting and last point next to house entrance from where you can enter the house."));

                        ImGui.PushID($"path{isPrivate}");
                        DrawPathEditor(path, data);
                        ImGui.PopID();

                    }).Draw();
            }
            else if(!isPrivate)
            {
                var path = data.PathToWorkshop;
                new NuiBuilder()
                    .Section(Loc.T("Path to workshop"))
                    .Widget(() =>
                    {
                        ImGuiEx.TextWrapped(Loc.T($"Create path from house entrance to workshop/private chambers entrance."));

                        ImGui.PushID($"workshop");
                        DrawPathEditor(path, data);
                        ImGui.PopID();

                    }).Draw();
            }
            else
            {
                ImGuiEx.TextWrapped(Loc.T("Go to registered plot to edit path"));
            }
        }
        else
        {
            ImGuiEx.TextWrapped(Loc.T("Go to registered plot to edit path"));
        }
    }

    public static void DrawPathEditor(List<Vector3> path, HousePathData? data = null)
    {
        if(!TerritoryWatcher.IsDataReliable())
        {
            ImGuiEx.Text(EColor.RedBright, Loc.T($"You can not edit house path right now. \nPlease exit and enter your house."));
            return;
        }
        if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Plus, Loc.T("Add to the end of the list")))
        {
            path.Add(Player.Position);
        }
        ImGui.SameLine();
        if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Plus, Loc.T("Add to the beginning of the list")))
        {
            path.Insert(0, Player.Position);
        }
        if(data != null)
        {
            var entryPoint = Utils.GetPlotEntrance(data.ResidentialDistrict.GetResidentialTerritory(), data.Plot);
            if(entryPoint != null)
            {
                ImGui.SameLine();
                if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Play, Loc.T("Test"), data.ResidentialDistrict.GetResidentialTerritory() == P.Territory && Vector3.Distance(Player.Position, entryPoint.Value) < 10f))
                {
                    P.FollowPath.Move(data.PathToEntrance, true);
                }
                ImGui.SameLine();
                if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Play, Loc.T("Test Workshop"), data.PathToWorkshop.Count > 0 && Utils.IsInsideHouse()))
                {
                    P.FollowPath.Move(data.PathToWorkshop, true);
                }
                if(ImGui.IsItemHovered())
                {
                    ImGuiEx.Tooltip(Loc.F("ResidentialDistrict territory: {0}\r\nPlayer territory: {1}\r\nDistance to entry point: {2}", data.ResidentialDistrict.GetResidentialTerritory(), P.Territory, Vector3.Distance(Player.Position, entryPoint.Value)));
                }
            }
        }
        PathDragDrop.Begin();
        if(ImGui.BeginTable($"pathtable", 4, ImGuiTableFlags.NoSavedSettings | ImGuiTableFlags.RowBg | ImGuiTableFlags.Borders | ImGuiTableFlags.SizingFixedFit))
        {
            ImGui.TableSetupColumn("##num");
            ImGui.TableSetupColumn("##move");
            ImGui.TableSetupColumn(Loc.T("Coords"), ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn("##control");
            ImGui.TableHeadersRow();

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TableNextColumn();
            ImGui.TableNextColumn();
            ImGuiEx.Text(Loc.T($"Entrance to plot"));

            for(var i = 0; i < path.Count; i++)
            {
                ImGui.PushID($"point{i}");
                var p = path[i];
                ImGui.TableNextRow();
                PathDragDrop.SetRowColor(p.ToString());
                ImGui.TableNextColumn();
                PathDragDrop.NextRow();
                ImGuiEx.TextV($"{i + 1}");
                ImGui.TableNextColumn();
                PathDragDrop.DrawButtonDummy(p, path, i);
                Visualise();
                ImGui.TableNextColumn();
                ImGuiEx.TextV($"{p:F1}");
                Visualise();

                ImGui.TableNextColumn();
                if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.MapPin, Loc.T("To my position")))
                {
                    path[i] = Player.Position;
                }
                Visualise();
                ImGui.SameLine();
                if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Trash, Loc.T("Delete"), ImGuiEx.Ctrl))
                {
                    var toRem = i;
                    new TickScheduler(() => path.RemoveAt(toRem));
                }
                ImGuiEx.Tooltip(Loc.T("Hold CTRL and click"));
                Visualise();
                ImGui.PopID();

                void Visualise()
                {
                    if(ImGui.IsItemHovered() && Splatoon.IsConnected())
                    {
                        var e = new Element(ElementType.CircleAtFixedCoordinates);
                        e.SetRefCoord(p);
                        e.Filled = false;
                        e.thicc = 2f;
                        e.radius = (Environment.TickCount64 % 1000f / 1000f) * 2f;
                        Splatoon.DisplayOnce(e);
                    }
                }
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TableNextColumn();
            ImGui.TableNextColumn();
            ImGuiEx.Text(Loc.T($"Entrance to the house"));

            ImGui.EndTable();
        }
        PathDragDrop.End();

        S.Ipc.SplatoonManager.RenderPath(path, false, true);
    }

    private static bool IsOutside()
    {
        return S.Data.ResidentialAethernet.ZoneInfo.ContainsKey(P.Territory);
    }

    public static bool TryGetCurrentPlotInfo(out ResidentialAetheryteKind kind, out int ward, out int plot)
    {
        var h = HousingManager.Instance();
        if(h != null)
        {
            ward = h->GetCurrentWard();
            plot = h->GetCurrentPlot();
            if(ward < 0 || plot < 0)
            {
                kind = default;
                return false;
            }
            kind = Utils.GetResidentialAetheryteByTerritoryType(P.Territory) ?? 0;
            return kind != 0;
        }
        kind = default;
        ward = default;
        plot = default;
        return false;
    }
}
