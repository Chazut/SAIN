using System;
using EFT.UI;
using Il2CppInterop.Runtime;
using SAIN.Helpers;
using SAIN.Editor.Util;
using SAIN.Plugin;
using SAIN.Preset;
using SAIN.Preset.Shared;
using UnityEngine;
using static SAIN.Editor.RectLayout;
using static SAIN.Editor.SAINLayout;
using static SAIN.Editor.Sounds;
using ColorsClass = SAIN.Editor.Util.ColorsClass;

namespace SAIN.Editor;

public static class SAINEditor
{
    // SPT 5.0: the 4.1 "saineditor" console command is gone (ConsoleCommandAttribute is not an attribute on the interop
    // build, and the console processor was not ported). F6 (or the BepInEx "Open Editor" option) opens the editor.

    public static void Init()
    {
        CursorSettings.InitCursor();
    }

    public static bool AdvancedBotConfigs
    {
        get { return PresetHandler.EditorDefaults.AdvancedBotConfigs; }
    }

    private static void ToggleGUI()
    {
        if (!DisplayingWindow && !PresetHandler.CanEditCurrentPreset)
        {
            return;
        }
        DisplayingWindow = !DisplayingWindow;
    }

    public static bool ShiftKeyPressed;
    public static bool CtrlKeyPressed;
    private static bool ToggleKeyPressed;
    private static bool EscapeKeyPressed;

    // SPT 5.0: Unity's legacy Input is dead on IL2CPP, so keys come from Windows (only while the game is in front).
    // Read once a frame from Update: WinKeys.Down reports a key the frame it goes down, and OnGUI runs several times a frame.
    private static void CheckKeys()
    {
        ShiftKeyPressed = WinKeys.Held(KeyCode.LeftShift);
        CtrlKeyPressed = WinKeys.Held(KeyCode.LeftControl);
        ToggleKeyPressed = WinKeys.Pressed(SAINPlugin.OpenEditorConfigEntry.Value);
        EscapeKeyPressed = WinKeys.Down(KeyCode.Escape);
    }

    public static void ManualUpdate()
    {
        // If the server locks editing (forced default, presets off, or access revoked) while the panel is open, close it.
        if (DisplayingWindow && !PresetHandler.CanEditCurrentPreset)
        {
            DisplayingWindow = false;
        }

        CheckKeys();
        if (DisplayingWindow)
        {
            CursorSettings.SetUnlockCursor(0, true);
            MouseFunctions.Update();
            if (ToggleKeyPressed || EscapeKeyPressed)
            {
                ToggleGUI();
                return;
            }
        }

        if ((ToggleKeyPressed && !DisplayingWindow) || SAINPlugin.OpenEditorButton.Value)
        {
            if (SAINPlugin.OpenEditorButton.Value)
            {
                SAINPlugin.OpenEditorButton.BoxedValue = false;
                SAINPlugin.OpenEditorButton.Value = false;
            }
            ToggleGUI();
        }
    }

    public static void LateUpdate()
    {
        if (DisplayingWindow)
        {
            CursorSettings.SetUnlockCursor(0, true);
        }
    }

    public static void OnGUI()
    {
        if (DisplayingWindow)
        {
            if (!CacheCreated)
            {
                CacheCreated = true;
                ColorsClass.CreateCache();
                TexturesClass.CreateCache();
                StylesClass.CreateCache();
            }

            CursorSettings.SetUnlockCursor(0, true);
            GUIUtility.ScaleAroundPivot(ScaledPivot, Vector2.zero);
            _mainWindowFunc ??= DelegateSupport.ConvertDelegate<GUI.WindowFunction>(new Action<int>(MainWindowFunc));
            MainWindow = GUI.Window(0, MainWindow, _mainWindowFunc, "SAIN AI Settings Editor", GetStyle(Style.window));
            ConfigEditingTracker.Update();
        }
    }

    private static bool CacheCreated;

    // IL2CPP needs an Il2Cpp delegate for GUI.Window; made once and kept, so it is not collected.
    private static GUI.WindowFunction _mainWindowFunc;

    private static void MainWindowFunc(int TWCWindowID)
    {
        GUI.FocusWindow(TWCWindowID);
        // SPT 5.0: GUI.tooltip is never cleared on this build, so tooltips are tracked by SAIN (Util/Tooltips.cs).
        Tooltips.BeginWindow();
        CreateDragBar();
        CreateTopBarOptions();
        EEditorTab selectedTab = EditTabsClass.TabSelectMenu(35f, 3f, 0.5f);
        float space = DragRect.height + EditTabsClass.TabMenuRect.height;
        Space(space);
        GUITabs.CreateTabs(selectedTab);
        DrawTooltip();
    }

    private static void CreateDragBar()
    {
        GUI.DrawTexture(DragRect, DragBackgroundTexture, ScaleMode.StretchToFill, true, 0);
        GUI.Box(
            DragRect,
            $"SAIN {SAINVersionInfo.SAINVersion} GUI Editor | Preset: {SAINPlugin.LoadedPreset.Info.Name}",
            GetStyle(Style.dragBar)
        );
        GUI.DragWindow(DragRect);
    }

    public static string ExceptionString = string.Empty;

    private static readonly GUIContent SaveContent = new(
        "Save All Changes",
        $"Save all changes to the SAIN server mod for preset '{SAINPlugin.LoadedPreset.Info.Name}'"
    );

    private static void CreateTopBarOptions()
    {
        SaveContent.tooltip = ConfigEditingTracker.GetUnsavedValuesString();

        var style = GetStyle(Style.botTypeGrid);
        var oldAlignment = style.alignment;
        style.alignment = TextAnchor.MiddleCenter;

        bool advancedEnabled = PresetHandler.EditorDefaults.AdvancedBotConfigs;
        string status = advancedEnabled ? "ON" : "OFF";
        bool newValue = GUI.Toggle(AdvRect, advancedEnabled, $"Advanced Settings: [{status}]", GetStyle(Style.botTypeGrid));
        if (advancedEnabled != newValue)
        {
            PlaySound(EUISoundType.MenuEscape);
            PresetHandler.EditorDefaults.AdvancedBotConfigs = newValue;
            PresetHandler.ExportEditorDefaults();
        }

        GUI.enabled = PresetHandler.CanEditCurrentPreset;
        bool savePressed = GUI.Button(SaveAllRect, SaveContent, GetStyle(Style.botTypeGrid));
        Tooltips.Check(SaveAllRect, SaveContent);
        if (savePressed)
        {
            PlaySound(EUISoundType.InsuranceInsured);
            SAINPresetClass.ExportAll(SAINPlugin.LoadedPreset);
        }
        GUI.enabled = true;

        if (GUI.Button(ExitRect, "X", GetStyle(Style.botTypeGrid)))
        {
            PlaySound(EUISoundType.MenuEscape);
            ToggleGUI();
        }
        style.alignment = oldAlignment;
    }

    private static void DrawTooltip()
    {
        string tooltip = Tooltips.Current;
        if (string.IsNullOrEmpty(tooltip))
        {
            //var sb = new StringBuilder();
            //
            //sb.AppendLine(Event.current.rawType.ToString());
            //sb.AppendLine(Event.current.type.ToString());
            //sb.AppendLine(Event.current.control.ToString());
            //sb.AppendLine(Event.current.commandName.ToString());
            //GUI.tooltip = sb.ToString();
            return;
        }

        const int width = 250;
        var x = Event.current.mousePosition.x;
        var y = Event.current.mousePosition.y + 15;
        if (x > Screen.width / 3)
        {
            x -= width;
        }

        var ToolTipStyle = GetStyle(Style.tooltip);
        var height = ToolTipStyle.CalcHeight(new GUIContent(tooltip), width) + 10;
        GUI.Box(new Rect(x, y, width, height), tooltip, ToolTipStyle);
    }

    public static bool DisplayingWindow
    {
        get { return CursorSettings.DisplayingWindow; }
        set { CursorSettings.DisplayingWindow = value; }
    }

    public static Rect OpenTabRect = new(0, 0, MainWindow.width, 1000f);

    private static Texture2D DragBackgroundTexture
    {
        get { return TexturesClass.GetTexture(EGraynessLevel.Mid); }
    }
}
