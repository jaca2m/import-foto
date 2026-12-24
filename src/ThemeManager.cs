using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;

namespace VideoImporter
{
    public static class AppInfo
    {
        public const string Name = "Importer Filmów";
        public const string Version = "1.10.0";
        public const string AssemblyVersion = "1.10.0.0";
        public const string License = "Freeware (zakaz odsprzedaży)";
        public const string Author = "Jacek Markiewicz";
        public const string Website = "www.jacekmarkiewicz.pl";
        public const string Copyright = "Copyright (c) 2026 Jacek Markiewicz (www.jacekmarkiewicz.pl)";
    }

    public static class ThemeManager
    {
        private static bool _stylesInitialized;

        public static bool IsDarkMode { get; private set; }

        public static void ApplyTheme(bool darkMode)
        {
            IsDarkMode = darkMode;
            ResourceDictionary res = Application.Current != null ? Application.Current.Resources : null;
            if (res == null) return;

            if (darkMode)
            {
                SetBrush(res, "WindowBg", Color.FromRgb(22, 25, 31));
                SetBrush(res, "CardBg", Color.FromRgb(32, 36, 44));
                SetBrush(res, "CardBorder", Color.FromRgb(52, 58, 70));
                SetBrush(res, "SubBoxBg", Color.FromRgb(27, 38, 59));
                SetBrush(res, "SubBoxBorder", Color.FromRgb(54, 79, 122));
                SetBrush(res, "TextPrimary", Color.FromRgb(236, 240, 245));
                SetBrush(res, "TextSecondary", Color.FromRgb(162, 171, 186));
                SetBrush(res, "AccentText", Color.FromRgb(110, 168, 254));
                SetBrush(res, "InputBg", Color.FromRgb(24, 27, 34));
                SetBrush(res, "InputBorder", Color.FromRgb(74, 83, 100));
                SetBrush(res, "ButtonBg", Color.FromRgb(48, 54, 66));
                SetBrush(res, "ButtonBorder", Color.FromRgb(82, 91, 110));
                SetBrush(res, "ButtonText", Color.FromRgb(240, 244, 248));
                SetBrush(res, "ButtonHoverOverlay", Color.FromArgb(28, 255, 255, 255));
                SetBrush(res, "PrimaryBtnBg", Color.FromRgb(37, 110, 245));
                SetBrush(res, "ImportBtnBg", Color.FromRgb(25, 145, 82));
                SetBrush(res, "ThumbBoxBg", Color.FromRgb(14, 16, 20));
                SetBrush(res, "ItemCardBg", Color.FromRgb(38, 43, 53));
                SetBrush(res, "ItemCardBorder", Color.FromRgb(58, 66, 80));
                SetBrush(res, "DisabledBg", Color.FromRgb(36, 40, 48));
                SetBrush(res, "DisabledText", Color.FromRgb(128, 138, 156));
                SetBrush(res, "DisabledBorder", Color.FromRgb(55, 62, 74));
                SetBrush(res, "ScrollTrackBg", Color.FromRgb(25, 29, 36));
                SetBrush(res, "ScrollThumbBg", Color.FromRgb(72, 81, 99));
                SetBrush(res, "ScrollThumbHoverBg", Color.FromRgb(98, 110, 134));
                SetBrush(res, "ProgressTrackBg", Color.FromRgb(24, 28, 35));
                SetBrush(res, "ProgressBarFill", Color.FromRgb(37, 110, 245));

                // SystemColors overrides for ComboBox popup / TreeView / ListBox
                SetBrush(res, SystemColors.WindowBrushKey, Color.FromRgb(24, 27, 34));
                SetBrush(res, SystemColors.ControlTextBrushKey, Color.FromRgb(236, 240, 245));
                SetBrush(res, SystemColors.WindowTextBrushKey, Color.FromRgb(236, 240, 245));
                SetBrush(res, SystemColors.HighlightBrushKey, Color.FromRgb(37, 99, 235));
                SetBrush(res, SystemColors.HighlightTextBrushKey, Color.FromRgb(255, 255, 255));
                SetBrush(res, SystemColors.InactiveSelectionHighlightBrushKey, Color.FromRgb(45, 55, 72));
                SetBrush(res, SystemColors.InactiveSelectionHighlightTextBrushKey, Color.FromRgb(236, 240, 245));
            }
            else
            {
                SetBrush(res, "WindowBg", Color.FromRgb(243, 245, 248));
                SetBrush(res, "CardBg", Color.FromRgb(255, 255, 255));
                SetBrush(res, "CardBorder", Color.FromRgb(222, 226, 232));
                SetBrush(res, "SubBoxBg", Color.FromRgb(237, 243, 255));
                SetBrush(res, "SubBoxBorder", Color.FromRgb(198, 218, 255));
                SetBrush(res, "TextPrimary", Color.FromRgb(28, 33, 40));
                SetBrush(res, "TextSecondary", Color.FromRgb(95, 103, 115));
                SetBrush(res, "AccentText", Color.FromRgb(15, 98, 254));
                SetBrush(res, "InputBg", Color.FromRgb(255, 255, 255));
                SetBrush(res, "InputBorder", Color.FromRgb(200, 206, 216));
                SetBrush(res, "ButtonBg", Color.FromRgb(245, 247, 250));
                SetBrush(res, "ButtonBorder", Color.FromRgb(205, 212, 222));
                SetBrush(res, "ButtonText", Color.FromRgb(35, 40, 48));
                SetBrush(res, "ButtonHoverOverlay", Color.FromArgb(14, 0, 0, 0));
                SetBrush(res, "PrimaryBtnBg", Color.FromRgb(15, 98, 254));
                SetBrush(res, "ImportBtnBg", Color.FromRgb(22, 133, 73));
                SetBrush(res, "ThumbBoxBg", Color.FromRgb(26, 30, 36));
                SetBrush(res, "ItemCardBg", Color.FromRgb(255, 255, 255));
                SetBrush(res, "ItemCardBorder", Color.FromRgb(218, 223, 230));
                SetBrush(res, "DisabledBg", Color.FromRgb(236, 239, 244));
                SetBrush(res, "DisabledText", Color.FromRgb(145, 153, 166));
                SetBrush(res, "DisabledBorder", Color.FromRgb(215, 220, 228));
                SetBrush(res, "ScrollTrackBg", Color.FromRgb(236, 240, 245));
                SetBrush(res, "ScrollThumbBg", Color.FromRgb(182, 192, 206));
                SetBrush(res, "ScrollThumbHoverBg", Color.FromRgb(145, 158, 176));
                SetBrush(res, "ProgressTrackBg", Color.FromRgb(226, 231, 239));
                SetBrush(res, "ProgressBarFill", Color.FromRgb(15, 98, 254));

                SetBrush(res, SystemColors.WindowBrushKey, Color.FromRgb(255, 255, 255));
                SetBrush(res, SystemColors.ControlTextBrushKey, Color.FromRgb(28, 33, 40));
                SetBrush(res, SystemColors.WindowTextBrushKey, Color.FromRgb(28, 33, 40));
                SetBrush(res, SystemColors.HighlightBrushKey, Color.FromRgb(15, 98, 254));
                SetBrush(res, SystemColors.HighlightTextBrushKey, Color.FromRgb(255, 255, 255));
                SetBrush(res, SystemColors.InactiveSelectionHighlightBrushKey, Color.FromRgb(226, 232, 240));
                SetBrush(res, SystemColors.InactiveSelectionHighlightTextBrushKey, Color.FromRgb(28, 33, 40));
            }

            if (!_stylesInitialized)
            {
                InitializeControlStyles(res);
                _stylesInitialized = true;
            }
        }

        private static void InitializeControlStyles(ResourceDictionary res)
        {
            // Custom Button template so disabled / hover / normal states remain crisp in dark mode
            Style btnStyle = new Style(typeof(Button));
            ControlTemplate btnTemplate = new ControlTemplate(typeof(Button));

            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border), "bd");
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
            border.SetValue(Border.SnapsToDevicePixelsProperty, true);

            FrameworkElementFactory grid = new FrameworkElementFactory(typeof(Grid));
            FrameworkElementFactory hoverOverlay = new FrameworkElementFactory(typeof(Border), "hoverOverlay");
            hoverOverlay.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            hoverOverlay.SetValue(Border.BackgroundProperty, Brushes.Transparent);

            FrameworkElementFactory presenter = new FrameworkElementFactory(typeof(ContentPresenter), "cp");
            presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            presenter.SetValue(ContentPresenter.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));

            grid.AppendChild(hoverOverlay);
            grid.AppendChild(presenter);
            border.AppendChild(grid);
            btnTemplate.VisualTree = border;

            Trigger hoverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ButtonHoverOverlay"), "hoverOverlay"));
            btnTemplate.Triggers.Add(hoverTrigger);

            Trigger pressedTrigger = new Trigger { Property = System.Windows.Controls.Primitives.ButtonBase.IsPressedProperty, Value = true };
            pressedTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.82, "bd"));
            btnTemplate.Triggers.Add(pressedTrigger);

            Trigger disabledTrigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disabledTrigger.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("DisabledBg"), "bd"));
            disabledTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("DisabledBorder"), "bd"));
            disabledTrigger.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("DisabledText"), "cp"));
            btnTemplate.Triggers.Add(disabledTrigger);

            btnStyle.Setters.Add(new Setter(Control.TemplateProperty, btnTemplate));
            btnStyle.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
            res[typeof(Button)] = btnStyle;

            // TextBox caret & disabled appearance
            Style tbStyle = new Style(typeof(TextBox));
            tbStyle.Setters.Add(new Setter(TextBox.CaretBrushProperty, new DynamicResourceExtension("TextPrimary")));
            Trigger tbDisabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            tbDisabled.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("DisabledBg")));
            tbDisabled.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("DisabledText")));
            tbStyle.Triggers.Add(tbDisabled);
            res[typeof(TextBox)] = tbStyle;

            // ComboBoxItem readability
            Style cbiStyle = new Style(typeof(ComboBoxItem));
            cbiStyle.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("InputBg")));
            cbiStyle.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("TextPrimary")));
            cbiStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8, 5, 8, 5)));
            res[typeof(ComboBoxItem)] = cbiStyle;

            // Custom ComboBox template so dropdown button & popup match dark/light theme
            Style cbStyle = new Style(typeof(ComboBox));
            ControlTemplate cbTemplate = new ControlTemplate(typeof(ComboBox));

            FrameworkElementFactory cbRoot = new FrameworkElementFactory(typeof(Grid));

            FrameworkElementFactory toggle = new FrameworkElementFactory(typeof(System.Windows.Controls.Primitives.ToggleButton), "ToggleButton");
            toggle.SetValue(Control.FocusableProperty, false);
            toggle.SetValue(System.Windows.Controls.Primitives.ToggleButton.ClickModeProperty, ClickMode.Press);
            toggle.SetBinding(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty,
                new System.Windows.Data.Binding("IsDropDownOpen")
                {
                    RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent),
                    Mode = System.Windows.Data.BindingMode.TwoWay
                });

            ControlTemplate toggleTemplate = new ControlTemplate(typeof(System.Windows.Controls.Primitives.ToggleButton));
            FrameworkElementFactory toggleBorder = new FrameworkElementFactory(typeof(Border), "cbBorder");
            toggleBorder.SetValue(Border.BackgroundProperty, new DynamicResourceExtension("InputBg"));
            toggleBorder.SetValue(Border.BorderBrushProperty, new DynamicResourceExtension("InputBorder"));
            toggleBorder.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            toggleBorder.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));

            FrameworkElementFactory toggleGrid = new FrameworkElementFactory(typeof(Grid));
            FrameworkElementFactory col1 = new FrameworkElementFactory(typeof(ColumnDefinition));
            col1.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            FrameworkElementFactory col2 = new FrameworkElementFactory(typeof(ColumnDefinition));
            col2.SetValue(ColumnDefinition.WidthProperty, new GridLength(24));
            toggleGrid.AppendChild(col1);
            toggleGrid.AppendChild(col2);

            FrameworkElementFactory arrow = new FrameworkElementFactory(typeof(TextBlock));
            arrow.SetValue(TextBlock.TextProperty, "▾");
            arrow.SetValue(TextBlock.FontSizeProperty, 12.0);
            arrow.SetValue(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            arrow.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
            arrow.SetValue(TextBlock.ForegroundProperty, new DynamicResourceExtension("TextSecondary"));
            arrow.SetValue(Grid.ColumnProperty, 1);
            toggleGrid.AppendChild(arrow);

            toggleBorder.AppendChild(toggleGrid);
            toggleTemplate.VisualTree = toggleBorder;
            toggle.SetValue(Control.TemplateProperty, toggleTemplate);
            cbRoot.AppendChild(toggle);

            FrameworkElementFactory contentSite = new FrameworkElementFactory(typeof(ContentPresenter), "ContentSite");
            contentSite.SetValue(UIElement.IsHitTestVisibleProperty, false);
            contentSite.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemProperty));
            contentSite.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemTemplateProperty));
            contentSite.SetValue(ContentPresenter.MarginProperty, new Thickness(8, 2, 26, 2));
            contentSite.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            contentSite.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            cbRoot.AppendChild(contentSite);

            FrameworkElementFactory popup = new FrameworkElementFactory(typeof(System.Windows.Controls.Primitives.Popup), "Popup");
            popup.SetValue(System.Windows.Controls.Primitives.Popup.PlacementProperty, System.Windows.Controls.Primitives.PlacementMode.Bottom);
            popup.SetValue(System.Windows.Controls.Primitives.Popup.AllowsTransparencyProperty, true);
            popup.SetValue(UIElement.FocusableProperty, false);
            popup.SetValue(System.Windows.Controls.Primitives.Popup.PopupAnimationProperty, System.Windows.Controls.Primitives.PopupAnimation.Slide);
            popup.SetBinding(System.Windows.Controls.Primitives.Popup.IsOpenProperty,
                new System.Windows.Data.Binding("IsDropDownOpen")
                {
                    RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)
                });

            FrameworkElementFactory dropBorder = new FrameworkElementFactory(typeof(Border));
            dropBorder.SetValue(Border.BackgroundProperty, new DynamicResourceExtension("InputBg"));
            dropBorder.SetValue(Border.BorderBrushProperty, new DynamicResourceExtension("InputBorder"));
            dropBorder.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            dropBorder.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            dropBorder.SetBinding(FrameworkElement.MinWidthProperty,
                new System.Windows.Data.Binding("ActualWidth")
                {
                    RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)
                });
            dropBorder.SetValue(FrameworkElement.MaxHeightProperty, 220.0);

            FrameworkElementFactory dropScroll = new FrameworkElementFactory(typeof(ScrollViewer));
            dropScroll.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
            FrameworkElementFactory itemsPresenter = new FrameworkElementFactory(typeof(ItemsPresenter));
            dropScroll.AppendChild(itemsPresenter);
            dropBorder.AppendChild(dropScroll);
            popup.AppendChild(dropBorder);
            cbRoot.AppendChild(popup);

            cbTemplate.VisualTree = cbRoot;
            cbStyle.Setters.Add(new Setter(Control.TemplateProperty, cbTemplate));
            cbStyle.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("TextPrimary")));
            res[typeof(ComboBox)] = cbStyle;

            // ProgressBar dark/light template
            Style pbStyle = new Style(typeof(ProgressBar));
            ControlTemplate pbTemplate = new ControlTemplate(typeof(ProgressBar));

            FrameworkElementFactory pbTrack = new FrameworkElementFactory(typeof(Border), "PART_Track");
            pbTrack.SetValue(Border.BackgroundProperty, new DynamicResourceExtension("ProgressTrackBg"));
            pbTrack.SetValue(Border.BorderBrushProperty, new DynamicResourceExtension("CardBorder"));
            pbTrack.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            pbTrack.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));

            FrameworkElementFactory pbGrid = new FrameworkElementFactory(typeof(Grid));
            FrameworkElementFactory pbIndicator = new FrameworkElementFactory(typeof(Border), "PART_Indicator");
            pbIndicator.SetValue(Border.BackgroundProperty, new DynamicResourceExtension("ProgressBarFill"));
            pbIndicator.SetValue(Border.CornerRadiusProperty, new CornerRadius(3));
            pbIndicator.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            pbGrid.AppendChild(pbIndicator);
            pbTrack.AppendChild(pbGrid);
            pbTemplate.VisualTree = pbTrack;

            Trigger pbIndeterminate = new Trigger { Property = ProgressBar.IsIndeterminateProperty, Value = true };
            pbIndeterminate.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch, "PART_Indicator"));
            pbIndeterminate.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45, "PART_Indicator"));
            pbTemplate.Triggers.Add(pbIndeterminate);

            pbStyle.Setters.Add(new Setter(Control.TemplateProperty, pbTemplate));
            res[typeof(ProgressBar)] = pbStyle;

            // ScrollBar dark/light template (Vertical + Horizontal)
            Style sbStyle = new Style(typeof(ScrollBar));
            sbStyle.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ScrollTrackBg")));
            sbStyle.Setters.Add(new Setter(FrameworkElement.WidthProperty, 10.0));
            sbStyle.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 10.0));
            sbStyle.Setters.Add(new Setter(Control.TemplateProperty, CreateScrollBarTemplate(true)));

            Trigger horizTrigger = new Trigger { Property = ScrollBar.OrientationProperty, Value = Orientation.Horizontal };
            horizTrigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, double.NaN));
            horizTrigger.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
            horizTrigger.Setters.Add(new Setter(FrameworkElement.HeightProperty, 10.0));
            horizTrigger.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 10.0));
            horizTrigger.Setters.Add(new Setter(Control.TemplateProperty, CreateScrollBarTemplate(false)));
            sbStyle.Triggers.Add(horizTrigger);

            res[typeof(ScrollBar)] = sbStyle;

            // ListBoxItem selection style for thumbnail cards
            Style lbiStyle = new Style(typeof(ListBoxItem));
            ControlTemplate lbiTemplate = new ControlTemplate(typeof(ListBoxItem));
            FrameworkElementFactory lbiBorder = new FrameworkElementFactory(typeof(Border), "lbiBd");
            lbiBorder.SetValue(Border.BackgroundProperty, Brushes.Transparent);
            lbiBorder.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
            lbiBorder.SetValue(Border.BorderThicknessProperty, new Thickness(2));
            lbiBorder.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            lbiBorder.SetValue(FrameworkElement.MarginProperty, new Thickness(2));
            FrameworkElementFactory lbiPresenter = new FrameworkElementFactory(typeof(ContentPresenter));
            lbiBorder.AppendChild(lbiPresenter);
            lbiTemplate.VisualTree = lbiBorder;

            Trigger lbiSelected = new Trigger { Property = ListBoxItem.IsSelectedProperty, Value = true };
            lbiSelected.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("AccentText"), "lbiBd"));
            lbiSelected.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("SubBoxBg"), "lbiBd"));
            lbiTemplate.Triggers.Add(lbiSelected);

            lbiStyle.Setters.Add(new Setter(Control.TemplateProperty, lbiTemplate));
            lbiStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));
            res[typeof(ListBoxItem)] = lbiStyle;
        }

        private static ControlTemplate CreateScrollBarTemplate(bool vertical)
        {
            string cmdUp = vertical ? "ScrollBar.PageUpCommand" : "ScrollBar.PageLeftCommand";
            string cmdDown = vertical ? "ScrollBar.PageDownCommand" : "ScrollBar.PageRightCommand";

            string xaml =
                "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "                 xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' " +
                "                 TargetType='{x:Type ScrollBar}'>" +
                "  <Border Background='{DynamicResource ScrollTrackBg}' CornerRadius='5'>" +
                "    <Track Name='PART_Track' IsDirectionReversed='" + (vertical ? "True" : "False") + "'>" +
                "      <Track.DecreaseRepeatButton>" +
                "        <RepeatButton Command='{x:Static " + cmdUp + "}' Focusable='False'>" +
                "          <RepeatButton.Template><ControlTemplate TargetType='{x:Type RepeatButton}'><Border Background='Transparent'/></ControlTemplate></RepeatButton.Template>" +
                "        </RepeatButton>" +
                "      </Track.DecreaseRepeatButton>" +
                "      <Track.Thumb>" +
                "        <Thumb>" +
                "          <Thumb.Template>" +
                "            <ControlTemplate TargetType='{x:Type Thumb}'>" +
                "              <Border x:Name='thumbBd' Background='{DynamicResource ScrollThumbBg}' CornerRadius='4' Margin='1'/>" +
                "              <ControlTemplate.Triggers>" +
                "                <Trigger Property='IsMouseOver' Value='True'>" +
                "                  <Setter TargetName='thumbBd' Property='Background' Value='{DynamicResource ScrollThumbHoverBg}'/>" +
                "                </Trigger>" +
                "              </ControlTemplate.Triggers>" +
                "            </ControlTemplate>" +
                "          </Thumb.Template>" +
                "        </Thumb>" +
                "      </Track.Thumb>" +
                "      <Track.IncreaseRepeatButton>" +
                "        <RepeatButton Command='{x:Static " + cmdDown + "}' Focusable='False'>" +
                "          <RepeatButton.Template><ControlTemplate TargetType='{x:Type RepeatButton}'><Border Background='Transparent'/></ControlTemplate></RepeatButton.Template>" +
                "        </RepeatButton>" +
                "      </Track.IncreaseRepeatButton>" +
                "    </Track>" +
                "  </Border>" +
                "</ControlTemplate>";

            return (ControlTemplate)System.Windows.Markup.XamlReader.Parse(xaml);
        }

        private static void SetBrush(ResourceDictionary res, object key, Color color)
        {
            SolidColorBrush brush = new SolidColorBrush(color);
            brush.Freeze();
            res[key] = brush;
        }
    }
}
