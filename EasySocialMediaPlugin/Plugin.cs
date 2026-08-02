using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Objects;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.Command;
using Dalamud.Game.Gui.ContextMenu;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace EasySocialMediaPlugin;

public sealed class Plugin : IDalamudPlugin
{
    private const string CommandName = "/social";
    private static readonly TimeSpan LookupTimeout = TimeSpan.FromSeconds(10);

    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static IContextMenu ContextMenu { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IGameGui GameGui { get; private set; } = null!;
    [PluginService] internal static IObjectTable ObjectTable { get; private set; } = null!;
    [PluginService] internal static ITargetManager TargetManager { get; private set; } = null!;
    [PluginService] internal static IChatGui ChatGui { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;

    private PendingLookup? pendingLookup;

    public Plugin()
    {
        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open the targeted player's advertised F-list profile.",
        });

        ContextMenu.OnMenuOpened += OnMenuOpened;
        Framework.Update += OnFrameworkUpdate;
        PluginInterface.UiBuilder.OpenMainUi += ShowUsage;
        PluginInterface.UiBuilder.OpenConfigUi += ShowUsage;
        PluginInterface.UiBuilder.Draw += DrawProfileButtons;
    }

    public void Dispose()
    {
        PluginInterface.UiBuilder.Draw -= DrawProfileButtons;
        PluginInterface.UiBuilder.OpenConfigUi -= ShowUsage;
        PluginInterface.UiBuilder.OpenMainUi -= ShowUsage;
        Framework.Update -= OnFrameworkUpdate;
        ContextMenu.OnMenuOpened -= OnMenuOpened;
        CommandManager.RemoveHandler(CommandName);
        pendingLookup = null;
    }

    private void OnCommand(string command, string arguments)
    {
        if (TargetManager.Target is not IPlayerCharacter player)
        {
            ChatGui.PrintError("Easy Social Media: Target a nearby player first.");
            return;
        }

        BeginLookup(player.EntityId, player.Name.TextValue);
    }

    private void ShowUsage()
    {
        ChatGui.Print("Easy Social Media: Target a nearby player and use /social, or right-click them and choose Open F-list Profile.");
    }

    private void OnMenuOpened(IMenuOpenedArgs args)
    {
        if (args.MenuType != ContextMenuType.Default ||
            args.Target is not MenuTargetDefault target ||
            target.TargetObject is not IPlayerCharacter player)
        {
            return;
        }

        var entityId = player.EntityId;
        var playerName = player.Name.TextValue;

        args.AddMenuItem(new MenuItem
        {
            Name = "Open F-list Profile",
            PrefixChar = 'F',
            Priority = 50,
            OnClicked = _ => BeginLookup(entityId, playerName),
        });
    }

    private unsafe void BeginLookup(uint entityId, string playerName)
    {
        var inspectAgent = AgentInspect.Instance();
        if (inspectAgent == null)
        {
            ChatGui.PrintError("Easy Social Media: The character inspection service is unavailable.");
            return;
        }

        pendingLookup = new PendingLookup(entityId, playerName, DateTime.UtcNow);
        inspectAgent->ExamineCharacter(entityId);
        ChatGui.Print($"Easy Social Media: Checking {playerName}'s search comment...");
    }

    private unsafe void OnFrameworkUpdate(IFramework framework)
    {
        if (pendingLookup is not { } pending)
        {
            return;
        }

        if (DateTime.UtcNow - pending.StartedAt > LookupTimeout)
        {
            pendingLookup = null;
            ChatGui.PrintError($"Easy Social Media: Timed out reading {pending.PlayerName}'s search comment.");
            return;
        }

        var inspectAgent = AgentInspect.Instance();
        if (inspectAgent == null || inspectAgent->CurrentEntityId != pending.EntityId)
        {
            return;
        }

        if (inspectAgent->FetchSearchCommentStatus == 3)
        {
            pendingLookup = null;
            ChatGui.PrintError($"Easy Social Media: Could not read {pending.PlayerName}'s search comment.");
            return;
        }

        if (inspectAgent->FetchSearchCommentStatus != 2)
        {
            return;
        }

        var searchComment = inspectAgent->SearchComment.ToString();
        pendingLookup = null;

        if (!FListProfileResolver.TryResolve(searchComment, pending.PlayerName, out var url))
        {
            ChatGui.PrintError($"Easy Social Media: {pending.PlayerName}'s search comment does not contain /c/, /c, or c/<name>.");
            return;
        }

        OpenUrl(url);
    }

    private unsafe void DrawProfileButtons()
    {
        DrawAdventurePlateButton();
        DrawInspectButton();
    }

    private unsafe void DrawAdventurePlateButton()
    {
        var addon = GameGui.GetAddonByName<AtkUnitBase>("CharaCard");
        var agent = AgentCharaCard.Instance();
        if (!IsAddonVisible(addon) || agent == null || agent->Data == null)
        {
            return;
        }

        var playerName = agent->Data->Name.ToString();
        var searchComment = agent->Data->SearchComment.ToString();
        DrawLinkButtons(addon, "CharaCard", searchComment, playerName);
    }

    private unsafe void DrawInspectButton()
    {
        var addon = GameGui.GetAddonByName<AtkUnitBase>("CharacterInspect");
        var agent = AgentInspect.Instance();
        if (!IsAddonVisible(addon) || agent == null)
        {
            return;
        }

        var searchComment = agent->SearchComment.ToString();
        if (string.IsNullOrEmpty(searchComment))
        {
            return;
        }

        if (ObjectTable.SearchByEntityId(agent->CurrentEntityId) is not IPlayerCharacter player)
        {
            return;
        }

        DrawLinkButtons(addon, "CharacterInspect", searchComment, player.Name.TextValue);
    }

    private unsafe void DrawLinkButtons(AtkUnitBase* addon, string id, string searchComment, string playerName)
    {
        var links = new List<SocialLink>();

        if (FListProfileResolver.TryResolve(searchComment, playerName, out var flistUrl, out var flistName))
        {
            links.Add(new SocialLink(flistName, flistUrl, SocialIcon.FList, 0xFF8B5E3B));
        }

        if (TwitterResolver.TryResolve(searchComment, out var twitterUrl, out var handle))
        {
            links.Add(new SocialLink(handle, twitterUrl, SocialIcon.X, 0xFF1A1A2E));
        }

        if (CarrdResolver.TryResolve(searchComment, out var carrdUrl, out var carrdName))
        {
            links.Add(new SocialLink(carrdName, carrdUrl, SocialIcon.Carrd, 0xFF6B4C9A));
        }

        if (RefSheetResolver.TryResolve(searchComment, out var refUrl, out var refName))
        {
            links.Add(new SocialLink(refName, refUrl, SocialIcon.RefSheet, 0xFF4A7C59));
        }

        if (RpHubResolver.TryResolve(searchComment, out var rpHubUrl, out var rpHubName))
        {
            links.Add(new SocialLink(rpHubName, rpHubUrl, SocialIcon.RpHub, 0xFF2E5090));
        }

        if (links.Count > 0)
        {
            var isSelf = IsLocalPlayer(playerName);
            DrawAnchoredButtons(addon, id, links, isSelf);
        }
    }

    private static unsafe bool IsLocalPlayer(string playerName)
    {
        var uiState = FFXIVClientStructs.FFXIV.Client.Game.UI.UIState.Instance();
        if (uiState == null) return false;

        var nameSpan = uiState->PlayerState.CharacterName;
        var nullIdx = nameSpan.IndexOf((byte)0);
        if (nullIdx >= 0) nameSpan = nameSpan[..nullIdx];

        return System.Text.Encoding.UTF8.GetString(nameSpan) == playerName;
    }

    private static unsafe bool IsAddonVisible(AtkUnitBase* addon) =>
        addon != null && addon->IsReady && addon->IsVisible;

    private unsafe void DrawAnchoredButtons(AtkUnitBase* addon, string id, List<SocialLink> links, bool isSelf)
    {
        const float estimatedWidth = 140f;
        const float gap = 6f;

        var x = addon->X + addon->GetScaledWidth(true) + gap;
        var y = isSelf
            ? addon->Y + addon->GetScaledHeight(true) * 0.38f
            : addon->Y + 36f * addon->GetScale();
        if (x + estimatedWidth > ImGui.GetIO().DisplaySize.X)
        {
            x = addon->X - estimatedWidth - gap;
        }

        ImGui.SetNextWindowPos(new Vector2(x, y), ImGuiCond.Always);
        ImGui.SetNextWindowBgAlpha(0f);

        const ImGuiWindowFlags flags =
            ImGuiWindowFlags.NoDecoration |
            ImGuiWindowFlags.AlwaysAutoResize |
            ImGuiWindowFlags.NoSavedSettings |
            ImGuiWindowFlags.NoFocusOnAppearing |
            ImGuiWindowFlags.NoNav |
            ImGuiWindowFlags.NoBackground;

        if (ImGui.Begin($"##EasySocialMediaPlugin-{id}", flags))
        {
            foreach (var link in links)
            {
                DrawSocialButton(link);
            }
        }

        ImGui.End();
    }

    private void DrawSocialButton(SocialLink link)
    {
        const float iconSize = 18f;
        const float padX = 10f;
        const float padY = 7f;
        const float spacing = 7f;
        const float rounding = 6f;

        var labelSize = ImGui.CalcTextSize(link.Label);
        var buttonWidth = padX + iconSize + spacing + labelSize.X + padX;
        var buttonHeight = padY + Math.Max(iconSize, labelSize.Y) + padY;

        var cursor = ImGui.GetCursorScreenPos();
        var buttonSize = new Vector2(buttonWidth, buttonHeight);

        ImGui.PushStyleColor(ImGuiCol.Button, link.AccentColor);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, Lighten(link.AccentColor, 0.2f));
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, Lighten(link.AccentColor, 0.35f));
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, rounding);

        if (ImGui.Button($"##{link.Label}", buttonSize))
        {
            OpenUrl(link.Url);
        }

        ImGui.PopStyleVar();
        ImGui.PopStyleColor(3);

        var drawList = ImGui.GetWindowDrawList();
        var iconMin = cursor + new Vector2(padX, (buttonHeight - iconSize) / 2f);
        DrawIcon(drawList, link.Icon, iconMin, iconSize);

        var textPos = cursor + new Vector2(padX + iconSize + spacing, (buttonHeight - labelSize.Y) / 2f);
        drawList.AddText(textPos, 0xFFFFFFFF, link.Label);
    }

    private static void DrawIcon(ImDrawListPtr drawList, SocialIcon icon, Vector2 pos, float size)
    {
        switch (icon)
        {
            case SocialIcon.X:
                DrawXIcon(drawList, pos, size);
                break;
            case SocialIcon.FList:
                DrawPawIcon(drawList, pos, size);
                break;
            case SocialIcon.Carrd:
                DrawCardIcon(drawList, pos, size);
                break;
            case SocialIcon.RefSheet:
                DrawFigureIcon(drawList, pos, size);
                break;
            case SocialIcon.RpHub:
                DrawHubIcon(drawList, pos, size);
                break;
        }
    }

    private static void DrawXIcon(ImDrawListPtr drawList, Vector2 pos, float size)
    {
        const uint white = 0xFFFFFFFF;
        var thickness = size * 0.16f;
        var inset = size * 0.15f;

        var tl = pos + new Vector2(inset, inset);
        var br = pos + new Vector2(size - inset, size - inset);
        var tr = pos + new Vector2(size - inset, inset);
        var bl = pos + new Vector2(inset, size - inset);

        drawList.AddLine(tl, br, white, thickness);
        drawList.AddLine(tr, bl, white, thickness);
    }

    private static void DrawPawIcon(ImDrawListPtr drawList, Vector2 pos, float size)
    {
        const uint white = 0xFFFFFFFF;
        var cx = pos.X + size / 2f;
        var cy = pos.Y + size / 2f;

        var padRadius = size * 0.22f;
        var padCenter = new Vector2(cx, cy + size * 0.12f);
        drawList.AddCircleFilled(padCenter, padRadius, white, 12);

        var toeRadius = size * 0.11f;
        var toeOffsetY = size * 0.18f;
        var toeSpread = size * 0.2f;

        drawList.AddCircleFilled(new Vector2(cx - toeSpread, cy - toeOffsetY), toeRadius, white, 8);
        drawList.AddCircleFilled(new Vector2(cx, cy - toeOffsetY - size * 0.06f), toeRadius, white, 8);
        drawList.AddCircleFilled(new Vector2(cx + toeSpread, cy - toeOffsetY), toeRadius, white, 8);
    }

    private static void DrawCardIcon(ImDrawListPtr drawList, Vector2 pos, float size)
    {
        const uint white = 0xFFFFFFFF;
        var inset = size * 0.12f;
        var min = pos + new Vector2(inset, inset * 0.6f);
        var max = pos + new Vector2(size - inset, size - inset * 0.6f);
        var rounding = size * 0.1f;

        drawList.AddRect(min, max, white, rounding, 0, size * 0.12f);

        var lineY1 = min.Y + (max.Y - min.Y) * 0.38f;
        var lineY2 = min.Y + (max.Y - min.Y) * 0.62f;
        var lineInset = size * 0.22f;
        drawList.AddLine(new Vector2(min.X + lineInset, lineY1), new Vector2(max.X - lineInset, lineY1), white, size * 0.1f);
        drawList.AddLine(new Vector2(min.X + lineInset, lineY2), new Vector2(max.X - lineInset * 1.5f, lineY2), white, size * 0.1f);
    }

    private static void DrawFigureIcon(ImDrawListPtr drawList, Vector2 pos, float size)
    {
        const uint white = 0xFFFFFFFF;
        var cx = pos.X + size / 2f;

        var headRadius = size * 0.16f;
        var headCenter = new Vector2(cx, pos.Y + size * 0.26f);
        drawList.AddCircleFilled(headCenter, headRadius, white, 10);

        var bodyTop = pos.Y + size * 0.46f;
        var bodyBottom = pos.Y + size * 0.88f;
        var shoulderWidth = size * 0.28f;
        var hipWidth = size * 0.18f;

        var p1 = new Vector2(cx - shoulderWidth, bodyTop);
        var p2 = new Vector2(cx + shoulderWidth, bodyTop);
        var p3 = new Vector2(cx + hipWidth, bodyBottom);
        var p4 = new Vector2(cx - hipWidth, bodyBottom);
        drawList.AddQuadFilled(p1, p2, p3, p4, white);
    }

    private static void DrawHubIcon(ImDrawListPtr drawList, Vector2 pos, float size)
    {
        const uint white = 0xFFFFFFFF;
        var cx = pos.X + size / 2f;
        var cy = pos.Y + size / 2f;
        var centerRadius = size * 0.14f;
        var nodeRadius = size * 0.1f;
        var spokeLen = size * 0.32f;
        var thickness = size * 0.08f;

        drawList.AddCircleFilled(new Vector2(cx, cy), centerRadius, white, 10);

        var angles = new[] { -90f, 30f, 150f };
        foreach (var deg in angles)
        {
            var rad = deg * MathF.PI / 180f;
            var nx = cx + MathF.Cos(rad) * spokeLen;
            var ny = cy + MathF.Sin(rad) * spokeLen;
            drawList.AddLine(new Vector2(cx, cy), new Vector2(nx, ny), white, thickness);
            drawList.AddCircleFilled(new Vector2(nx, ny), nodeRadius, white, 8);
        }
    }

    private static uint Lighten(uint color, float amount)
    {
        var a = (color >> 24) & 0xFF;
        var b = (color >> 16) & 0xFF;
        var g = (color >> 8) & 0xFF;
        var r = color & 0xFF;

        r = (uint)Math.Min(255, r + (255 - r) * amount);
        g = (uint)Math.Min(255, g + (255 - g) * amount);
        b = (uint)Math.Min(255, b + (255 - b) * amount);

        return (a << 24) | (b << 16) | (g << 8) | r;
    }

    private void OpenUrl(string url)
    {
        try
        {
            ChatGui.Print($"Easy Social Media: Opening {url}");
            Util.OpenLink(url);
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Failed to open social media URL {Url}", url);
            ChatGui.PrintError("Easy Social Media: Windows could not open the profile URL.");
        }
    }

    private sealed record PendingLookup(uint EntityId, string PlayerName, DateTime StartedAt);

    private enum SocialIcon { FList, X, Carrd, RefSheet, RpHub }

    private sealed record SocialLink(string Label, string Url, SocialIcon Icon, uint AccentColor);
}
