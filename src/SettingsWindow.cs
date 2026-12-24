using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace VideoImporter
{
    public sealed class SettingsWindow : Window
    {
        private readonly AppSettings _workingSettings;
        private readonly bool _originalDarkMode;
        private readonly string _originalLanguage;

        private CheckBox _darkModeCheck;
        private ComboBox _langCombo;
        private TextBox _sourceBox;
        private TextBox _destBox;
        private CheckBox _autoScanCheck;
        private CheckBox _skipImportedCheck;
        private CheckBox _verifyChecksumCheck;
        private CheckBox _skipPhotosCheck;
        private TextBox _extensionsBox;
        private CheckBox _enableRenameCheck;
        private TextBox _renameTemplateBox;
        private TextBlock _renamePreviewText;

        public AppSettings ResultSettings { get; private set; }

        public SettingsWindow(Window owner, AppSettings currentSettings)
        {
            Owner = owner;
            _workingSettings = (currentSettings ?? new AppSettings()).Clone();
            _originalDarkMode = _workingSettings.DarkMode;
            _originalLanguage = _workingSettings.Language ?? "pl";
            L.CurrentLanguage = _originalLanguage;

            Title = L.F("SettingsTitle", AppInfo.Name);
            Width = 610;
            Height = 680;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            FontFamily = new FontFamily("Segoe UI");
            SetResourceReference(BackgroundProperty, "WindowBg");
            SetResourceReference(ForegroundProperty, "TextPrimary");

            BuildUi();
            LoadValues();

            Closing += delegate
            {
                if (DialogResult != true)
                {
                    ThemeManager.ApplyTheme(_originalDarkMode);
                    L.CurrentLanguage = _originalLanguage;
                }
            };
        }

        private void BuildUi()
        {
            Grid root = new Grid { Margin = new Thickness(16) };
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };

            StackPanel content = new StackPanel();

            // Section 1: Wygląd i język
            Border appearanceCard = CreateSectionCard(L.T("SecAppearance"));
            StackPanel appStack = (StackPanel)appearanceCard.Child;
            _darkModeCheck = CreateCheckBox(L.T("DarkModeCheck"));
            _darkModeCheck.Margin = new Thickness(0, 0, 0, 8);
            _darkModeCheck.Checked += delegate { ThemeManager.ApplyTheme(true); };
            _darkModeCheck.Unchecked += delegate { ThemeManager.ApplyTheme(false); };
            appStack.Children.Add(_darkModeCheck);

            StackPanel langRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            TextBlock langLbl = CreateFieldLabel(L.T("LanguageLabel"));
            langLbl.Margin = new Thickness(0, 0, 10, 0);
            langLbl.VerticalAlignment = VerticalAlignment.Center;
            _langCombo = new ComboBox { Width = 170, Height = 26, VerticalContentAlignment = VerticalAlignment.Center };
            ApplyInputResources(_langCombo);
            _langCombo.Items.Add("Polski");
            _langCombo.Items.Add("English");
            langRow.Children.Add(langLbl);
            langRow.Children.Add(_langCombo);
            appStack.Children.Add(langRow);
            content.Children.Add(appearanceCard);

            // Section 2: Ostatnie / domyślne katalogi
            Border dirsCard = CreateSectionCard(L.T("SecDirs"));
            StackPanel dirsStack = (StackPanel)dirsCard.Child;

            dirsStack.Children.Add(CreateFieldLabel(L.T("LastSrcLabel")));
            dirsStack.Children.Add(CreateFolderRow(out _sourceBox, L.T("PickSourceDlg")));

            TextBlock dstLbl = CreateFieldLabel(L.T("LastDstLabel"));
            dstLbl.Margin = new Thickness(0, 8, 0, 4);
            dirsStack.Children.Add(dstLbl);
            dirsStack.Children.Add(CreateFolderRow(out _destBox, L.T("PickDestDlg")));

            _autoScanCheck = CreateCheckBox(L.T("AutoScanCheck"));
            _autoScanCheck.Margin = new Thickness(0, 10, 0, 0);
            dirsStack.Children.Add(_autoScanCheck);
            content.Children.Add(dirsCard);

            // Section 3: Opcje importu
            Border importCard = CreateSectionCard(L.T("SecImport"));
            StackPanel impStack = (StackPanel)importCard.Child;

            _skipImportedCheck = CreateCheckBox(L.T("SkipImportedCheck"));
            _skipImportedCheck.Margin = new Thickness(0, 0, 0, 6);
            impStack.Children.Add(_skipImportedCheck);

            _verifyChecksumCheck = CreateCheckBox(L.T("VerifyMd5Check"));
            _verifyChecksumCheck.Margin = new Thickness(18, 0, 0, 6);
            impStack.Children.Add(_verifyChecksumCheck);

            _skipPhotosCheck = CreateCheckBox(L.T("SkipPhotosCheck"));
            _skipPhotosCheck.Margin = new Thickness(0, 0, 0, 8);
            impStack.Children.Add(_skipPhotosCheck);

            impStack.Children.Add(CreateFieldLabel(L.T("ExtLabel")));
            _extensionsBox = new TextBox
            {
                Height = 52,
                TextWrapping = TextWrapping.Wrap,
                AcceptsReturn = false,
                Padding = new Thickness(6),
                Margin = new Thickness(0, 0, 0, 6)
            };
            ApplyInputResources(_extensionsBox);
            impStack.Children.Add(_extensionsBox);

            Button resetExtBtn = CreateButton(L.T("ResetExtBtn"), false);
            resetExtBtn.HorizontalAlignment = HorizontalAlignment.Left;
            resetExtBtn.Height = 26;
            resetExtBtn.Click += delegate { _extensionsBox.Text = AppSettings.DefaultVideoExtensions; };
            impStack.Children.Add(resetExtBtn);
            content.Children.Add(importCard);

            // Section 3b: Nazwa pliku docelowego
            Border renameCard = CreateSectionCard(L.T("SecRename"));
            StackPanel renStack = (StackPanel)renameCard.Child;

            _enableRenameCheck = CreateCheckBox(L.T("EnableRenameCheck"));
            _enableRenameCheck.Margin = new Thickness(0, 0, 0, 8);
            _enableRenameCheck.Checked += delegate { UpdateRenameUiState(); };
            _enableRenameCheck.Unchecked += delegate { UpdateRenameUiState(); };
            renStack.Children.Add(_enableRenameCheck);

            renStack.Children.Add(CreateFieldLabel(L.T("RenameTemplateLabel")));
            _renameTemplateBox = new TextBox
            {
                Height = 28,
                VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(6, 0, 6, 0),
                Margin = new Thickness(0, 0, 0, 6)
            };
            ApplyInputResources(_renameTemplateBox);
            _renameTemplateBox.TextChanged += delegate { UpdateRenamePreview(); };
            renStack.Children.Add(_renameTemplateBox);

            WrapPanel tokenPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
            tokenPanel.Children.Add(CreateTokenButton(L.T("TokYear"), "{rok}"));
            tokenPanel.Children.Add(CreateTokenButton(L.T("TokMonth"), "{miesiac}"));
            tokenPanel.Children.Add(CreateTokenButton(L.T("TokDay"), "{dzien}"));
            tokenPanel.Children.Add(CreateTokenButton(L.T("TokDevice"), "{urzadzenie}"));
            tokenPanel.Children.Add(CreateTokenButton(L.T("TokOrig"), "{oryginalna}"));

            Button resetTplBtn = CreateButton(L.T("ResetDefault"), false);
            resetTplBtn.Height = 24;
            resetTplBtn.Margin = new Thickness(0, 0, 6, 4);
            resetTplBtn.Click += delegate
            {
                _renameTemplateBox.Text = AppSettings.DefaultFileNameTemplate;
            };
            tokenPanel.Children.Add(resetTplBtn);
            renStack.Children.Add(tokenPanel);

            _renamePreviewText = new TextBlock
            {
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap
            };
            _renamePreviewText.SetResourceReference(TextBlock.ForegroundProperty, "AccentText");
            renStack.Children.Add(_renamePreviewText);
            content.Children.Add(renameCard);

            // Section 4: O programie
            Border aboutCard = CreateSectionCard(L.T("SecAbout"));
            StackPanel aboutStack = (StackPanel)aboutCard.Child;
            TextBlock versionInfo = new TextBlock
            {
                Text = L.F("AboutVer", AppInfo.Name, AppInfo.Version),
                FontWeight = FontWeights.SemiBold
            };
            versionInfo.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");

            TextBlock authorInfo = new TextBlock { Margin = new Thickness(0, 4, 0, 0) };
            authorInfo.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            authorInfo.Inlines.Add(new Run(L.F("AboutAuthor", AppInfo.Author) + "  •  "));
            Hyperlink webLink = new Hyperlink(new Run(AppInfo.Website))
            {
                NavigateUri = new Uri("https://" + AppInfo.Website)
            };
            webLink.SetResourceReference(Hyperlink.ForegroundProperty, "AccentText");
            webLink.RequestNavigate += delegate
            {
                try { Process.Start(new ProcessStartInfo("https://" + AppInfo.Website) { UseShellExecute = true }); } catch { }
            };
            authorInfo.Inlines.Add(webLink);

            TextBlock licenseInfo = new TextBlock
            {
                Text = L.F("AboutLicense", L.T("LicenseShort"), AppInfo.Copyright),
                FontSize = 12,
                Margin = new Thickness(0, 4, 0, 0)
            };
            licenseInfo.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            TextBlock pathInfo = new TextBlock
            {
                Text = L.T("AboutConfig"),
                FontSize = 11,
                Margin = new Thickness(0, 3, 0, 6)
            };
            pathInfo.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
            Button showLicenseBtn = CreateButton(L.T("ShowLicenseBtn"), false);
            showLicenseBtn.HorizontalAlignment = HorizontalAlignment.Left;
            showLicenseBtn.Height = 26;
            showLicenseBtn.Click += delegate { ShowLicenseDialog(this); };
            aboutStack.Children.Add(versionInfo);
            aboutStack.Children.Add(authorInfo);
            aboutStack.Children.Add(licenseInfo);
            aboutStack.Children.Add(pathInfo);
            aboutStack.Children.Add(showLicenseBtn);
            content.Children.Add(aboutCard);

            scroll.Content = content;
            Grid.SetRow(scroll, 0);
            root.Children.Add(scroll);

            // Footer buttons
            StackPanel btnBar = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 12, 0, 0)
            };

            Button cancelBtn = CreateButton(L.T("Cancel"), false);
            cancelBtn.Width = 95;
            cancelBtn.Margin = new Thickness(0, 0, 8, 0);
            cancelBtn.Click += delegate
            {
                ThemeManager.ApplyTheme(_originalDarkMode);
                L.CurrentLanguage = _originalLanguage;
                DialogResult = false;
                Close();
            };

            Button saveBtn = CreateButton(L.T("SaveBtn"), true);
            saveBtn.Width = 110;
            saveBtn.Click += delegate
            {
                SaveValues();
                ResultSettings = _workingSettings.Clone();
                DialogResult = true;
                Close();
            };

            btnBar.Children.Add(cancelBtn);
            btnBar.Children.Add(saveBtn);
            Grid.SetRow(btnBar, 1);
            root.Children.Add(btnBar);

            Content = root;
        }

        private void LoadValues()
        {
            _darkModeCheck.IsChecked = _workingSettings.DarkMode;
            _langCombo.SelectedIndex = (_workingSettings.Language == "en") ? 1 : 0;
            _sourceBox.Text = _workingSettings.SourceDir ?? "";
            _destBox.Text = _workingSettings.DestDir ?? "";
            _autoScanCheck.IsChecked = _workingSettings.AutoScanOnStartup;
            _skipImportedCheck.IsChecked = _workingSettings.SkipAlreadyImported;
            _verifyChecksumCheck.IsChecked = _workingSettings.VerifyByChecksum;
            _skipPhotosCheck.IsChecked = _workingSettings.SkipPhotos;
            _extensionsBox.Text = string.IsNullOrWhiteSpace(_workingSettings.VideoExtensions)
                ? AppSettings.DefaultVideoExtensions
                : _workingSettings.VideoExtensions;
            _enableRenameCheck.IsChecked = _workingSettings.EnableCustomFileName;
            _renameTemplateBox.Text = string.IsNullOrWhiteSpace(_workingSettings.FileNameTemplate)
                ? AppSettings.DefaultFileNameTemplate
                : _workingSettings.FileNameTemplate;
            UpdateRenameUiState();
        }

        private void SaveValues()
        {
            _workingSettings.DarkMode = _darkModeCheck.IsChecked == true;
            _workingSettings.Language = (_langCombo.SelectedIndex == 1) ? "en" : "pl";
            _workingSettings.SourceDir = _sourceBox.Text.Trim();
            _workingSettings.DestDir = _destBox.Text.Trim();
            _workingSettings.AutoScanOnStartup = _autoScanCheck.IsChecked == true;
            _workingSettings.SkipAlreadyImported = _skipImportedCheck.IsChecked == true;
            _workingSettings.VerifyByChecksum = _verifyChecksumCheck.IsChecked == true;
            _workingSettings.SkipPhotos = _skipPhotosCheck.IsChecked == true;
            _workingSettings.VideoExtensions = string.IsNullOrWhiteSpace(_extensionsBox.Text)
                ? AppSettings.DefaultVideoExtensions
                : _extensionsBox.Text.Trim();
            _workingSettings.EnableCustomFileName = _enableRenameCheck.IsChecked == true;
            _workingSettings.FileNameTemplate = string.IsNullOrWhiteSpace(_renameTemplateBox.Text)
                ? AppSettings.DefaultFileNameTemplate
                : _renameTemplateBox.Text.Trim();
        }

        private Button CreateTokenButton(string label, string token)
        {
            Button btn = CreateButton(label, false);
            btn.Height = 24;
            btn.Padding = new Thickness(8, 0, 8, 0);
            btn.Margin = new Thickness(0, 0, 6, 4);
            btn.Click += delegate
            {
                if (_renameTemplateBox == null) return;
                int caret = _renameTemplateBox.CaretIndex;
                string current = _renameTemplateBox.Text ?? "";
                string separator = (caret > 0 && current[caret - 1] != '_' && current[caret - 1] != '-') ? "_" : "";
                string insert = separator + token;
                _renameTemplateBox.Text = current.Insert(caret, insert);
                _renameTemplateBox.CaretIndex = caret + insert.Length;
                _renameTemplateBox.Focus();
            };
            return btn;
        }

        private void UpdateRenameUiState()
        {
            bool enabled = _enableRenameCheck.IsChecked == true;
            _renameTemplateBox.IsEnabled = enabled;
            UpdateRenamePreview();
        }

        private void UpdateRenamePreview()
        {
            if (_renamePreviewText == null) return;
            if (_enableRenameCheck.IsChecked != true)
            {
                _renamePreviewText.Text = L.T("PreviewNoRename");
                return;
            }

            AppSettings previewSettings = new AppSettings
            {
                EnableCustomFileName = true,
                FileNameTemplate = _renameTemplateBox.Text
            };
            DateTime sampleDate = new DateTime(2026, 12, 24, 10, 15, 0);
            string withDevice = ImporterService.BuildTargetFileName("CLIP001.MP4", sampleDate, "iPhone 15 Pro", previewSettings);
            string noDevice = ImporterService.BuildTargetFileName("CLIP001.MP4", sampleDate, "", previewSettings);
            _renamePreviewText.Text = L.F("PreviewRename", withDevice, noDevice);
        }

        public static void ShowLicenseDialog(Window owner)
        {
            string licenseText = (L.CurrentLanguage == "en")
                ? "Freeware License — No Resale\n\n" +
                  "Copyright (c) 2026 Jacek Markiewicz (www.jacekmarkiewicz.pl)\n" +
                  "All rights reserved.\n\n" +
                  "1. Any individual or entity may download, install, and use this software " +
                  "and its source code free of charge for both personal and commercial purposes " +
                  "(e.g., professional or business work).\n\n" +
                  "2. Free redistribution of unmodified copies is permitted provided that this " +
                  "license notice and author attribution (Jacek Markiewicz, www.jacekmarkiewicz.pl) are preserved.\n\n" +
                  "3. Selling, reselling, renting, leasing, or charging a fee for the software itself " +
                  "(in whole or in part) by third parties is STRICTLY PROHIBITED without prior written " +
                  "permission from the author.\n\n" +
                  "4. This software is provided \"AS IS\", without warranty of any kind. The author " +
                  "shall not be liable for any damages arising from the use of this software."
                : "Licencja Freeware — zakaz odsprzedaży (Freeware License — No Resale)\n\n" +
                  "Copyright (c) 2026 Jacek Markiewicz (www.jacekmarkiewicz.pl)\n" +
                  "Wszelkie prawa zastrzeżone.\n\n" +
                  "1. Każda osoba fizyczna i prawna może bezpłatnie pobierać, instalować i używać " +
                  "tego oprogramowania oraz jego kodu źródłowego zarówno w celach prywatnych, jak i " +
                  "komercyjnych (np. w pracy zawodowej lub w firmie).\n\n" +
                  "2. Dozwolone jest bezpłatne rozpowszechnianie niezmodyfikowanych kopii oprogramowania " +
                  "pod warunkiem zachowania niniejszej licencji oraz informacji o autorze (Jacek Markiewicz, www.jacekmarkiewicz.pl).\n\n" +
                  "3. ZABRANIA SIĘ sprzedaży, odsprzedaży, wynajmu, dzierżawy oraz jakiegokolwiek " +
                  "odpłatnego udostępniania samego oprogramowania (w całości lub w części) przez osoby trzecie " +
                  "bez uprzedniej pisemnej zgody autora.\n\n" +
                  "4. Oprogramowanie jest dostarczane „TAK JAK JEST”, bez jakiejkolwiek gwarancji. " +
                  "Autor nie ponosi odpowiedzialności za jakiekolwiek szkody wynikłe z korzystania z oprogramowania.";

            Window dlg = new Window
            {
                Owner = owner,
                Title = L.F("LicenseDlgTitle", L.T("LicenseShort")),
                Width = 540,
                SizeToContent = SizeToContent.Height,
                ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Topmost = true,
                ShowInTaskbar = false,
                FontFamily = owner != null ? owner.FontFamily : new FontFamily("Segoe UI"),
                Icon = owner != null ? owner.Icon : null
            };
            dlg.SetResourceReference(BackgroundProperty, "WindowBg");
            dlg.SetResourceReference(ForegroundProperty, "TextPrimary");

            Border card = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14),
                Margin = new Thickness(12)
            };
            card.SetResourceReference(Border.BackgroundProperty, "CardBg");
            card.SetResourceReference(Border.BorderBrushProperty, "CardBorder");

            StackPanel stack = new StackPanel();
            TextBlock tb = new TextBlock
            {
                Text = licenseText,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 11.5,
                Margin = new Thickness(0, 0, 0, 14)
            };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            stack.Children.Add(tb);

            Button ok = CreateButton(L.T("CloseBtn"), true);
            ok.Width = 96;
            ok.HorizontalAlignment = HorizontalAlignment.Right;
            ok.IsDefault = true;
            ok.IsCancel = true;
            ok.Click += delegate { dlg.Close(); };
            stack.Children.Add(ok);

            card.Child = stack;
            dlg.Content = card;
            dlg.ShowDialog();
        }

        private Grid CreateFolderRow(out TextBox box, string dialogDescription)
        {
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBox tb = new TextBox
            {
                Height = 28,
                VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(6, 0, 6, 0),
                Margin = new Thickness(0, 0, 6, 0)
            };
            ApplyInputResources(tb);
            Grid.SetColumn(tb, 0);

            Button browse = CreateButton(L.T("Browse"), false);
            browse.Height = 28;
            browse.Click += delegate
            {
                using (Forms.FolderBrowserDialog dlg = new Forms.FolderBrowserDialog())
                {
                    dlg.Description = dialogDescription;
                    dlg.ShowNewFolderButton = true;
                    if (!string.IsNullOrWhiteSpace(tb.Text) && Directory.Exists(tb.Text))
                    {
                        dlg.SelectedPath = tb.Text;
                    }
                    if (dlg.ShowDialog() == Forms.DialogResult.OK)
                    {
                        tb.Text = dlg.SelectedPath;
                    }
                }
            };
            Grid.SetColumn(browse, 1);

            g.Children.Add(tb);
            g.Children.Add(browse);
            box = tb;
            return g;
        }

        private static Border CreateSectionCard(string title)
        {
            Border card = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 10)
            };
            card.SetResourceReference(Border.BackgroundProperty, "CardBg");
            card.SetResourceReference(Border.BorderBrushProperty, "CardBorder");

            StackPanel stack = new StackPanel();
            TextBlock hdr = new TextBlock
            {
                Text = title,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 8)
            };
            hdr.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            stack.Children.Add(hdr);

            card.Child = stack;
            return card;
        }

        private static TextBlock CreateFieldLabel(string text)
        {
            TextBlock tb = new TextBlock
            {
                Text = text,
                FontSize = 12,
                Margin = new Thickness(0, 0, 0, 4)
            };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
            return tb;
        }

        private static CheckBox CreateCheckBox(string text)
        {
            CheckBox cb = new CheckBox
            {
                Content = text,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            cb.SetResourceReference(CheckBox.ForegroundProperty, "TextPrimary");
            return cb;
        }

        private static void ApplyInputResources(Control ctrl)
        {
            ctrl.SetResourceReference(Control.BackgroundProperty, "InputBg");
            ctrl.SetResourceReference(Control.ForegroundProperty, "TextPrimary");
            ctrl.SetResourceReference(Control.BorderBrushProperty, "InputBorder");
        }

        private static Button CreateButton(string text, bool primary)
        {
            Button btn = new Button
            {
                Content = text,
                Height = 30,
                Padding = new Thickness(12, 0, 12, 0),
                FontWeight = primary ? FontWeights.SemiBold : FontWeights.Normal,
                Cursor = System.Windows.Input.Cursors.Hand
            };

            if (primary)
            {
                btn.SetResourceReference(Control.BackgroundProperty, "PrimaryBtnBg");
                btn.Foreground = Brushes.White;
                btn.BorderThickness = new Thickness(0);
            }
            else
            {
                btn.SetResourceReference(Control.BackgroundProperty, "ButtonBg");
                btn.SetResourceReference(Control.ForegroundProperty, "ButtonText");
                btn.SetResourceReference(Control.BorderBrushProperty, "ButtonBorder");
            }

            return btn;
        }
    }
}
