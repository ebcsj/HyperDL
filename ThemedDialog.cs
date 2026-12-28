using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using HyperDL.Localization;

namespace HyperDL;

/// <summary>
/// Themed modal dialog used instead of MessageBox.Show so confirmations and
/// error popups match the light/dark theme instead of breaking it with native
/// system dialogs. Code-built for the same reason as TextPromptWindow: the
/// project does not need another XAML file for a reusable message box. The
/// API mirrors MessageBox.Show and returns MessageBoxResult so call sites
/// read the same way as before.
/// </summary>
public sealed class ThemedDialog : Window
{
    private MessageBoxResult _result = MessageBoxResult.None;

    private ThemedDialog(
        Window? owner,
        string title,
        string message,
        MessageBoxButton buttons,
        MessageBoxImage icon)
    {
        Owner = owner;
        Title = title;
        Width = 480;
        MinHeight = 190;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = owner is null
            ? WindowStartupLocation.CenterScreen
            : WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "WindowBackground");
        SetResourceReference(ForegroundProperty, "TextPrimary");
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 13;

        var root = new Grid { Margin = new Thickness(22) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var header = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 12)
        };
        var glyph = new TextBlock
        {
            FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = 22,
            Margin = new Thickness(0, 0, 12, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Text = GlyphFor(icon)
        };
        glyph.SetResourceReference(TextBlock.ForegroundProperty, ColorKeyFor(icon));
        header.Children.Add(glyph);
        var caption = new TextBlock
        {
            Text = title,
            FontWeight = FontWeights.SemiBold,
            FontSize = 15,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        header.Children.Add(caption);
        root.Children.Add(header);

        var messageText = new TextBlock
        {
            Text = message,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = double.NaN
        };
        messageText.SetResourceReference(TextBlock.ForegroundProperty, "DetailText");
        var scroll = new ScrollViewer
        {
            MaxHeight = 280,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = messageText,
            Margin = new Thickness(0, 0, 0, 4)
        };
        Grid.SetRow(scroll, 1);
        root.Children.Add(scroll);

        var buttonsPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 14, 0, 0)
        };
        BuildButtons(buttonsPanel, buttons);
        Grid.SetRow(buttonsPanel, 2);
        root.Children.Add(buttonsPanel);

        Content = root;
    }

    private static string GlyphFor(MessageBoxImage icon) => icon switch
    {
        MessageBoxImage.Error => "\uE783",           // Error
        MessageBoxImage.Warning => "\uE7BA",         // Warning
        MessageBoxImage.Question => "\uE9CE",        // Help
        _ => "\uE946"                                // Info
    };

    private static string ColorKeyFor(MessageBoxImage icon) => icon switch
    {
        MessageBoxImage.Error => "Danger",
        MessageBoxImage.Warning => "StatusRecoverable",
        _ => "Accent"
    };

    private void BuildButtons(StackPanel panel, MessageBoxButton buttons)
    {
        var toolStyle = Application.Current?.TryFindResource("ToolButton") as Style;
        var primaryStyle = Application.Current?.TryFindResource("PrimaryButton") as Style;

        void Add(string key, MessageBoxResult result, bool isDefault, bool isCancel)
        {
            var button = new Button
            {
                Content = LocalizationManager.GetString(key),
                Width = 96,
                Height = 34,
                Margin = new Thickness(8, 0, 0, 0),
                IsDefault = isDefault,
                IsCancel = isCancel,
                Style = isDefault ? primaryStyle : toolStyle
            };
            button.Click += (_, _) => Accept(result);
            panel.Children.Add(button);
        }

        switch (buttons)
        {
            case MessageBoxButton.OK:
                Add("OkButton", MessageBoxResult.OK, isDefault: true, isCancel: true);
                break;
            case MessageBoxButton.OKCancel:
                Add("OkButton", MessageBoxResult.OK, isDefault: true, isCancel: false);
                Add("CancelButton", MessageBoxResult.Cancel, isDefault: false, isCancel: true);
                break;
            case MessageBoxButton.YesNo:
                Add("YesButton", MessageBoxResult.Yes, isDefault: true, isCancel: false);
                Add("NoButton", MessageBoxResult.No, isDefault: false, isCancel: true);
                break;
            case MessageBoxButton.YesNoCancel:
                Add("YesButton", MessageBoxResult.Yes, isDefault: true, isCancel: false);
                Add("NoButton", MessageBoxResult.No, isDefault: false, isCancel: false);
                Add("CancelButton", MessageBoxResult.Cancel, isDefault: false, isCancel: true);
                break;
        }
    }

    private void Accept(MessageBoxResult result)
    {
        // A double click before the dialog closes must not flip the result.
        if (_result != MessageBoxResult.None)
        {
            return;
        }

        _result = result;
        DialogResult = true;
    }

    /// <summary>Shows a themed modal dialog. Never throws out of construction.</summary>
    public static MessageBoxResult Show(
        Window? owner,
        string message,
        string title,
        MessageBoxButton buttons = MessageBoxButton.OK,
        MessageBoxImage icon = MessageBoxImage.None)
    {
        try
        {
            var dialog = new ThemedDialog(owner, title, message, buttons, icon);
            dialog.ShowDialog();
            return dialog._result;
        }
        catch
        {
            // The themed dialog must never be the reason a flow breaks; fall
            // back to the native message box.
            return MessageBox.Show(owner, message, title, buttons, icon);
        }
    }
}
