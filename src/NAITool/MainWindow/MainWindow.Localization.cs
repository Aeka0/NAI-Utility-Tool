using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using NAITool.Controls;
using NAITool.Models;
using NAITool.Services;
using SkiaSharp;
using Windows.ApplicationModel.DataTransfer;
using Windows.Foundation;
using Windows.Graphics;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;
using System.Runtime.InteropServices.WindowsRuntime;

namespace NAITool;

public sealed partial class MainWindow
{
    private async Task ApplySuperDropGenerationPromptAsync(StorageFile file)
    {
        byte[] bytes = await File.ReadAllBytesAsync(file.Path);
        var meta = await Task.Run(() => ImageMetadataService.ReadFromBytes(bytes));
        if (meta != null && (meta.IsNaiParsed || meta.IsSdFormat || meta.IsModelInference))
            await ImportMetadataAsync(meta);
        else
            TxtStatus.Text = Lf("metadata.no_usable_generation_metadata", file.Name);
    }

    private async Task ApplySuperDropI2IPromptAsync(StorageFile file)
    {
        byte[] bytes = await File.ReadAllBytesAsync(file.Path);
        var meta = await Task.Run(() => ImageMetadataService.ReadFromBytes(bytes));
        if (meta != null && (meta.IsNaiParsed || meta.IsSdFormat))
            await ImportMetadataAsync(meta, toI2I: true, fileName: file.Name);
        else
            TxtStatus.Text = Lf("metadata.no_usable_generation_metadata", file.Name);
    }

    private static bool HasMenuCommand(MenuFlyoutItem item, string commandId) =>
        string.Equals(item.Tag as string, commandId, StringComparison.Ordinal);

    private static bool HasMenuCommand(MenuFlyoutSubItem item, string commandId) =>
        string.Equals(item.Tag as string, commandId, StringComparison.Ordinal);

    private MenuFlyoutItem CreateLocalizedMenuItem(string commandId, string key, IconElement? icon = null)
    {
        var item = new MenuFlyoutItem
        {
            Tag = commandId,
            Text = L(key),
        };
        if (icon != null)
            item.Icon = icon;
        return item;
    }

    private MenuFlyoutSubItem CreateLocalizedSubItem(string commandId, string key, IconElement? icon = null)
    {
        var item = new MenuFlyoutSubItem
        {
            Tag = commandId,
            Text = L(key),
        };
        if (icon != null)
            item.Icon = icon;
        return item;
    }

    private void OnAppLanguageChanged(object? sender, EventArgs e)
    {
        if (IsPromptMode(_currentMode))
            SaveCurrentPromptToBuffer();

        ApplyLocalization();
        RefreshLocalizedDynamicInterface();
        ReplaceEditMenu();
        ReplaceToolMenu();
        ApplyStaticMenuAndComboTypography();
        RefreshVibeTransferPanel();
        RefreshPreciseReferencePanel();
        RefreshHistoryPanel();
        RefreshEffectsPresetCombo(_selectedEffectsPresetPath);
        RefreshEffectsPanel();

        ApplyUiFontToVisualTree(RootGrid);
        if (_advRootPanel != null)
            ApplyUiFontToVisualTree(_advRootPanel);
        TxtStatus.Text = Lf("status.language_changed", _loc.GetLanguageDisplayName(_settings.Settings.LanguageCode));
    }

    private void ApplyLanguageSelectionChecks()
    {
        string code = _settings.Settings.LanguageCode;
        foreach (var baseItem in MenuLanguage.Items)
        {
            if (baseItem is ToggleMenuFlyoutItem item && item.Tag is string languageCode)
                item.IsChecked = code == LocalizationService.NormalizeLanguageCode(languageCode);
        }
    }

    private void RefreshLanguageMenuItems()
    {
        MenuLanguage.Items.Clear();
        foreach (var language in LocalizationService.SupportedLanguages)
        {
            var item = new ToggleMenuFlyoutItem
            {
                Text = _loc.GetLanguageDisplayName(language.Code),
                Tag = language.Code,
            };
            item.Click += OnLanguageChanged;
            MenuLanguage.Items.Add(item);
            ApplyMenuTypography(item);
        }
    }

    private void ApplyLocalization()
    {
        RootGrid.Language = UiLanguageTag;
        ApplyUiFontToVisualTree(RootGrid);
        if (_advRootPanel != null)
        {
            _advRootPanel.Language = UiLanguageTag;
            ApplyUiFontToVisualTree(_advRootPanel);
        }

        Title = L("app.title");
        AppTitleText.Text = L("app.title");

        MenuFile.Title = L("menu.file");
        MenuOpenImage.Text = L("menu.file.open_image");
        MenuSave.Text = L("menu.file.save");
        MenuSaveAs.Text = L("menu.file.save_as");
        MenuSaveStripped.Text = L("menu.file.save_as_stripped");
        MenuExportCanvasMask.Text = L("menu.file.export_canvas_mask");
        MenuOpenImageFolder.Text = L("menu.file.open_folder");
        MenuExit.Text = L("menu.file.exit");

        MenuView.Title = L("menu.view");
        MenuFitToScreen.Text = L("menu.view.fit_to_screen");
        MenuActualSize.Text = L("menu.view.actual_size");
        MenuCenterView.Text = L("menu.view.center");
        MenuZoomIn.Text = L("menu.view.zoom_in");
        MenuZoomOut.Text = L("menu.view.zoom_out");

        MenuSettings.Title = L("menu.settings");
        MenuQuickTour.Text = L("menu.settings.quick_tour");
        MenuUsageSettings.Text = L("menu.settings.open");
        MenuPerformanceSettings.Text = L("menu.settings.performance");
        MenuQuotaSettings.Text = L("menu.settings.quota");
        MenuNetworkSettings.Text = L("menu.settings.network");
        MenuReverseTaggerSettings.Text = L("menu.settings.reverse_tagger");
        MenuAppearance.Text = L("menu.settings.appearance");
        MenuThemeSystem.Text = L("menu.settings.theme.system");
        MenuThemeLight.Text = L("menu.settings.theme.light");
        MenuThemeDark.Text = L("menu.settings.theme.dark");
        MenuTransparencyStandard.Text = L("menu.settings.transparency.standard");
        MenuTransparencyLesser.Text = L("menu.settings.transparency.lesser");
        MenuTransparencyOpaque.Text = L("menu.settings.transparency.opaque");
        MenuLanguage.Text = L("menu.settings.language");
        RefreshLanguageMenuItems();
        MenuDevSettings.Text = L("menu.settings.developer");
        ApplyLanguageSelectionChecks();

        MenuHelp.Title = L("menu.help");
        MenuHelpOverview.Text = L("menu.help.overview");
        MenuHelpHighlights.Text = L("menu.help.highlights");
        MenuHelpLinks.Text = L("menu.help.links");
        MenuAbout.Text = L("menu.help.about");

        WorkspaceModeGenerateTitle.Text = L("mode.generate");
        WorkspaceModeI2ITitle.Text = L("mode.i2i");
        WorkspaceModeUpscaleTitle.Text = L("mode.upscale");
        WorkspaceModeEffectsTitle.Text = L("mode.post");
        WorkspaceModeInspectTitle.Text = L("mode.inspect");
        WorkspaceModeGalleryTitle.Text = L("mode.gallery");
        WorkspaceModeGenerateDescription.Text = L("workspace.generate.description");
        WorkspaceModeI2IDescription.Text = L("workspace.i2i.description");
        WorkspaceModeUpscaleDescription.Text = L("workspace.upscale.description");
        WorkspaceModeEffectsDescription.Text = L("workspace.effects.description");
        WorkspaceModeInspectDescription.Text = L("workspace.inspect.description");
        WorkspaceModeGalleryDescription.Text = L("workspace.gallery.description");
        UpdateWorkspaceModeButton();
        UpdatePromptTabText();

        ToolTipService.SetToolTip(BtnSplitPrompt, L("tooltip.split_prompt"));
        TxtStylePrompt.PlaceholderText = L("prompt.style_placeholder");
        TxtPrompt.PlaceholderText = L("prompt.placeholder");
        TxtPrompt.EnableResizing(L("prompt.resize_help"), minimumHeight: 80);
        TxtStylePrompt.EnableResizing(L("prompt.resize_help"), minimumHeight: 34);

        TxtModelLabel.Text = L("panel.model");
        TxtSizeLabel.Text = L("panel.size");
        BtnSizePresets.Content = L("size.presets.open");
        TxtSeedLabel.Text = L("panel.seed");
        ToolTipService.SetToolTip(BtnSwapSizeDimensions, L("tooltip.swap_dimensions"));
        ToolTipService.SetToolTip(BtnSeedRandomize, L("tooltip.random_seed"));
        ToolTipService.SetToolTip(BtnSeedRestore, L("tooltip.restore_last_seed"));
        ToolTipService.SetToolTip(BtnBrush, L("tooltip.brush"));
        ToolTipService.SetToolTip(BtnEraser, L("tooltip.eraser"));
        ToolTipService.SetToolTip(BtnRect, L("tooltip.rectangle"));
        ToolTipService.SetToolTip(BtnMoveMask, L("tooltip.move_mask"));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(BtnMoveMask, L("tooltip.move_mask"));
        ChkVariety.Content = L("panel.variety");
        TxtAdvancedParamsButton.Text = L("button.advanced_parameters");
        TxtGenerateButton.Text = L("button.generate");

        InspectPlaceholder.Text = L("inspect.placeholder.drop_or_open");
        TxtInspectModelLabel.Text = L("panel.model");
        TxtInspectPositiveLabel.Text = L("inspect.positive_prompt");
        TxtInspectNegativeLabel.Text = L("inspect.negative_prompt");
        TxtInspectParametersLabel.Text = L("inspect.parameters");
        TxtInspectSizeLabel.Text = L("panel.size");
        TxtInspectStepsLabel.Text = L("panel.steps");
        TxtInspectSamplerLabel.Text = L("panel.sampler");
        TxtInspectScheduleLabel.Text = L("panel.scheduler");
        TxtInspectSeedLabel.Text = L("panel.seed_short");
        UpdateInspectActions();

        TxtUpscaleProviderLabel.Text = L("upscale.provider");
        UpscaleProviderLocalItem.Content = L("upscale.provider.local");
        UpscaleProviderOfficialItem.Content = L("upscale.official.name");
        TxtOfficialUpscaleScale.Text = L("upscale.official.scale");
        TxtUpscaleModelLabel.Text = L("upscale.model");
        TxtUpscaleScaleLabel.Text = L("upscale.scale");
        TxtUpscaleBeforeLabel.Text = L("upscale.before");
        TxtUpscaleAfterLabel.Text = L("upscale.after_estimated");
        TxtStartUpscaleButton.Text = _upscaleRunning ? L("button.upscaling") : L("button.start_upscale");

        GenPlaceholder.Text = L("placeholder.generate");
        TxtSendGenResult.Text = L("button.send_to_menu");
        MenuSendGenToI2I.Text = L("action.send_to_i2i");
        MenuSendGenToUpscale.Text = L("action.send_to_upscale");
        MenuSendGenToEffects.Text = L("action.send_to_post");
        MenuSendGenToInspect.Text = L("action.send_to_inspect");
        TxtDeleteGenResult.Text = L("button.delete");
        TxtCloseGenResult.Text = L("button.close");
        TxtApplyResult.Text = L("button.apply");
        TxtRedoGenerate.Text = L("button.regenerate");
        TxtCompareResult.Text = L("button.compare");
        string exportInpaintResult = L("inpaint.export.result");
        ToolTipService.SetToolTip(BtnExportInpaintResult, exportInpaintResult);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(BtnExportInpaintResult, exportInpaintResult);
        MenuExportInpaintRegion.Text = L("inpaint.export.region");
        MenuExportInpaintFullImage.Text = L("inpaint.export.full_image");
        TxtDiscardResult.Text = L("button.discard");

        InspectImagePlaceholder.Text = L("placeholder.drop_or_open");
        EffectsImagePlaceholder.Text = L("placeholder.drop_or_open");
        UpscalePlaceholder.Text = L("placeholder.upscale");
        TxtSuperDropGeneratePrompt.Text = L("superdrop.generate_prompt");
        TxtSuperDropGenerateVibe.Text = L("superdrop.generate_vibe");
        TxtSuperDropGeneratePrecise.Text = L("superdrop.generate_precise");
        TxtSuperDropI2IPrompt.Text = L("superdrop.i2i_prompt");
        TxtSuperDropI2IImportPrompt.Text = L("superdrop.i2i_import_prompt");
        TxtSuperDropI2IPrecise.Text = L("superdrop.i2i_precise");
        TxtSuperDropUpscale.Text = L("superdrop.upscale");
        TxtSuperDropEffects.Text = L("superdrop.effects");
        TxtSuperDropInspect.Text = L("superdrop.inspect");
        TxtHistoryTitle.Text = L("history.title");
        ToolTipService.SetToolTip(HistoryResizeHandle, L("history.resize_sidebar"));
        HistoryDatePicker.PlaceholderText = L("history.select_date");
        ToolTipService.SetToolTip(GalleryImageSizeControl, L("gallery.image_size"));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(GalleryImageSizeSlider, L("gallery.image_size"));
        ChkGalleryFavoritesOnly.Content = L("gallery.favorites_only");
        RefreshHistoryFavoriteButtons();

        TxtI2IPreviewLabel.Text = L("inpaint.preview");
        TxtZoomInfo.Text = Lf("status.zoom", 100d);
        TxtI2IModeLabel.Text = L("i2i.mode");
        BtnI2IInpaintMode.Content = L("i2i.mode.inpaint");
        BtnI2IDenoiseMode.Content = L("i2i.mode.denoise");
        ChkPreviewMask.Content = L("inpaint.preview_mask");
        TxtI2IToolsLabel.Text = L("inpaint.tools");
        TxtBrushSizeLabel.Text = L("inpaint.brush_size");
        TxtDenoiseStrengthLabel.Text = L("i2i.denoise_strength");
        TxtDenoiseNoiseLabel.Text = L("i2i.denoise_noise");
        UpdateI2IEditModeUI();

        TxtStatus.Text = L("status.ready");
    }

    private static TextBlock CreateTabHeaderText(string text, double fontSize = 13)
    {
        return new TextBlock
        {
            Text = text,
            FontSize = fontSize,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
    }

    private ToggleSwitch CreateLocalizedToggleSwitch(bool isOn, double minWidth = 84)
    {
        var toggle = new ToggleSwitch
        {
            IsOn = isOn,
            MinWidth = minWidth,
        };
        ApplyLocalizedToggleContent(toggle);
        return toggle;
    }

    private void ApplyLocalizedToggleContent(ToggleSwitch toggle)
    {
        toggle.OnContent = L("common.on");
        toggle.OffContent = L("common.off");
    }

    private void UpdatePromptTabText()
    {
        if (TabPositive == null || TabNegative == null)
            return;

        string code = LocalizationService.NormalizeLanguageCode(_settings.Settings.LanguageCode);
        bool useCompact = ShouldUseCompactPromptTabText();
        if (_promptTabsUsingCompact == useCompact && _promptTabLanguageCode == code)
            return;

        TabPositive.Content = CreateTabHeaderText(L(useCompact ? "prompt.positive_compact" : "prompt.positive"));
        TabNegative.Content = CreateTabHeaderText(L(useCompact ? "prompt.negative_compact" : "prompt.negative"));
        _promptTabsUsingCompact = useCompact;
        _promptTabLanguageCode = code;
    }

    private bool ShouldUseCompactPromptTabText()
    {
        string code = LocalizationService.NormalizeLanguageCode(_settings.Settings.LanguageCode);
        double threshold = code switch
        {
            "en_us" => 116,
            "ja_jp" => 136,
            "ko_kr" => 126,
            "ru_ru" => 142,
            "de_de" => 150,
            "fr_fr" => 150,
            "es_es" => 150,
            "la_001" => 132,
            _ => 0,
        };

        if (threshold <= 0)
            return false;

        double availableWidth = PromptTabRow?.ActualWidth ?? 0;
        if (availableWidth < 1)
            availableWidth = (PanelLeftMain?.ActualWidth ?? MainContentGrid?.ColumnDefinitions[0].ActualWidth ?? 300) - 24;

        double reservedRight = BtnSplitPrompt?.Visibility == Visibility.Visible ? 42 : 0;
        double perTabWidth = Math.Max(0, (availableWidth - reservedRight) / 2.0);
        return perTabWidth < threshold;
    }

    private void RefreshLocalizedDynamicInterface()
    {
        if (IsPromptMode(_currentMode))
        {
            LoadPromptFromBuffer();
            UpdateSplitVisibility();
        }

        RefreshCharacterPanel();
        UpdateInspectActions();
        RefreshUpscaleProviderControls();
        UpdatePromptTabText();
        UpdateWorkspaceModeButton();
        UpdateAutoGenUI();
        UpdateGenerateButtonWarning();
        UpdateI2IRedoButtonWarning();
        UpdateGenEnhanceButtonWarning();
    }

    private void OnLanguageChanged(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleMenuFlyoutItem item || item.Tag is not string languageCode)
            return;

        ApplyLanguageCodeSetting(languageCode);
    }

    // ═══════════════════════════════════════════════════════════
    //  左侧栏控件初始化
    // ═══════════════════════════════════════════════════════════

}
