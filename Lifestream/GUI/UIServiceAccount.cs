namespace Lifestream.GUI;

internal static class UIServiceAccount
{
    internal static void Draw()
    {
        ImGuiEx.TextWrapped(Loc.T($"If you own more than 1 service accounts, you must assign each character to the correct service account.\nTo make character appear in this list, please log into it."));
        ImGui.Checkbox(Loc.T($"Get service account data from AutoRetainer"), ref C.UseAutoRetainerAccounts);
        List<string> ManagedByAR = [];
        if(P.AutoRetainerApi?.Ready == true && C.UseAutoRetainerAccounts)
        {
            var chars = P.AutoRetainerApi.GetRegisteredCharacters();
            foreach(var c in chars)
            {
                var data = P.AutoRetainerApi.GetOfflineCharacterData(c);
                if(data != null)
                {
                    var name = $"{data.Name}@{data.World}";
                    ManagedByAR.Add(name);
                    ImGui.SetNextItemWidth(150f.Scale());
                    if(ImGui.BeginCombo($"{name}", data.ServiceAccount == -1 ? Loc.T("Not selected") : Loc.F("Service account {0}", data.ServiceAccount + 1)))
                    {
                        for(var i = 0; i < 10; i++)
                        {
                            if(ImGui.Selectable(Loc.F("Service account {0}", i + 1)))
                            {
                                C.ServiceAccounts[name] = i;
                                data.ServiceAccount = i;
                                P.AutoRetainerApi.WriteOfflineCharacterData(data);
                                Notify.Info(Loc.T($"Setting saved to AutoRetainer"));
                            }
                        }
                        ImGui.EndCombo();
                    }
                    ImGui.SameLine();
                    ImGuiEx.Text(ImGuiColors.DalamudRed, Loc.T($"Managed by AutoRetainer"));
                }
            }
        }
        foreach(var x in C.ServiceAccounts)
        {
            if(ManagedByAR.Contains(x.Key)) continue;
            ImGui.SetNextItemWidth(150f.Scale());
            if(ImGui.BeginCombo($"{x.Key}", x.Value == -1 ? Loc.T("Not selected") : Loc.F("Service account {0}", x.Value + 1)))
            {
                for(var i = 0; i < 10; i++)
                {
                    if(ImGui.Selectable(Loc.F("Service account {0}", i + 1))) C.ServiceAccounts[x.Key] = i;
                }
                ImGui.EndCombo();
            }
            ImGui.SameLine();
            if(ImGui.Button(Loc.T("Delete")))
            {
                new TickScheduler(() => C.ServiceAccounts.Remove(x.Key));
            }
        }
    }
}
