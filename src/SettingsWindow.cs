using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace VideoImporter
{
    public sealed class SettingsWindow : Window
    {
        private readonly AppSettings _workingSettings;
        private readonly bool _originalDarkMode;

        private CheckBox _darkModeCheck;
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

            Title = "Konfiguracja — " + AppInfo.Name;
            Width = 600;
            Height = 640;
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

            // Section 1: Wygląd
            Border appearanceCard = CreateSectionCard("Wygląd");
            StackPanel appStack = (StackPanel)appearanceCard.Child;
            _darkModeCheck = CreateCheckBox("Tryb ciemny (Dark Mode)");
            _darkModeCheck.Checked += delegate { ThemeManager.ApplyTheme(true); };
            _darkModeCheck.Unchecked += delegate { ThemeManager.ApplyTheme(false); };
            appStack.Children.Add(_darkModeCheck);
            content.Children.Add(appearanceCard);

            // Section 2: Ostatnie / domyślne katalogi
            Border dirsCard = CreateSectionCard("Katalogi (zapamiętywane automatycznie)");
            StackPanel dirsStack = (StackPanel)dirsCard.Child;

            dirsStack.Children.Add(CreateFieldLabel("Ostatni katalog źródłowy (karta SD / folder):"));
            dirsStack.Children.Add(CreateFolderRow(out _sourceBox, "Wybierz domyślny katalog źródłowy"));

            TextBlock dstLbl = CreateFieldLabel("Ostatni katalog docelowy (korzeń archiwum):");
            dstLbl.Margin = new Thickness(0, 8, 0, 4);
            dirsStack.Children.Add(dstLbl);
            dirsStack.Children.Add(CreateFolderRow(out _destBox, "Wybierz domyślny katalog docelowy"));

            _autoScanCheck = CreateCheckBox("Automatycznie skanuj źródło przy starcie programu");
            _autoScanCheck.Margin = new Thickness(0, 10, 0, 0);
            dirsStack.Children.Add(_autoScanCheck);
            content.Children.Add(dirsCard);

            // Section 3: Opcje importu
            Border importCard = CreateSectionCard("Opcje importu i filtrowania");
            StackPanel impStack = (StackPanel)importCard.Child;

            _skipImportedCheck = CreateCheckBox("Pomijaj już wcześniej zaimportowane pliki (szybki indeks stanu)");
            _skipImportedCheck.Margin = new Thickness(0, 0, 0, 6);
            impStack.Children.Add(_skipImportedCheck);

            _verifyChecksumCheck = CreateCheckBox("Dodatkowa weryfikacja po sumie kontrolnej MD5 (wolniejsza)");
            _verifyChecksumCheck.Margin = new Thickness(18, 0, 0, 6);
            impStack.Children.Add(_verifyChecksumCheck);

            _skipPhotosCheck = CreateCheckBox("Pomijaj zdjęcia (JPG, PNG, HEIC, RAW, itp.)");
            _skipPhotosCheck.Margin = new Thickness(0, 0, 0, 8);
            impStack.Children.Add(_skipPhotosCheck);

            impStack.Children.Add(CreateFieldLabel("Rozszerzenia plików filmowych (oddzielone przecinkami):"));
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

            Button resetExtBtn = CreateButton("Przywróć domyślne rozszerzenia", false);
            resetExtBtn.HorizontalAlignment = HorizontalAlignment.Left;
            resetExtBtn.Height = 26;
            resetExtBtn.Click += delegate { _extensionsBox.Text = AppSettings.DefaultVideoExtensions; };
            impStack.Children.Add(resetExtBtn);
            content.Children.Add(importCard);

            // Section 3b: Nazwa pliku docelowego
            Border renameCard = CreateSectionCard("Nazwa pliku podczas importu");
            StackPanel renStack = (StackPanel)renameCard.Child;

            _enableRenameCheck = CreateCheckBox("Zmień nazwę pliku według szablonu podczas importu");
            _enableRenameCheck.Margin = new Thickness(0, 0, 0, 8);
            _enableRenameCheck.Checked += delegate { UpdateRenameUiState(); };
            _enableRenameCheck.Unchecked += delegate { UpdateRenameUiState(); };
            renStack.Children.Add(_enableRenameCheck);

            renStack.Children.Add(CreateFieldLabel("Szablon nowej nazwy (kliknij element poniżej, aby wstawić):"));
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
            tokenPanel.Children.Add(CreateTokenButton("+ Rok", "{rok}"));
            tokenPanel.Children.Add(CreateTokenButton("+ Miesiąc", "{miesiac}"));
            tokenPanel.Children.Add(CreateTokenButton("+ Dzień", "{dzien}"));
            tokenPanel.Children.Add(CreateTokenButton("+ Urządzenie", "{urzadzenie}"));
            tokenPanel.Children.Add(CreateTokenButton("+ Oryginalna nazwa", "{oryginalna}"));

            Button resetTplBtn = CreateButton("Domyślny", false);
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
            Border aboutCard = CreateSectionCard("O programie");
            StackPanel aboutStack = (StackPanel)aboutCard.Child;
            TextBlock versionInfo = new TextBlock
            {
                Text = string.Format("{0} — wersja {1}", AppInfo.Name, AppInfo.Version),
                FontWeight = FontWeights.SemiBold
            };
            versionInfo.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            TextBlock pathInfo = new TextBlock
            {
                Text = "Plik konfiguracji: %LocalAppData%\\VideoImporter\\settings.ini",
                FontSize = 11,
                Margin = new Thickness(0, 3, 0, 0)
            };
            pathInfo.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
            aboutStack.Children.Add(versionInfo);
            aboutStack.Children.Add(pathInfo);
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

            Button cancelBtn = CreateButton("Anuluj", false);
            cancelBtn.Width = 95;
            cancelBtn.Margin = new Thickness(0, 0, 8, 0);
            cancelBtn.Click += delegate
            {
                ThemeManager.ApplyTheme(_originalDarkMode);
                DialogResult = false;
                Close();
            };

            Button saveBtn = CreateButton("Zapisz", true);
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
                _renamePreviewText.Text = "Podgląd: CLIP001.MP4 (oryginalna nazwa bez zmian)";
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
            _renamePreviewText.Text = string.Format(
                "Podgląd (z urządzeniem): {0}   |   (brak metadanych urządzenia): {1}",
                withDevice, noDevice);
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

            Button browse = CreateButton("Przeglądaj...", false);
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
