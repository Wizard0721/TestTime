using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace ExamCountdown;

public static class Theme
{
    public static SolidColorBrush Brush(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
    public static readonly SolidColorBrush Background = Brush("#FCFCFD");
    public static readonly SolidColorBrush Surface = Brush("#F0F1F4");
    public static readonly SolidColorBrush Text = Brush("#24272C");
    public static readonly SolidColorBrush Muted = Brush("#777D86");
    public static readonly SolidColorBrush Accent = Brush("#295FA8");
    public static readonly SolidColorBrush Line = Brush("#E3E5E9");
    public static readonly SolidColorBrush WidgetSurface = Brush("#F8FAFD");
    public static readonly SolidColorBrush WidgetCard = Brush("#EAF0F7");
    public static readonly SolidColorBrush WidgetText = Brush("#29394D");
    public static readonly SolidColorBrush WidgetMuted = Brush("#5D6E82");
    public static readonly SolidColorBrush WidgetLine = Brush("#DDE5EF");
    public static readonly SolidColorBrush WidgetHover = Brush("#EAF0F7");
    public static readonly FontFamily WidgetFont = new("Noto Sans SC, Microsoft YaHei UI, Segoe UI");
    public static readonly FontFamily WidgetNumberFont = new("Segoe UI");
    public static readonly CornerRadius WidgetWindowRadius = new(20);
    public static readonly CornerRadius WidgetCardRadius = new(18);
    public static readonly CornerRadius WidgetToolbarRadius = new(8);
    public static readonly Color WidgetShadowColor = Color.FromRgb(29, 43, 64);
    public static readonly Geometry SettingsIcon = CreateSettingsIcon();
    public static readonly Geometry MinimizeIcon = Geometry.Parse("M3.5,8.5 H12.5");

    private static readonly ControlTemplate IconTemplate = (ControlTemplate)XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button">
          <Border x:Name="Chrome" Background="Transparent" CornerRadius="{TemplateBinding Border.CornerRadius}">
            <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Chrome" Property="Background" Value="#DFE8F3"/></Trigger>
            <Trigger Property="IsPressed" Value="True"><Setter TargetName="Chrome" Property="Background" Value="#D3DFEE"/></Trigger>
            <Trigger Property="IsEnabled" Value="False"><Setter TargetName="Chrome" Property="Opacity" Value="0.4"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """);

    private static readonly ControlTemplate ButtonTemplate = (ControlTemplate)XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button">
          <Border x:Name="Chrome" Background="{TemplateBinding Background}" CornerRadius="5"
                  BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}">
            <ContentPresenter Margin="{TemplateBinding Padding}" HorizontalAlignment="Center" VerticalAlignment="Center"/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Chrome" Property="Opacity" Value="0.7"/></Trigger>
            <Trigger Property="IsPressed" Value="True"><Setter TargetName="Chrome" Property="Opacity" Value="0.5"/></Trigger>
            <Trigger Property="IsEnabled" Value="False"><Setter TargetName="Chrome" Property="Opacity" Value="0.4"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """);

    public static readonly Style ScrollbarStyle = (Style)XamlReader.Parse("""
        <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
               xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ScrollBar">
          <Setter Property="Width" Value="5"/>
          <Setter Property="Template">
            <Setter.Value>
              <ControlTemplate TargetType="ScrollBar">
                <Track x:Name="PART_Track" IsDirectionReversed="True" Orientation="Vertical" Width="4" HorizontalAlignment="Right"
                       Minimum="{TemplateBinding Minimum}" Maximum="{TemplateBinding Maximum}"
                       ViewportSize="{TemplateBinding ViewportSize}"
                       Value="{Binding Value, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}">
                  <Track.DecreaseRepeatButton><RepeatButton Command="{x:Static ScrollBar.PageUpCommand}" Opacity="0" Focusable="False"/></Track.DecreaseRepeatButton>
                  <Track.Thumb>
                    <Thumb MinHeight="24">
                      <Thumb.Template><ControlTemplate TargetType="Thumb"><Border Background="#C7CBD2" CornerRadius="2"/></ControlTemplate></Thumb.Template>
                    </Thumb>
                  </Track.Thumb>
                  <Track.IncreaseRepeatButton><RepeatButton Command="{x:Static ScrollBar.PageDownCommand}" Opacity="0" Focusable="False"/></Track.IncreaseRepeatButton>
                </Track>
              </ControlTemplate>
            </Setter.Value>
          </Setter>
        </Style>
        """);

    public static TextBlock TextBlock(string text, double size = 14, Brush? brush = null, FontWeight? weight = null) => new()
    {
        Text = text, FontSize = size, Foreground = brush ?? Text,
        FontWeight = weight ?? FontWeights.Normal, TextWrapping = TextWrapping.Wrap,
        VerticalAlignment = VerticalAlignment.Center
    };

    public static Button Button(string text, RoutedEventHandler action, bool primary = false)
    {
        var button = new Button
        {
            Content = text, Foreground = primary ? Brushes.White : Text,
            Background = primary ? Accent : Surface,
            BorderBrush = primary ? Accent : Line,
            Padding = new Thickness(12, 7, 12, 7), Cursor = System.Windows.Input.Cursors.Hand,
            FontSize = 13, MinHeight = 32, Template = ButtonTemplate
        };
        button.Click += action;
        return button;
    }

    public static Button IconButton(Geometry icon, string tooltip, RoutedEventHandler action)
    {
        var button = Button("", action);
        button.Content = new System.Windows.Shapes.Path
        {
            Data = icon, Width = 16, Height = 16, Stretch = Stretch.None,
            Stroke = WidgetMuted, StrokeThickness = 1.2, StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
        };
        button.Width = 24; button.Height = 24; button.MinHeight = 24;
        button.Padding = new Thickness(0); button.Background = Brushes.Transparent;
        button.BorderThickness = new Thickness(0); button.Foreground = WidgetMuted;
        button.Template = IconTemplate; button.Focusable = false;
        button.ToolTip = tooltip;
        System.Windows.Automation.AutomationProperties.SetName(button, tooltip);
        return button;
    }

    private static Geometry CreateSettingsIcon()
    {
        // Same original geometric icon as the approved SVG, rendered natively in WPF.
        var outline = new StreamGeometry();
        using (var drawing = outline.Open())
        {
            bool first = true;
            for (int tooth = 0; tooth < 8; tooth++)
            foreach (var (fraction, radius) in new[] { (0.0, 5.7), (0.32, 5.7), (0.40, 4.5), (0.92, 4.5) })
            {
                double angle = (tooth + fraction) * Math.Tau / 8 - Math.PI / 2;
                var point = new Point(8 + Math.Cos(angle) * radius, 8 + Math.Sin(angle) * radius);
                if (first) { drawing.BeginFigure(point, false, true); first = false; }
                else drawing.LineTo(point, true, false);
            }
        }
        outline.Freeze();
        var icon = new GeometryGroup();
        icon.Children.Add(outline);
        icon.Children.Add(new EllipseGeometry(new Point(8, 8), 1.85, 1.85));
        icon.Freeze();
        return icon;
    }

    public static Border Card(UIElement child, Thickness? padding = null) => new()
    {
        Child = child, Background = Surface, CornerRadius = new CornerRadius(12),
        Padding = padding ?? new Thickness(16), BorderBrush = Line, BorderThickness = new Thickness(1)
    };

    public static StackPanel Stack(params UIElement[] children)
    {
        var stack = new StackPanel();
        foreach (var child in children) stack.Children.Add(child);
        return stack;
    }

    public static void Gap(Panel panel, double height = 12) => panel.Children.Add(new Border { Height = height });
}
