using ECommons.Configuration;
using ECommons.ExcelServices;
using ECommons.GameHelpers;
using FFXIVClientStructs.FFXIV.Client.UI;
using Lifestream.Data;
using Lifestream.Enums;
using Lifestream.Tasks.Shortcuts;
using Lumina.Excel.Sheets;
using NightmareUI;
using NightmareUI.Censoring;
using NightmareUI.PrimaryUI;
using System.Globalization;
using TerraFX.Interop.Windows;
using Action = System.Action;

namespace Lifestream.GUI;

internal static unsafe class UISettings
{
    private static string AddNew = "";

    internal static Dictionary<HouseEnterMode, string> HouseEnterModeNames() => new()
    {
        [HouseEnterMode.None] = Loc.Label("None"),
        [HouseEnterMode.Walk_to_door] = Loc.Label("Walk to door"),
        [HouseEnterMode.Enter_house] = Loc.Label("Enter house"),
        [HouseEnterMode.Enter_workshop] = Loc.Label("Enter workshop"),
    };

    internal static void Draw()
    {
        NuiTools.ButtonTabs([[new(Loc.T("General"), () => Wrapper(DrawGeneral)), new(Loc.T("Overlay"), () => Wrapper(DrawOverlay))], [new(Loc.T("Expert"), () => Wrapper(DrawExpert)), new(Loc.T("Service Accounts"), () => Wrapper(UIServiceAccount.Draw)), new(Loc.T("Travel Block"), TabTravelBan.Draw)]]);
    }

    private static void Wrapper(Action action)
    {
        ImGui.Dummy(new(5f));
        action();
    }

    private static void DrawGeneral()
    {
        new NuiBuilder()
        .Section(Loc.T("Teleport Configuration"))
        .Widget(() =>
        {
            ImGui.SetNextItemWidth(200f.Scale());
            ImGuiEx.EnumCombo(Loc.Label("Teleport world change gateway"), ref C.WorldChangeAetheryte, Lang.WorldChangeAetherytes.ToDictionary(x => x.Key, x => Loc.Label(x.Value)));
            ImGuiEx.HelpMarker(Loc.T($"Where would you like to teleport for world changes"));
            ImGui.Checkbox(Loc.T($"Teleport to specific aethernet destination after world/dc visit"), ref C.WorldVisitTPToAethernet);
            if(C.WorldVisitTPToAethernet)
            {
                ImGui.Indent();
                ImGui.SetNextItemWidth(250f.Scale());
                ImGui.InputText(Loc.T("Aethernet destination, as if you'd use in \"/li\" command"), ref C.WorldVisitTPTarget, 50);
                ImGui.Checkbox(Loc.T($"Only teleport from command but not from overlay"), ref C.WorldVisitTPOnlyCmd);
                ImGui.Unindent();
            }
            ImGui.Checkbox(Loc.T($"Add firmament location into Foundation aetheryte"), ref C.Firmament);
            ImGui.Checkbox(Loc.T($"Automatically leave non cross-world party upon changing world"), ref C.LeavePartyBeforeWorldChange);
            ImGui.Checkbox(Loc.T($"Show teleport destination in chat"), ref C.DisplayChatTeleport);
            ImGui.Checkbox(Loc.T($"Show teleport destination in popup notifications"), ref C.DisplayPopupNotifications);
            ImGui.Checkbox(Loc.T("Retry same-world failed world visits"), ref C.RetryWorldVisit);
            ImGui.Indent();
            ImGui.SetNextItemWidth(100f.Scale());
            ImGui.InputInt(Loc.T("Interval between retries, seconds##2"), ref C.RetryWorldVisitInterval.ValidateRange(1, 120));
            ImGui.SameLine();
            ImGuiEx.Text(Loc.T("+ up to"));
            ImGui.SameLine();
            ImGui.SetNextItemWidth(100f.Scale());
            ImGui.InputInt(Loc.T("seconds##2"), ref C.RetryWorldVisitIntervalDelta.ValidateRange(0, 120));
            ImGuiEx.HelpMarker(Loc.T("To make it appear less bot-like"));
            ImGui.Unindent();
            //ImGui.Checkbox("Use Return instead of Teleport when possible", ref C.UseReturn);
            //ImGuiEx.HelpMarker("This includes any IPC calls");
            ImGui.Checkbox(Loc.T("Enable tray notifications upon travel completion"), ref C.EnableNotifications);
            ImGuiEx.PluginAvailabilityIndicator([new("NotificationMaster")]);
        })

        .Section(Loc.T("Shortcuts"))
        .Widget(() =>
        {
            ImGui.SetNextItemWidth(200f.Scale());
            ImGuiEx.EnumCombo(Loc.Label("\"/li\" command behavior"), ref C.LiCommandBehavior, new Dictionary<LiCommandBehavior, string>
            {
                [LiCommandBehavior.Return_to_Home_World] = Loc.Label("Return to Home World"),
                [LiCommandBehavior.Open_World_Change_Menu] = Loc.Label("Open World Change Menu"),
                [LiCommandBehavior.Open_Configuration] = Loc.Label("Open Configuration"),
                [LiCommandBehavior.Do_Nothing] = Loc.Label("Do Nothing"),
            });
            ImGui.Checkbox(Loc.T("When teleporting to your own apartment, enter inside"), ref C.EnterMyApartment);
            ImGui.SetNextItemWidth(150f.Scale());
            ImGuiEx.EnumCombo(Loc.Label("When teleporting to your/fc house, perform this action"), ref C.HouseEnterMode, HouseEnterModeNames());
            ImGui.SetNextItemWidth(150f.Scale());
            if(ImGui.BeginCombo(Loc.T("Preferred Inn"), Utils.GetInnNameFromTerritory(C.PreferredInn), ImGuiComboFlags.HeightLarge))
            {
                foreach(var x in (uint[])[0, .. TaskPropertyShortcut.InnData.Keys])
                {
                    if(ImGui.Selectable(Utils.GetInnNameFromTerritory(x), x == C.PreferredInn)) C.PreferredInn = x;
                }
                ImGui.EndCombo();
            }
            if(Player.CID != 0)
            {
                ImGui.SetNextItemWidth(150f.Scale());
                var pref = C.PreferredSharedEstates.SafeSelect(Player.CID);
                var name = pref switch
                {
                    (0, 0, 0) => Loc.T("First available"),
                    (-1, 0, 0) => Loc.T("Disable"),
                    _ => Loc.F("{0}, W{1}, P{2}", ExcelTerritoryHelper.GetName((uint)pref.Territory), pref.Ward, pref.Plot)
                };
                if(ImGui.BeginCombo(Loc.F("Preferred shared estate for {0}", Player.NameWithWorld), name))
                {
                    foreach(var x in Svc.AetheryteList.Where(x => x.IsSharedHouse))
                    {
                        if(ImGui.RadioButton(Loc.T("First available"), pref == default))
                        {
                            C.PreferredSharedEstates.Remove(Player.CID);
                        }
                        if(ImGui.RadioButton(Loc.T("Disable"), pref == (-1, 0, 0)))
                        {
                            C.PreferredSharedEstates[Player.CID] = (-1, 0, 0);
                        }
                        if(ImGui.RadioButton(Loc.F("{0}, Ward {1}, Plot {2}", ExcelTerritoryHelper.GetName(x.TerritoryId), x.Ward, x.Plot), pref == ((int)x.TerritoryId, x.Ward, x.Plot)))
                        {
                            C.PreferredSharedEstates[Player.CID] = ((int)x.TerritoryId, x.Ward, x.Plot);
                        }
                    }
                    ImGui.EndCombo();
                }
            }
            ImGui.Separator();
            ImGuiEx.Text(Loc.T("\"/li auto\" command priority:"));
            var prio = C.PropertyPrio;
            var custom = C.PropertyPrioOverrides.TryGetValue(Player.CID, out var value);
            if(custom)
            {
                prio = value;
            }

            if(Player.Available)
            {
                ImGuiEx.Text(Loc.F("For {0}:", Censor.Character(Player.NameWithWorld)));
                ImGui.Indent();
                if(ImGui.RadioButton(Loc.T("Use Global Settings"), !custom))
                {
                    C.PropertyPrioOverrides.Remove(Player.CID);
                }
                ImGui.SameLine();

                if(ImGui.RadioButton(Loc.T("Use Individual Settings"), custom))
                {
                    if(!custom)
                    {
                        C.PropertyPrioOverrides[Player.CID] = [];
                    }
                }
                ImGui.Unindent();
            }
            else
            {
                ImGuiEx.TextV(Loc.T($"Editing Global Settings:"));
            }
            ImGui.SameLine();
            if(ImGuiEx.IconButton($"\uf2ea"))
            {
                prio.Clear();
            }
            ImGuiEx.Tooltip(Loc.T("Reset to default order"));

            var dragDrop = Ref<ImGuiEx.RealtimeDragDrop<AutoPropertyData>>.Get(() => new("apddd", x => x.Type.ToString()));
            prio.AddRange(Enum.GetValues<TaskPropertyShortcut.PropertyType>().Where(x => x != TaskPropertyShortcut.PropertyType.Auto && !prio.Any(s => s.Type == x)).Select(x => new AutoPropertyData(false, x)));
            dragDrop.Begin();
            for(var i = 0; i < prio.Count; i++)
            {
                var d = prio[i];
                ImGui.PushID($"c{i}");
                dragDrop.NextRow();
                dragDrop.DrawButtonDummy(d, prio, i);
                ImGui.SameLine();
                ImGui.Checkbox($"{d.Type}", ref d.Enabled);
                ImGui.PopID();
            }
            dragDrop.End();

            ImGui.Separator();
        })

        .Section(Loc.T("Map Integration"))
        .Widget(() =>
        {
            ImGui.Checkbox(Loc.T("Click Aethernet Shard on map for quick teleport"), ref C.UseMapTeleport);
            ImGui.Checkbox(Loc.T("Only process when next to aetheryte in the same map"), ref C.DisableMapClickOtherTerritory);
        })

        .Section(Loc.T("Command completion"))
        .Widget(() =>
        {
            ImGuiEx.Text(Loc.T($"Suggest autocompletion when typing Lifestream commands in chat"));
            ImGui.Checkbox(Loc.T("Enable"), ref C.EnableAutoCompletion);
            ImGui.Checkbox(Loc.T("Display popup window at fixed position"), ref C.AutoCompletionFixedWindow);
            ImGui.Indent();
            ImGui.SetNextItemWidth(200f.Scale());
            ImGui.DragFloat2(Loc.T("Position"), ref C.AutoCompletionWindowOffset, 1f);
            ImGuiEx.RadioButtonBool(Loc.T("From bottom"), Loc.T("From top"), ref C.AutoCompletionWindowBottom, sameLine: true, inverted: true);
            ImGuiEx.RadioButtonBool(Loc.T("From right"), Loc.T("From left"), ref C.AutoCompletionWindowRight, sameLine: true, inverted: true);
            ImGui.Unindent();
        })

        .Section(Loc.T("Cross-Datacenter"))
        .Widget(() =>
        {
            ImGui.Checkbox(Loc.T($"Allow travelling to another data center"), ref C.AllowDcTransfer);
            ImGui.Checkbox(Loc.T($"Leave party before switching data center"), ref C.LeavePartyBeforeLogout);
            ImGui.Checkbox(Loc.T($"Teleport to gateway aetheryte before switching data center if not in sanctuary"), ref C.TeleportToGatewayBeforeLogout);
            ImGui.Checkbox(Loc.T($"Teleport to gateway aetheryte after completing data center travel"), ref C.DCReturnToGateway);
            ImGui.Checkbox(Loc.T($"Allow alternative world during DC transfer"), ref C.DcvUseAlternativeWorld);
            ImGuiEx.HelpMarker(Loc.T("If destination world isn't available but some other world on targeted data center is, it will be selected instead. Normal world visit will be enqueued after logging in."));
            ImGui.Checkbox(Loc.T($"Retry data center transfer if destination world is not available"), ref C.EnableDvcRetry);
            ImGui.Indent();
            ImGui.SetNextItemWidth(150f.Scale());
            ImGui.InputInt(Loc.T("Max retries"), ref C.MaxDcvRetries.ValidateRange(1, int.MaxValue));
            ImGui.SetNextItemWidth(150f.Scale());
            ImGui.InputInt(Loc.T("Interval between retries, seconds"), ref C.DcvRetryInterval.ValidateRange(10, 1000));
            ImGui.Unindent();
        })

        .Section(Loc.T("Address Book"))
        .Widget(() =>
        {
            ImGui.Checkbox(Loc.T($"Disable pathing to a plot"), ref C.AddressNoPathing);
            ImGuiEx.HelpMarker(Loc.T($"You will be left at a closest aetheryte to the ward"));
            ImGui.Checkbox(Loc.T($"Disable entering an apartment"), ref C.AddressApartmentNoEntry);
            ImGuiEx.HelpMarker(Loc.T($"You will be left at an entry confirmation dialogue"));
        })

        .Section(Loc.T("Movement"))
        .Checkbox(Loc.T("Use Mount when auto-moving"), () => ref C.UseMount)
        .Widget(() =>
        {
            Dictionary<int, string> mounts = [new KeyValuePair<int, string>(0, Loc.T("Mount roulette")), .. Svc.Data.GetExcelSheet<Mount>().Where(x => x.Singular != "").ToDictionary(x => (int)x.RowId, x => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(x.Singular.GetText()))];
            ImGui.SetNextItemWidth(200f);
            ImGuiEx.Combo(Loc.T("Preferred Mount"), ref C.Mount, mounts.Keys, names: mounts);
        })
        .Checkbox(Loc.T("Dismount upon arrriving to housing plot"), () => ref C.AutoDismount)
        .Checkbox(Loc.T("Use Sprint when auto-moving"), () => ref C.UseSprintPeloton)
        .Checkbox(Loc.T("Use Peloton when auto-moving"), () => ref C.UsePeloton)

        .Section(Loc.T("Character Select Menu"))
        .Checkbox(Loc.T("Enable Data center and World visit from Character Select Menu"), () => ref C.AllowDCTravelFromCharaSelect)
        .Checkbox(Loc.T("Use world visit instead of DC visit to travel to same world on guest DC"), () => ref C.UseGuestWorldTravel)

        .Section(Loc.T("Wotsit Integration"))
        .Widget(() =>
        {
            var anyChanged = ImGui.Checkbox(Loc.T("Enable Wotsit Integration for teleporting to Aethernet destinations"), ref C.WotsitIntegrationEnabled);
            ImGuiEx.PluginAvailabilityIndicator([new("Dalamud.FindAnything", "Wotsit")]);

            if(C.WotsitIntegrationEnabled)
            {
                ImGui.Indent();
                if(ImGui.Checkbox(Loc.T("Include world select window"), ref C.WotsitIntegrationIncludes.WorldSelect))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox(Loc.T("Include auto-teleport to property"), ref C.WotsitIntegrationIncludes.PropertyAuto))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox(Loc.T("Include teleport to private estate"), ref C.WotsitIntegrationIncludes.PropertyPrivate))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox(Loc.T("Include teleport to free company estate"), ref C.WotsitIntegrationIncludes.PropertyFreeCompany))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox(Loc.T("Include teleport to apartment"), ref C.WotsitIntegrationIncludes.PropertyApartment))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox(Loc.T("Include teleport to inn room"), ref C.WotsitIntegrationIncludes.PropertyInn))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox(Loc.T("Include teleport to grand company"), ref C.WotsitIntegrationIncludes.GrandCompany))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox(Loc.T("Include teleport to market board"), ref C.WotsitIntegrationIncludes.MarketBoard))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox(Loc.T("Include teleport to island sanctuary"), ref C.WotsitIntegrationIncludes.IslandSanctuary))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox(Loc.T("Include auto-teleport to aethernet destinations"), ref C.WotsitIntegrationIncludes.AetheryteAethernet))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox(Loc.T("Include address book entries"), ref C.WotsitIntegrationIncludes.AddressBook))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox(Loc.T("Include custom aliases"), ref C.WotsitIntegrationIncludes.CustomAlias))
                {
                    anyChanged = true;
                }
                ImGui.Unindent();
            }

            if(anyChanged)
            {
                PluginLog.Debug("Wotsit integration settings changed, re-initializing immediately");
                S.Ipc.WotsitManager.TryClearWotsit();
                S.Ipc.WotsitManager.MaybeTryInit(true);
            }
        })

        .Draw();
    }

    private static void DrawOverlay()
    {
        new NuiBuilder()
        .Section(Loc.T("General Overlay Settings"))
        .Widget(() =>
        {
            ImGui.Checkbox(Loc.T("Enable Overlay"), ref C.Enable);
            if(C.Enable)
            {
                ImGui.Indent();
                ImGui.Checkbox(Loc.T($"Display Aethernet menu"), ref C.ShowAethernet);
                ImGui.Checkbox(Loc.T($"Display World Visit menu"), ref C.ShowWorldVisit);
                ImGui.Checkbox(Loc.T($"Display Housing Ward buttons"), ref C.ShowWards);

                UtilsUI.NextSection();

                ImGui.Checkbox(Loc.T("Fixed Lifestream Overlay position"), ref C.FixedPosition);
                if(C.FixedPosition)
                {
                    ImGui.Indent();
                    ImGui.SetNextItemWidth(200f.Scale());
                    ImGuiEx.EnumCombo(Loc.Label("Horizontal base position"), ref C.PosHorizontal, new Dictionary<BasePositionHorizontal, string>
                    {
                        [BasePositionHorizontal.Middle] = Loc.Label("Middle"),
                        [BasePositionHorizontal.Left] = Loc.Label("Left"),
                        [BasePositionHorizontal.Right] = Loc.Label("Right"),
                    });
                    ImGui.SetNextItemWidth(200f.Scale());
                    ImGuiEx.EnumCombo(Loc.Label("Vertical base position"), ref C.PosVertical, new Dictionary<BasePositionVertical, string>
                    {
                        [BasePositionVertical.Middle] = Loc.Label("Middle"),
                        [BasePositionVertical.Top] = Loc.Label("Top"),
                        [BasePositionVertical.Bottom] = Loc.Label("Bottom"),
                    });
                    ImGui.SetNextItemWidth(200f.Scale());
                    ImGui.DragFloat2(Loc.T("Offset"), ref C.Offset);

                    ImGui.Unindent();
                }

                UtilsUI.NextSection();

                ImGui.SetNextItemWidth(100f.Scale());
                fixed(int* ptr = &C.ButtonWidthArray[0])
                fixed(byte* sptr = Loc.U8("Button left/right padding", nullTerminated: true, stableId: true))
                {
                    ImGuiNative.InputInt3(sptr, ptr, ImGuiInputTextFlags.None);
                }
                ImGui.SetNextItemWidth(100f.Scale());
                ImGui.InputInt(Loc.T("Aetheryte button top/bottom padding"), ref C.ButtonHeightAetheryte);
                ImGui.SetNextItemWidth(100f.Scale());
                ImGui.InputInt(Loc.T("World button top/bottom padding"), ref C.ButtonHeightWorld);
                ImGui.Unindent();

                ImGui.Checkbox(Loc.T("Left-align text on buttons"), ref C.LeftAlignButtons);
                if(C.LeftAlignButtons)
                {
                    ImGui.SetNextItemWidth(100f);
                    ImGui.DragInt(Loc.T("Left padding, spaces"), ref C.LeftAlignPadding, 0.1f, 0, 20);
                }
            }
        })

        .Section(Loc.T("Instance changer"))
        .Checkbox(Loc.T("Enabled"), () => ref C.ShowInstanceSwitcher)
        .Checkbox(Loc.T("Retry on failure"), () => ref C.InstanceSwitcherRepeat)
        .Checkbox(Loc.T("Return to the ground when flying before changing instance"), () => ref C.EnableFlydownInstance)
        .Widget(Loc.T("Display instance number in Server Info Bar"), (x) =>
        {
            if(ImGui.Checkbox(x, ref C.EnableDtrBar))
            {
                S.DtrManager.Refresh();
            }
        })
        .SliderInt(150f, Loc.T("Extra button height"), () => ref C.InstanceButtonHeight, 0, 50)
        .Widget(Loc.T("Reset Instance Data"), (x) =>
        {
            if(ImGuiEx.Button(x, C.PublicInstances.Count > 0))
            {
                C.PublicInstances.Clear();
                EzConfig.Save();
            }
        })

        .Section(Loc.T("Game Window Integration"))
        .Checkbox(Loc.T($"Hide Lifestream if the following game windows are open"), () => ref C.HideAddon)
        .If(() => C.HideAddon)
        .Widget(() =>
        {
            if(ImGui.BeginTable("HideAddonTable", 2, ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.BordersOuter | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingFixedFit))
            {
                ImGui.TableSetupColumn("col1", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn("col2");

                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                ImGuiEx.SetNextItemFullWidth();
                ImGui.InputTextWithHint("##addnew", Loc.T("Window name... /xldata ai - to find it"), ref AddNew, 100);
                ImGui.TableNextColumn();
                if(ImGuiEx.IconButton(FontAwesomeIcon.Plus))
                {
                    C.HideAddonList.Add(AddNew);
                    AddNew = "";
                }

                List<string> focused = [];
                try
                {
                    foreach(var x in RaptureAtkUnitManager.Instance()->FocusedUnitsList.Entries)
                    {
                        if(x.Value == null) continue;
                        focused.Add(x.Value->NameString);
                    }
                }
                catch(Exception e) { e.Log(); }

                if(focused != null)
                {
                    foreach(var name in focused)
                    {
                        if(name == null) continue;
                        if(C.HideAddonList.Contains(name)) continue;
                        ImGui.TableNextRow();
                        ImGui.TableNextColumn();
                        ImGuiEx.TextV(EColor.Green, Loc.F("Focused: {0}", name));
                        ImGui.TableNextColumn();
                        ImGui.PushID(name);
                        if(ImGuiEx.IconButton(FontAwesomeIcon.Plus))
                        {
                            C.HideAddonList.Add(name);
                        }
                        ImGui.PopID();
                    }
                }

                ImGui.TableNextRow();
                ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg0, 0x88888888);
                ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg1, 0x88888888);
                ImGui.TableNextColumn();
                ImGui.Dummy(new Vector2(5f));

                foreach(var s in C.HideAddonList)
                {
                    ImGui.PushID(s);
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn();
                    ImGuiEx.TextV(focused.Contains(s) ? EColor.Green : null, s);
                    ImGui.TableNextColumn();
                    if(ImGuiEx.IconButton(FontAwesomeIcon.Trash))
                    {
                        new TickScheduler(() => C.HideAddonList.Remove(s));
                    }
                    ImGui.PopID();
                }

                ImGui.EndTable();
            }
        })
        .EndIf()
        .Draw();

        if(C.Hidden.Count > 0)
        {
            new NuiBuilder()
            .Section(Loc.T("Hidden Aetherytes"))
            .Widget(() =>
            {
                uint toRem = 0;
                foreach(var x in C.Hidden)
                {
                    ImGuiEx.Text($"{Svc.Data.GetExcelSheet<Aetheryte>().GetRowOrDefault(x)?.AethernetName.ValueNullable?.Name.ToString() ?? x.ToString()}");
                    ImGui.SameLine();
                    if(ImGui.SmallButton(Loc.F("Delete##{0}", x)))
                    {
                        toRem = x;
                    }
                }
                if(toRem > 0)
                {
                    C.Hidden.Remove(toRem);
                }
            })
            .Draw();
        }
    }

    private static void DrawExpert()
    {
        new NuiBuilder()
        .Section(Loc.T("Expert Settings"))
        .Widget(() =>
        {
            ImGui.Checkbox(Loc.T($"Slow down aetheryte teleporting"), ref C.SlowTeleport);
            ImGuiEx.HelpMarker(Loc.T($"Slows down aethernet teleportation by specified amount."));
            if(C.SlowTeleport)
            {
                ImGui.Indent();
                ImGui.SetNextItemWidth(200f.Scale());
                ImGui.DragInt(Loc.T("Teleport delay (ms)"), ref C.SlowTeleportThrottle);
                ImGui.Unindent();
            }
            ImGuiEx.CheckboxInverted(Loc.T($"Skip waiting until game screen is ready"), ref C.WaitForScreenReady);
            ImGuiEx.HelpMarker(Loc.T($"Enable this option for faster teleports but be careful that you may get stuck."));
            ImGui.Checkbox(Loc.T($"Hide progress bar"), ref C.NoProgressBar);
            ImGuiEx.HelpMarker(Loc.T($"Hiding progress bar leaves you with no way to stop Lifestream from executing it's tasks."));
            ImGuiEx.CheckboxInverted(Loc.T($"Don't walk to nearby aetheryte on world change command from greater distance"), ref C.WalkToAetheryte);
            ImGui.Checkbox(Loc.T($"Progress overlay at top of the sreen"), ref C.ProgressOverlayToTop);
            ImGui.Checkbox(Loc.T("Allow custom alias and house alias to override built-in commands"), ref C.AllowCustomOverrides);
            ImGui.Indent();
            ImGuiEx.TextWrapped(EColor.RedBright, Loc.T("Warning! Other plugins may rely on built-in commands. Ensure that it is not the case if you decide to enable this option and override commands."));
            ImGui.Unindent();
        })
        .Draw();
    }
}
