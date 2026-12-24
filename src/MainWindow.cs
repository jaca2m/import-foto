using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

namespace VideoImporter
{
    public sealed class MainWindow : Window
    {
        public static readonly DependencyProperty CardWidthProperty =
            DependencyProperty.Register("CardWidth", typeof(double), typeof(MainWindow), new PropertyMetadata(206.0));

        public static readonly DependencyProperty ThumbHeightProperty =
            DependencyProperty.Register("ThumbHeight", typeof(double), typeof(MainWindow), new PropertyMetadata(112.0));

        public double CardWidth
        {
            get { return (double)GetValue(CardWidthProperty); }
            set
            {
                SetValue(CardWidthProperty, value);
                SetValue(ThumbHeightProperty, Math.Round(value * 0.54));
            }
        }

        public double ThumbHeight
        {
            get { return (double)GetValue(ThumbHeightProperty); }
        }

        private AppSettings _settings;

        private TextBox _sourceBox;
        private TextBox _destBox;
        private Button _scanBtn;
        private Button _importBtn;
        private Button _settingsBtn;
        private Button _cancelBtn;

        private TextBlock _summaryNewText;
        private TextBlock _summarySkippedText;
        private TextBlock _summaryPhotosText;
        private TextBlock _rightCountText;
        private TextBlock _rightSizeText;
        private TextBlock _rightSkippedText;
        private TextBlock _statusBarText;
        private ProgressBar _progressBar;

        private ListBox _videoListBox;
        private TreeView _folderTree;
        private ComboBox _filterCombo;

        private readonly ObservableCollection<VideoFileItem> _videos = new ObservableCollection<VideoFileItem>();
        private ICollectionView _videosView;
        private ScanResult _lastScanResult;

        private CancellationTokenSource _scanCts;
        private CancellationTokenSource _thumbCts;
        private CancellationTokenSource _importCts;
        private bool _isBusy;

        public MainWindow()
        {
            _settings = ImporterService.LoadSettings();
            L.CurrentLanguage = _settings.Language;
            ThemeManager.ApplyTheme(_settings.DarkMode);
            CardWidth = _settings.CardWidth >= 140.0 && _settings.CardWidth <= 360.0 ? _settings.CardWidth : 206.0;

            Title = L.F("AppTitle", AppInfo.Name, AppInfo.Version);
            Width = 1240;
            Height = 790;
            MinWidth = 940;
            MinHeight = 600;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("Segoe UI");
            SetResourceReference(BackgroundProperty, "WindowBg");
            SetResourceReference(ForegroundProperty, "TextPrimary");
            TryLoadAppIcon();

            BuildUi();

            _sourceBox.Text = _settings.SourceDir ?? "";
            _destBox.Text = _settings.DestDir ?? "";
            CardWidth = _settings.CardWidth >= 140.0 && _settings.CardWidth <= 360.0 ? _settings.CardWidth : 206.0;

            _videosView = CollectionViewSource.GetDefaultView(_videos);
            _videosView.Filter = FilterVideoItem;
            _videoListBox.ItemsSource = _videosView;

            Loaded += MainWindow_Loaded;
            Closing += MainWindow_Closing;
        }

        private void TryLoadAppIcon()
        {
            try
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                {
                    using (System.Drawing.Icon ico = System.Drawing.Icon.ExtractAssociatedIcon(exePath))
                    {
                        if (ico != null)
                        {
                            Icon = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                                ico.Handle,
                                Int32Rect.Empty,
                                BitmapSizeOptions.FromEmptyOptions());
                        }
                    }
                }
            }
            catch
            {
            }
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (_settings.AutoScanOnStartup &&
                !string.IsNullOrWhiteSpace(_sourceBox.Text) &&
                Directory.Exists(_sourceBox.Text.Trim()))
            {
                await ScanAsync();
            }
        }

        private void MainWindow_Closing(object sender, CancelEventArgs e)
        {
            PersistCurrentDirectories();
            CancelAllBackgroundWork();
        }

        private void PersistCurrentDirectories()
        {
            _settings.SourceDir = _sourceBox.Text.Trim();
            _settings.DestDir = _destBox.Text.Trim();
            ImporterService.SaveSettings(_settings);
        }

        private void CancelAllBackgroundWork()
        {
            if (_scanCts != null) _scanCts.Cancel();
            if (_thumbCts != null) _thumbCts.Cancel();
            if (_importCts != null) _importCts.Cancel();
        }

        private void BuildUi()
        {
            Grid rootGrid = new Grid { Margin = new Thickness(14) };
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Header / paths
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Summary bar
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Main split
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Progress / footer

            // 1. Top configuration card
            Border topCard = CreateCard(new Thickness(12));
            topCard.Margin = new Thickness(0, 0, 0, 10);
            Grid topGrid = new Grid();
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            topGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            TextBlock srcLabel = new TextBlock
            {
                Text = L.T("SourceLabel"),
                VerticalAlignment = VerticalAlignment.Center,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 10, 8)
            };
            srcLabel.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            Grid.SetRow(srcLabel, 0);
            Grid.SetColumn(srcLabel, 0);

            _sourceBox = new TextBox
            {
                Height = 30,
                VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(8, 0, 8, 0),
                Margin = new Thickness(0, 0, 8, 8)
            };
            ApplyInputResources(_sourceBox);
            _sourceBox.LostFocus += delegate { PersistCurrentDirectories(); };
            Grid.SetRow(_sourceBox, 0);
            Grid.SetColumn(_sourceBox, 1);

            StackPanel srcBtnPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 8, 8) };
            Button browseSrcBtn = CreateButton(L.T("Browse"), false);
            browseSrcBtn.Margin = new Thickness(0, 0, 6, 0);
            browseSrcBtn.Click += delegate { BrowseFolder(_sourceBox, L.T("PickSourceDlg")); };
            srcBtnPanel.Children.Add(browseSrcBtn);

            Button sdPickBtn = CreateButton("SD ▾", false);
            sdPickBtn.Padding = new Thickness(8, 0, 8, 0);
            sdPickBtn.ToolTip = L.T("RemovableDrivesTip");
            sdPickBtn.Click += delegate { ShowRemovableDrivesMenu(sdPickBtn); };
            srcBtnPanel.Children.Add(sdPickBtn);

            Grid.SetRow(srcBtnPanel, 0);
            Grid.SetColumn(srcBtnPanel, 2);

            _scanBtn = CreateButton(L.T("ScanSource"), true);
            _scanBtn.Margin = new Thickness(0, 0, 8, 8);
            _scanBtn.Width = 140;
            _scanBtn.Click += async delegate { await ScanAsync(); };
            Grid.SetRow(_scanBtn, 0);
            Grid.SetColumn(_scanBtn, 3);

            _settingsBtn = CreateButton("⚙", false);
            _settingsBtn.Width = 36;
            _settingsBtn.FontSize = 16;
            _settingsBtn.Padding = new Thickness(0);
            _settingsBtn.ToolTip = L.T("SettingsTip");
            _settingsBtn.Margin = new Thickness(0, 0, 0, 8);
            _settingsBtn.Click += delegate { OpenSettingsDialog(); };
            Grid.SetRow(_settingsBtn, 0);
            Grid.SetColumn(_settingsBtn, 4);

            TextBlock dstLabel = new TextBlock
            {
                Text = L.T("DestLabel"),
                VerticalAlignment = VerticalAlignment.Center,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 10, 0)
            };
            dstLabel.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            Grid.SetRow(dstLabel, 1);
            Grid.SetColumn(dstLabel, 0);

            _destBox = new TextBox
            {
                Height = 30,
                VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(8, 0, 8, 0),
                Margin = new Thickness(0, 0, 8, 0)
            };
            ApplyInputResources(_destBox);
            _destBox.LostFocus += delegate { PersistCurrentDirectories(); };
            Grid.SetRow(_destBox, 1);
            Grid.SetColumn(_destBox, 1);

            Button browseDstBtn = CreateButton(L.T("Browse"), false);
            browseDstBtn.Margin = new Thickness(0, 0, 8, 0);
            browseDstBtn.Click += delegate { BrowseFolder(_destBox, L.T("PickDestDlg")); };
            Grid.SetRow(browseDstBtn, 1);
            Grid.SetColumn(browseDstBtn, 2);

            _importBtn = CreateButton(L.T("ImportBtn"), true);
            _importBtn.Width = 140;
            _importBtn.SetResourceReference(Button.BackgroundProperty, "ImportBtnBg");
            _importBtn.IsEnabled = false;
            _importBtn.Margin = new Thickness(0, 0, 8, 0);
            _importBtn.Click += async delegate { await ImportAsync(); };
            Grid.SetRow(_importBtn, 1);
            Grid.SetColumn(_importBtn, 3);

            Button themeQuickBtn = CreateButton("◐", false);
            themeQuickBtn.Width = 36;
            themeQuickBtn.FontSize = 15;
            themeQuickBtn.Padding = new Thickness(0);
            themeQuickBtn.ToolTip = L.T("ThemeTip");
            themeQuickBtn.Click += delegate
            {
                _settings.DarkMode = !_settings.DarkMode;
                ThemeManager.ApplyTheme(_settings.DarkMode);
                ImporterService.SaveSettings(_settings);
            };
            Grid.SetRow(themeQuickBtn, 1);
            Grid.SetColumn(themeQuickBtn, 4);

            topGrid.Children.Add(srcLabel);
            topGrid.Children.Add(_sourceBox);
            topGrid.Children.Add(srcBtnPanel);
            topGrid.Children.Add(_scanBtn);
            topGrid.Children.Add(_settingsBtn);
            topGrid.Children.Add(dstLabel);
            topGrid.Children.Add(_destBox);
            topGrid.Children.Add(browseDstBtn);
            topGrid.Children.Add(_importBtn);
            topGrid.Children.Add(themeQuickBtn);
            topCard.Child = topGrid;
            Grid.SetRow(topCard, 0);
            rootGrid.Children.Add(topCard);

            // 2. Summary & filter bar
            Border summaryCard = CreateCard(new Thickness(12, 8, 12, 8));
            summaryCard.Margin = new Thickness(0, 0, 0, 10);
            DockPanel summaryDock = new DockPanel { LastChildFill = false };

            StackPanel countersPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _summaryNewText = new TextBlock
            {
                Text = L.F("ToImportCount", 0, "0 B"),
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 18, 0)
            };
            _summaryNewText.SetResourceReference(TextBlock.ForegroundProperty, "AccentText");

            _summarySkippedText = new TextBlock
            {
                Text = L.F("SkippedImportedCount", 0),
                Margin = new Thickness(0, 0, 18, 0)
            };
            _summarySkippedText.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");

            _summaryPhotosText = new TextBlock
            {
                Text = L.F("SkippedPhotosCount", 0)
            };
            _summaryPhotosText.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");

            countersPanel.Children.Add(_summaryNewText);
            countersPanel.Children.Add(_summarySkippedText);
            countersPanel.Children.Add(_summaryPhotosText);
            DockPanel.SetDock(countersPanel, Dock.Left);
            summaryDock.Children.Add(countersPanel);

            StackPanel filterPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            TextBlock viewLbl = new TextBlock
            {
                Text = L.T("ViewLabel"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            };
            viewLbl.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            filterPanel.Children.Add(viewLbl);

            _filterCombo = new ComboBox { Width = 175, Height = 26, VerticalContentAlignment = VerticalAlignment.Center };
            ApplyInputResources(_filterCombo);
            _filterCombo.Items.Add(L.T("FilterAll"));
            _filterCombo.Items.Add(L.T("FilterNew"));
            _filterCombo.Items.Add(L.T("FilterImported"));
            _filterCombo.SelectedIndex = 0;
            _filterCombo.SelectionChanged += delegate
            {
                if (_videosView != null) _videosView.Refresh();
            };
            filterPanel.Children.Add(_filterCombo);

            Button selectAllNewBtn = CreateButton(L.T("SelectAllNew"), false);
            selectAllNewBtn.Height = 26;
            selectAllNewBtn.Margin = new Thickness(8, 0, 0, 0);
            selectAllNewBtn.Click += delegate { SetNewSelection(true); };
            filterPanel.Children.Add(selectAllNewBtn);

            Button deselectAllBtn = CreateButton(L.T("DeselectAll"), false);
            deselectAllBtn.Height = 26;
            deselectAllBtn.Margin = new Thickness(6, 0, 12, 0);
            deselectAllBtn.Click += delegate { SetNewSelection(false); };
            filterPanel.Children.Add(deselectAllBtn);

            TextBlock sizeLbl = new TextBlock
            {
                Text = L.T("SizeLabel"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            };
            sizeLbl.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
            filterPanel.Children.Add(sizeLbl);

            Slider scaleSlider = new Slider
            {
                Width = 105,
                Minimum = 140,
                Maximum = 340,
                Value = CardWidth,
                TickFrequency = 10,
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = L.T("SizeTip")
            };
            scaleSlider.ValueChanged += delegate
            {
                CardWidth = scaleSlider.Value;
                _settings.CardWidth = CardWidth;
            };
            filterPanel.Children.Add(scaleSlider);

            DockPanel.SetDock(filterPanel, Dock.Right);
            summaryDock.Children.Add(filterPanel);

            summaryCard.Child = summaryDock;
            Grid.SetRow(summaryCard, 1);
            rootGrid.Children.Add(summaryCard);

            // 3. Main split: Left (Thumbnails grid) + Right (Target structure & copy summary)
            Grid splitGrid = new Grid();
            splitGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 420 });
            splitGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            splitGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(380), MinWidth = 280 });

            // Left panel: Video thumbnails
            Border leftCard = CreateCard(new Thickness(8));
            _videoListBox = new ListBox
            {
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
                SelectionMode = SelectionMode.Extended,
                ItemTemplate = CreateVideoCardTemplate()
            };
            _videoListBox.MouseDoubleClick += OnVideoListDoubleClick;
            ScrollViewer.SetHorizontalScrollBarVisibility(_videoListBox, ScrollBarVisibility.Disabled);

            FrameworkElementFactory wrapFactory = new FrameworkElementFactory(typeof(WrapPanel));
            wrapFactory.SetValue(WrapPanel.OrientationProperty, Orientation.Horizontal);
            _videoListBox.ItemsPanel = new ItemsPanelTemplate(wrapFactory);

            leftCard.Child = _videoListBox;
            Grid.SetColumn(leftCard, 0);
            splitGrid.Children.Add(leftCard);

            GridSplitter splitter = new GridSplitter
            {
                Width = 8,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Background = Brushes.Transparent
            };
            Grid.SetColumn(splitter, 1);
            splitGrid.Children.Add(splitter);

            // Right panel: Structure & copy summary
            Border rightCard = CreateCard(new Thickness(12));
            Grid rightGrid = new Grid();
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            TextBlock rightTitle = new TextBlock
            {
                Text = L.T("RightTitle"),
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 8)
            };
            rightTitle.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            Grid.SetRow(rightTitle, 0);
            rightGrid.Children.Add(rightTitle);

            Border rightSummaryBox = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10),
                Margin = new Thickness(0, 0, 0, 10)
            };
            rightSummaryBox.SetResourceReference(Border.BackgroundProperty, "SubBoxBg");
            rightSummaryBox.SetResourceReference(Border.BorderBrushProperty, "SubBoxBorder");

            StackPanel rightSummaryStack = new StackPanel();
            _rightCountText = new TextBlock
            {
                Text = L.F("RightFilesToCopy", 0),
                FontWeight = FontWeights.Bold
            };
            _rightCountText.SetResourceReference(TextBlock.ForegroundProperty, "AccentText");

            _rightSizeText = new TextBlock
            {
                Text = L.F("RightTotalSize", "0 B"),
                Margin = new Thickness(0, 2, 0, 0)
            };
            _rightSizeText.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");

            _rightSkippedText = new TextBlock
            {
                Text = L.F("RightSkipped", 0),
                Margin = new Thickness(0, 2, 0, 0)
            };
            _rightSkippedText.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");

            rightSummaryStack.Children.Add(_rightCountText);
            rightSummaryStack.Children.Add(_rightSizeText);
            rightSummaryStack.Children.Add(_rightSkippedText);
            rightSummaryBox.Child = rightSummaryStack;
            Grid.SetRow(rightSummaryBox, 1);
            rightGrid.Children.Add(rightSummaryBox);

            _folderTree = new TreeView
            {
                BorderThickness = new Thickness(1),
                Padding = new Thickness(4)
            };
            _folderTree.SetResourceReference(TreeView.BackgroundProperty, "InputBg");
            _folderTree.SetResourceReference(TreeView.BorderBrushProperty, "CardBorder");
            _folderTree.SetResourceReference(TreeView.ForegroundProperty, "TextPrimary");
            Grid.SetRow(_folderTree, 2);
            rightGrid.Children.Add(_folderTree);

            rightCard.Child = rightGrid;
            Grid.SetColumn(rightCard, 2);
            splitGrid.Children.Add(rightCard);

            Grid.SetRow(splitGrid, 2);
            rootGrid.Children.Add(splitGrid);

            // 4. Footer / progress bar + version
            Border footerCard = CreateCard(new Thickness(10, 8, 10, 8));
            footerCard.Margin = new Thickness(0, 10, 0, 0);
            Grid footerGrid = new Grid();
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _statusBarText = new TextBlock
            {
                Text = L.T("StatusReady"),
                VerticalAlignment = VerticalAlignment.Center
            };
            _statusBarText.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            Grid.SetColumn(_statusBarText, 0);

            _progressBar = new ProgressBar
            {
                Height = 16,
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Margin = new Thickness(12, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_progressBar, 1);

            _cancelBtn = CreateButton(L.T("Cancel"), false);
            _cancelBtn.Height = 26;
            _cancelBtn.IsEnabled = false;
            _cancelBtn.Click += delegate { CancelAllBackgroundWork(); };
            Grid.SetColumn(_cancelBtn, 2);

            TextBlock versionBadge = new TextBlock
            {
                Text = "v" + AppInfo.Version,
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 11,
                Margin = new Thickness(12, 0, 2, 0),
                Cursor = System.Windows.Input.Cursors.Hand,
                ToolTip = L.T("SecAbout"),
                TextDecorations = TextDecorations.Underline
            };
            versionBadge.SetResourceReference(TextBlock.ForegroundProperty, "AccentText");
            versionBadge.MouseLeftButtonUp += delegate { ShowAboutDialog(); };
            Grid.SetColumn(versionBadge, 3);

            footerGrid.Children.Add(_statusBarText);
            footerGrid.Children.Add(_progressBar);
            footerGrid.Children.Add(_cancelBtn);
            footerGrid.Children.Add(versionBadge);
            footerCard.Child = footerGrid;

            Grid.SetRow(footerCard, 3);
            rootGrid.Children.Add(footerCard);

            Content = rootGrid;
        }

        private void OpenSettingsDialog()
        {
            if (_isBusy)
            {
                ShowAppMessage(L.T("MsgInfo"), L.T("MsgBusy"));
                return;
            }

            PersistCurrentDirectories();
            string prevLang = _settings.Language ?? "pl";
            SettingsWindow dlg = new SettingsWindow(this, _settings);
            if (dlg.ShowDialog() == true && dlg.ResultSettings != null)
            {
                _settings = dlg.ResultSettings;
                ThemeManager.ApplyTheme(_settings.DarkMode);
                L.CurrentLanguage = _settings.Language;

                if (!string.Equals(prevLang, _settings.Language, StringComparison.OrdinalIgnoreCase))
                {
                    Title = L.F("AppTitle", AppInfo.Name, AppInfo.Version);
                    BuildUi();
                    _videoListBox.ItemsSource = _videosView;
                }

                _sourceBox.Text = _settings.SourceDir ?? "";
                _destBox.Text = _settings.DestDir ?? "";
                ImporterService.SaveSettings(_settings);
                RefreshDynamicCountersAndTree();
            }
        }

        private DataTemplate CreateVideoCardTemplate()
        {
            DataTemplate template = new DataTemplate(typeof(VideoFileItem));

            FrameworkElementFactory card = new FrameworkElementFactory(typeof(Border));
            card.SetBinding(Border.WidthProperty, new Binding("CardWidth")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(MainWindow), 1)
            });
            card.SetValue(Border.MarginProperty, new Thickness(5));
            card.SetValue(Border.PaddingProperty, new Thickness(8));
            card.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            card.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            card.SetResourceReference(Border.BorderBrushProperty, "ItemCardBorder");
            card.SetResourceReference(Border.BackgroundProperty, "ItemCardBg");

            FrameworkElementFactory stack = new FrameworkElementFactory(typeof(StackPanel));

            // Thumbnail box
            FrameworkElementFactory thumbBorder = new FrameworkElementFactory(typeof(Border));
            thumbBorder.SetBinding(Border.HeightProperty, new Binding("ThumbHeight")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(MainWindow), 1)
            });
            thumbBorder.SetResourceReference(Border.BackgroundProperty, "ThumbBoxBg");
            thumbBorder.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            thumbBorder.SetValue(Border.MarginProperty, new Thickness(0, 0, 0, 6));

            FrameworkElementFactory img = new FrameworkElementFactory(typeof(Image));
            img.SetBinding(Image.SourceProperty, new Binding("Thumbnail"));
            img.SetValue(Image.StretchProperty, Stretch.Uniform);
            thumbBorder.AppendChild(img);
            stack.AppendChild(thumbBorder);

            // Checkbox + Filename
            FrameworkElementFactory check = new FrameworkElementFactory(typeof(CheckBox));
            check.SetBinding(CheckBox.IsCheckedProperty, new Binding("IsSelected") { Mode = BindingMode.TwoWay });
            check.SetBinding(CheckBox.IsEnabledProperty, new Binding("CanSelect"));
            check.SetBinding(CheckBox.ContentProperty, new Binding("FileName"));
            check.SetValue(CheckBox.FontWeightProperty, FontWeights.SemiBold);
            check.SetResourceReference(CheckBox.ForegroundProperty, "TextPrimary");
            check.SetValue(CheckBox.MarginProperty, new Thickness(0, 0, 0, 3));
            check.AddHandler(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, new RoutedEventHandler(OnCheckBoxClicked));
            stack.AppendChild(check);

            // Date & Size
            FrameworkElementFactory meta = new FrameworkElementFactory(typeof(TextBlock));
            meta.SetValue(TextBlock.FontSizeProperty, 11.0);
            meta.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
            MultiBinding metaBind = new MultiBinding { StringFormat = "{0}  •  {1}" };
            metaBind.Bindings.Add(new Binding("DateDisplay"));
            metaBind.Bindings.Add(new Binding("SizeDisplay"));
            meta.SetBinding(TextBlock.TextProperty, metaBind);
            stack.AppendChild(meta);

            // Target relative path (+ new filename if renamed)
            FrameworkElementFactory relPath = new FrameworkElementFactory(typeof(TextBlock));
            relPath.SetValue(TextBlock.FontSizeProperty, 11.0);
            relPath.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
            relPath.SetValue(TextBlock.MarginProperty, new Thickness(0, 2, 0, 4));
            relPath.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
            MultiBinding targetBind = new MultiBinding { StringFormat = "{0}\\{1}" };
            targetBind.Bindings.Add(new Binding("RelativeTargetDir"));
            targetBind.Bindings.Add(new Binding("TargetFileName"));
            relPath.SetBinding(TextBlock.TextProperty, targetBind);
            relPath.SetBinding(TextBlock.ToolTipProperty, new Binding("TargetPath"));
            stack.AppendChild(relPath);

            // Status label + MD5 badge
            FrameworkElementFactory statusDock = new FrameworkElementFactory(typeof(DockPanel));
            statusDock.SetValue(DockPanel.LastChildFillProperty, true);

            FrameworkElementFactory md5Badge = new FrameworkElementFactory(typeof(TextBlock));
            md5Badge.SetValue(TextBlock.FontSizeProperty, 11.0);
            md5Badge.SetValue(TextBlock.FontWeightProperty, FontWeights.Bold);
            md5Badge.SetBinding(TextBlock.TextProperty, new Binding("HashBadgeText"));
            md5Badge.SetBinding(TextBlock.ToolTipProperty, new Binding("HashToolTip"));
            md5Badge.SetValue(DockPanel.DockProperty, Dock.Right);

            Style md5Style = new Style(typeof(TextBlock));
            md5Style.Setters.Add(new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension("TextSecondary")));
            DataTrigger hasHashTrigger = new DataTrigger { Binding = new Binding("HasHash"), Value = true };
            hasHashTrigger.Setters.Add(new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension("ImportBtnBg")));
            md5Style.Triggers.Add(hasHashTrigger);
            md5Badge.SetValue(FrameworkElement.StyleProperty, md5Style);

            statusDock.AppendChild(md5Badge);

            FrameworkElementFactory statusText = new FrameworkElementFactory(typeof(TextBlock));
            statusText.SetValue(TextBlock.FontSizeProperty, 11.0);
            statusText.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            statusText.SetBinding(TextBlock.TextProperty, new Binding("StatusLabel"));
            statusText.SetBinding(TextBlock.ToolTipProperty, new Binding("StatusNote"));
            statusText.SetResourceReference(TextBlock.ForegroundProperty, "AccentText");
            statusDock.AppendChild(statusText);

            stack.AppendChild(statusDock);

            card.AppendChild(stack);
            template.VisualTree = card;
            return template;
        }

        private void ShowRemovableDrivesMenu(Button anchor)
        {
            ContextMenu menu = new ContextMenu();
            menu.SetResourceReference(ContextMenu.BackgroundProperty, "InputBg");
            menu.SetResourceReference(ContextMenu.ForegroundProperty, "TextPrimary");
            menu.SetResourceReference(ContextMenu.BorderBrushProperty, "InputBorder");

            bool foundAny = false;
            try
            {
                foreach (DriveInfo drive in DriveInfo.GetDrives())
                {
                    if (drive.DriveType == DriveType.Removable && drive.IsReady)
                    {
                        foundAny = true;
                        string label = string.IsNullOrWhiteSpace(drive.VolumeLabel)
                            ? string.Format("{0} ({1})", drive.Name, VideoFileItem.FormatBytes(drive.TotalSize))
                            : string.Format("{0} ({1} — {2})", drive.Name, drive.VolumeLabel, VideoFileItem.FormatBytes(drive.TotalSize));

                        string drivePath = drive.RootDirectory.FullName;
                        MenuItem mi = new MenuItem { Header = label };
                        mi.SetResourceReference(MenuItem.ForegroundProperty, "TextPrimary");
                        mi.Click += delegate
                        {
                            _sourceBox.Text = drivePath;
                            PersistCurrentDirectories();
                        };
                        menu.Items.Add(mi);
                    }
                }
            }
            catch
            {
            }

            if (!foundAny)
            {
                MenuItem empty = new MenuItem { Header = L.T("NoRemovableDrives"), IsEnabled = false };
                menu.Items.Add(empty);
            }

            menu.PlacementTarget = anchor;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        private void OnVideoListDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            VideoFileItem item = _videoListBox != null ? _videoListBox.SelectedItem as VideoFileItem : null;
            if (item == null || string.IsNullOrWhiteSpace(item.SourcePath) || !File.Exists(item.SourcePath))
            {
                return;
            }
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(item.SourcePath)
                {
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                ShowAppMessage(L.T("MsgError"), ex.Message);
            }
        }

        private void OnCheckBoxClicked(object sender, RoutedEventArgs e)
        {
            CheckBox cb = sender as CheckBox;
            VideoFileItem clickedItem = cb != null ? cb.DataContext as VideoFileItem : null;
            if (cb != null && clickedItem != null && _videoListBox != null && _videoListBox.SelectedItems.Count > 1)
            {
                if (_videoListBox.SelectedItems.Contains(clickedItem))
                {
                    bool newState = (cb.IsChecked == true);
                    foreach (object sel in _videoListBox.SelectedItems)
                    {
                        VideoFileItem v = sel as VideoFileItem;
                        if (v != null && v.CanSelect)
                        {
                            v.IsSelected = newState;
                        }
                    }
                }
            }
            RefreshDynamicCountersAndTree();
        }

        private void SetNewSelection(bool selected)
        {
            foreach (VideoFileItem item in _videos)
            {
                if (item.Status == ImportStatus.New)
                {
                    item.IsSelected = selected;
                }
            }
            RefreshDynamicCountersAndTree();
        }

        private bool FilterVideoItem(object obj)
        {
            VideoFileItem item = obj as VideoFileItem;
            if (item == null) return false;

            int idx = _filterCombo != null ? _filterCombo.SelectedIndex : 0;
            if (idx == 1) return item.Status == ImportStatus.New;
            if (idx == 2) return item.Status == ImportStatus.AlreadyImported || item.Status == ImportStatus.Imported;
            return true;
        }

        private void BrowseFolder(TextBox targetBox, string description)
        {
            using (Forms.FolderBrowserDialog dlg = new Forms.FolderBrowserDialog())
            {
                dlg.Description = description;
                dlg.ShowNewFolderButton = true;
                if (!string.IsNullOrWhiteSpace(targetBox.Text) && Directory.Exists(targetBox.Text))
                {
                    dlg.SelectedPath = targetBox.Text;
                }
                if (dlg.ShowDialog() == Forms.DialogResult.OK)
                {
                    targetBox.Text = dlg.SelectedPath;
                    PersistCurrentDirectories();
                }
            }
        }

        private async Task ScanAsync()
        {
            if (_isBusy) return;

            string sourceDir = _sourceBox.Text.Trim();
            string destDir = _destBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(sourceDir) || !Directory.Exists(sourceDir))
            {
                ShowAppMessage(L.T("MsgNoSourceTitle"), L.T("MsgNoSource"));
                return;
            }

            PersistCurrentDirectories();

            CancelAllBackgroundWork();
            _scanCts = new CancellationTokenSource();
            CancellationToken token = _scanCts.Token;

            SetBusy(true, L.T("StatusScanning"));
            _videos.Clear();
            _folderTree.Items.Clear();
            _progressBar.IsIndeterminate = true;

            try
            {
                AppSettings scanSettings = _settings.Clone();
                ScanResult result = await Task.Run(delegate
                {
                    return ImporterService.Scan(sourceDir, destDir, scanSettings, token);
                }, token);

                _lastScanResult = result;
                foreach (VideoFileItem item in result.Videos)
                {
                    _videos.Add(item);
                }

                RefreshDynamicCountersAndTree();
                _statusBarText.Text = L.F("StatusScanDone", result.Videos.Count);

                StartThumbnailLoading(result.Videos);

                if (scanSettings.SkipAlreadyImported && scanSettings.VerifyByChecksum &&
                    !string.IsNullOrWhiteSpace(destDir) && result.Videos.Count > 0)
                {
                    _progressBar.IsIndeterminate = false;
                    _progressBar.Value = 0;
                    _statusBarText.Text = L.T("StatusMd5");
                    await Task.Run(delegate
                    {
                        ImporterService.VerifyChecksums(
                            result.Videos,
                            destDir,
                            scanSettings,
                            delegate(int done, int total, string fileName)
                            {
                                Dispatcher.BeginInvoke(new Action(delegate
                                {
                                    _progressBar.Value = total > 0 ? (done * 100.0) / total : 0;
                                    if (!string.IsNullOrEmpty(fileName))
                                    {
                                        _statusBarText.Text = L.F("StatusMd5Progress",
                                            done + 1, total, fileName);
                                    }
                                }));
                            },
                            delegate(VideoFileItem updated)
                            {
                                Dispatcher.BeginInvoke(new Action(delegate
                                {
                                    RefreshDynamicCountersAndTree();
                                }));
                            },
                            token);
                    }, token);

                    RefreshDynamicCountersAndTree();
                    _statusBarText.Text = L.F("StatusScanMd5Done", result.Videos.Count);
                }
            }
            catch (OperationCanceledException)
            {
                _statusBarText.Text = L.T("StatusScanCancelled");
            }
            catch (Exception ex)
            {
                ShowAppMessage(L.T("MsgError"), L.F("MsgScanErr", ex.Message));
                _statusBarText.Text = L.T("StatusScanError");
            }
            finally
            {
                _progressBar.IsIndeterminate = false;
                _progressBar.Value = 0;
                SetBusy(false, null);
            }
        }

        private void StartThumbnailLoading(IList<VideoFileItem> items)
        {
            if (_thumbCts != null) _thumbCts.Cancel();
            _thumbCts = new CancellationTokenSource();
            CancellationToken token = _thumbCts.Token;

            Task.Run(delegate
            {
                SemaphoreSlim throttler = new SemaphoreSlim(4);
                List<Task> tasks = new List<Task>();

                foreach (VideoFileItem item in items)
                {
                    if (token.IsCancellationRequested) break;
                    VideoFileItem current = item;

                    tasks.Add(Task.Run(delegate
                    {
                        try
                        {
                            throttler.Wait(token);
                        }
                        catch (OperationCanceledException)
                        {
                            return;
                        }

                        try
                        {
                            if (token.IsCancellationRequested) return;
                            BitmapSource bmp = ThumbnailHelper.GetThumbnail(current.SourcePath, 320, 180);
                            if (bmp != null && !token.IsCancellationRequested)
                            {
                                Dispatcher.BeginInvoke(new Action(delegate
                                {
                                    current.Thumbnail = bmp;
                                }));
                            }
                        }
                        finally
                        {
                            throttler.Release();
                        }
                    }, token));
                }

                try
                {
                    Task.WaitAll(tasks.ToArray());
                }
                catch
                {
                }
            }, token);
        }

        private async Task ImportAsync()
        {
            if (_isBusy) return;

            string destDir = _destBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(destDir))
            {
                ShowAppMessage(L.T("MsgNoDestTitle"), L.T("MsgNoDest"));
                return;
            }

            List<VideoFileItem> toImport = new List<VideoFileItem>();
            foreach (VideoFileItem item in _videos)
            {
                if ((item.Status == ImportStatus.New || item.Status == ImportStatus.AlreadyImported) && item.IsSelected)
                {
                    toImport.Add(item);
                }
            }

            if (toImport.Count == 0)
            {
                ShowAppMessage(L.T("MsgInfo"), L.T("MsgNothingSelected"));
                return;
            }

            PersistCurrentDirectories();

            _importCts = new CancellationTokenSource();
            CancellationToken token = _importCts.Token;

            SetBusy(true, L.T("StatusImportStart"));
            _progressBar.IsIndeterminate = false;
            _progressBar.Value = 0;

            try
            {
                bool verifyChecksum = _settings.VerifyByChecksum;
                int importedCount = await Task.Run(delegate
                {
                    return ImporterService.ImportFiles(
                        toImport,
                        destDir,
                        verifyChecksum,
                        delegate(ImportProgress p)
                        {
                            Dispatcher.BeginInvoke(new Action(delegate
                            {
                                double pct = p.TotalBytes > 0
                                    ? (p.CopiedBytes * 100.0) / p.TotalBytes
                                    : (p.TotalFiles > 0 ? (p.CompletedFiles * 100.0) / p.TotalFiles : 0);
                                _progressBar.Value = Math.Min(100, pct);
                                if (!string.IsNullOrEmpty(p.CurrentFileName))
                                {
                                    _statusBarText.Text = L.F("StatusCopying",
                                        p.CompletedFiles + 1, p.TotalFiles, p.CurrentFileName);
                                }
                            }));
                        },
                        delegate(VideoFileItem updated)
                        {
                            Dispatcher.BeginInvoke(new Action(delegate
                            {
                                RefreshDynamicCountersAndTree();
                            }));
                        },
                        token);
                }, token);

                RefreshDynamicCountersAndTree();
                _progressBar.Value = 100;
                _statusBarText.Text = L.F("StatusImportDone", importedCount);
                ShowAppMessage(L.T("MsgReady"), L.F("MsgImportDone", importedCount));
            }
            catch (OperationCanceledException)
            {
                RefreshDynamicCountersAndTree();
                _statusBarText.Text = L.T("StatusImportCancelled");
            }
            catch (Exception ex)
            {
                ShowAppMessage(L.T("MsgError"), L.F("MsgImportErr", ex.Message));
                _statusBarText.Text = L.T("StatusImportError");
            }
            finally
            {
                SetBusy(false, null);
            }
        }

        private void RefreshDynamicCountersAndTree()
        {
            int selectedNewCount = 0;
            long selectedNewBytes = 0;
            int skippedCount = 0;

            foreach (VideoFileItem item in _videos)
            {
                if ((item.Status == ImportStatus.New || item.Status == ImportStatus.AlreadyImported) && item.IsSelected)
                {
                    selectedNewCount++;
                    selectedNewBytes += item.FileSize;
                }
                else if ((item.Status == ImportStatus.AlreadyImported && !item.IsSelected) || item.Status == ImportStatus.Imported)
                {
                    skippedCount++;
                }
            }

            int photosSkipped = _lastScanResult != null ? _lastScanResult.SkippedPhotosCount : 0;

            _summaryNewText.Text = L.F("ToImportCount",
                selectedNewCount, VideoFileItem.FormatBytes(selectedNewBytes));
            _summarySkippedText.Text = L.F("SkippedImportedCount", skippedCount);
            _summaryPhotosText.Text = L.F("SkippedPhotosCount", photosSkipped);

            _rightCountText.Text = L.F("RightFilesToCopy", selectedNewCount);
            _rightSizeText.Text = L.F("RightTotalSize", VideoFileItem.FormatBytes(selectedNewBytes));
            _rightSkippedText.Text = L.F("RightSkipped", skippedCount);

            _importBtn.IsEnabled = !_isBusy && selectedNewCount > 0 && !string.IsNullOrWhiteSpace(_destBox.Text);

            if (_lastScanResult != null)
            {
                ImporterService.BuildTree(_lastScanResult, _destBox.Text.Trim());
                PopulateTreeView(_lastScanResult.TreeRoots);
            }
        }

        private void PopulateTreeView(IList<FolderTreeNode> roots)
        {
            _folderTree.Items.Clear();
            foreach (FolderTreeNode root in roots)
            {
                _folderTree.Items.Add(CreateTreeViewItem(root));
            }
        }

        private TreeViewItem CreateTreeViewItem(FolderTreeNode node)
        {
            TreeViewItem tvi = new TreeViewItem
            {
                Header = node.DisplayText,
                IsExpanded = true
            };
            tvi.SetResourceReference(TreeViewItem.ForegroundProperty, "TextPrimary");
            foreach (FolderTreeNode child in node.Children)
            {
                tvi.Items.Add(CreateTreeViewItem(child));
            }
            return tvi;
        }

        private void SetBusy(bool busy, string status)
        {
            _isBusy = busy;
            _scanBtn.IsEnabled = !busy;
            _settingsBtn.IsEnabled = !busy;
            _cancelBtn.IsEnabled = busy;
            if (!busy)
            {
                RefreshDynamicCountersAndTree();
            }
            else
            {
                _importBtn.IsEnabled = false;
            }
            if (!string.IsNullOrEmpty(status))
            {
                _statusBarText.Text = status;
            }
        }

        private static Border CreateCard(Thickness padding)
        {
            Border card = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = padding
            };
            card.SetResourceReference(Border.BackgroundProperty, "CardBg");
            card.SetResourceReference(Border.BorderBrushProperty, "CardBorder");
            return card;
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
                btn.SetResourceReference(Button.BackgroundProperty, "PrimaryBtnBg");
                btn.Foreground = Brushes.White;
                btn.BorderThickness = new Thickness(0);
            }
            else
            {
                btn.SetResourceReference(Button.BackgroundProperty, "ButtonBg");
                btn.SetResourceReference(Button.ForegroundProperty, "ButtonText");
                btn.SetResourceReference(Button.BorderBrushProperty, "ButtonBorder");
            }

            return btn;
        }

        private void ShowAppMessage(string title, string message)
        {
            Window dlg = new Window
            {
                Owner = this,
                Title = title,
                Width = 420,
                SizeToContent = SizeToContent.Height,
                ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Topmost = true,
                ShowInTaskbar = false,
                FontFamily = FontFamily,
                Icon = Icon
            };
            dlg.SetResourceReference(BackgroundProperty, "WindowBg");
            dlg.SetResourceReference(ForegroundProperty, "TextPrimary");

            Border card = CreateCard(new Thickness(16));
            card.Margin = new Thickness(12);
            StackPanel stack = new StackPanel();

            TextBlock msgText = new TextBlock
            {
                Text = message,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 13,
                Margin = new Thickness(0, 0, 0, 16)
            };
            msgText.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            stack.Children.Add(msgText);

            Button okBtn = CreateButton("OK", true);
            okBtn.Width = 96;
            okBtn.HorizontalAlignment = HorizontalAlignment.Right;
            okBtn.IsDefault = true;
            okBtn.IsCancel = true;
            okBtn.Click += delegate { dlg.Close(); };
            stack.Children.Add(okBtn);

            card.Child = stack;
            dlg.Content = card;
            dlg.ShowDialog();
        }

        private void ShowAboutDialog()
        {
            Window dlg = new Window
            {
                Owner = this,
                Title = L.T("SecAbout") + " — " + AppInfo.Name,
                Width = 480,
                SizeToContent = SizeToContent.Height,
                ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Topmost = true,
                ShowInTaskbar = false,
                FontFamily = FontFamily,
                Icon = Icon
            };
            dlg.SetResourceReference(BackgroundProperty, "WindowBg");
            dlg.SetResourceReference(ForegroundProperty, "TextPrimary");

            Border card = CreateCard(new Thickness(16));
            card.Margin = new Thickness(12);
            StackPanel stack = new StackPanel();

            TextBlock versionInfo = new TextBlock
            {
                Text = L.F("AboutVer", AppInfo.Name, AppInfo.Version),
                FontWeight = FontWeights.SemiBold,
                FontSize = 14
            };
            versionInfo.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            stack.Children.Add(versionInfo);

            TextBlock authorInfo = new TextBlock { Margin = new Thickness(0, 6, 0, 0) };
            authorInfo.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            authorInfo.Inlines.Add(new System.Windows.Documents.Run(L.F("AboutAuthor", AppInfo.Author) + "  •  "));
            System.Windows.Documents.Hyperlink webLink = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run(AppInfo.Website))
            {
                NavigateUri = new Uri("https://" + AppInfo.Website)
            };
            webLink.SetResourceReference(System.Windows.Documents.Hyperlink.ForegroundProperty, "AccentText");
            webLink.RequestNavigate += delegate
            {
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://" + AppInfo.Website) { UseShellExecute = true }); } catch { }
            };
            authorInfo.Inlines.Add(webLink);
            stack.Children.Add(authorInfo);

            TextBlock licenseInfo = new TextBlock
            {
                Text = L.F("AboutLicense", L.T("LicenseShort"), AppInfo.Copyright),
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 0)
            };
            licenseInfo.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            stack.Children.Add(licenseInfo);

            TextBlock pathInfo = new TextBlock
            {
                Text = L.T("AboutConfig"),
                FontSize = 11,
                Margin = new Thickness(0, 4, 0, 14)
            };
            pathInfo.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
            stack.Children.Add(pathInfo);

            DockPanel btnRow = new DockPanel { LastChildFill = false };
            Button licBtn = CreateButton(L.T("ShowLicenseBtn"), false);
            licBtn.Height = 28;
            licBtn.Click += delegate { SettingsWindow.ShowLicenseDialog(dlg); };
            DockPanel.SetDock(licBtn, Dock.Left);
            btnRow.Children.Add(licBtn);

            Button closeBtn = CreateButton(L.T("CloseBtn"), true);
            closeBtn.Width = 96;
            closeBtn.Height = 28;
            closeBtn.IsDefault = true;
            closeBtn.IsCancel = true;
            closeBtn.Click += delegate { dlg.Close(); };
            DockPanel.SetDock(closeBtn, Dock.Right);
            btnRow.Children.Add(closeBtn);

            stack.Children.Add(btnRow);
            card.Child = stack;
            dlg.Content = card;
            dlg.ShowDialog();
        }
    }
}
