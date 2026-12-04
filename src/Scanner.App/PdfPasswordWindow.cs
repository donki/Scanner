using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SocScanner.App.Controls;
using SocScanner.App.Services;
using SocScanner.Localization;

namespace SocScanner.App;

/// <summary>Lo que se eligió al guardar un PDF: sin contraseña o con esta.</summary>
public sealed record PdfPasswordChoice(string? Password)
{
    public bool Protected => !string.IsNullOrEmpty(Password);
}

/// <summary>
/// Al guardar en PDF: ¿con contraseña? Se escribe dos veces (con el ojo para verla) y se avisa de
/// que no se puede recuperar. «Sin contraseña» guarda como siempre; cancelar no guarda nada.
/// </summary>
public sealed class PdfPasswordWindow : Window
{
    private readonly RevealPasswordBox _password = new();
    private readonly RevealPasswordBox _repeat = new();
    private readonly TextBlock _error;

    private PdfPasswordWindow(Window? owner)
    {
        if (owner is { IsVisible: true })
        {
            Owner = owner;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        else
        {
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
        Title = Loc.Get("PdfPasswordTitle");
        Width = 460;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = Owner is null;
        Background = (Brush)FindResource("PageBackground");
        SourceInitialized += (_, _) => ThemeManager.ApplyToWindow(this);

        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = Loc.Get("PdfPasswordText"), Style = (Style)FindResource("BodyText") });
        stack.Children.Add(new TextBlock { Text = Loc.Get("PdfPasswordLabel"), Style = (Style)FindResource("FieldLabel"), Margin = new Thickness(0, 14, 0, 4) });
        _password.Identify("PdfPasswordBox", Loc.Get("PdfPasswordLabel"));
        stack.Children.Add(_password);
        stack.Children.Add(new TextBlock { Text = Loc.Get("PdfPasswordRepeat"), Style = (Style)FindResource("FieldLabel"), Margin = new Thickness(0, 10, 0, 4) });
        _repeat.Identify("PdfPasswordRepeatBox", Loc.Get("PdfPasswordRepeat"));
        stack.Children.Add(_repeat);
        _error = new TextBlock { Style = (Style)FindResource("HintText"), Foreground = (Brush)FindResource("Danger"), Margin = new Thickness(0, 8, 0, 0), Visibility = Visibility.Collapsed };
        AutomationProperties.SetAutomationId(_error, "PdfPasswordError");
        stack.Children.Add(_error);
        stack.Children.Add(new TextBlock { Text = Loc.Get("PdfPasswordWarning"), Style = (Style)FindResource("HintText"), Margin = new Thickness(0, 10, 0, 0) });
        _password.PasswordChanged += (_, _) => _error.Visibility = Visibility.Collapsed;
        _repeat.PasswordChanged += (_, _) => _error.Visibility = Visibility.Collapsed;
        var card = new Border { Style = (Style)FindResource("Card"), Padding = new Thickness(18, 14, 18, 16), Child = stack };

        var cancel = new Button { Style = (Style)FindResource("GhostIconButton"), Content = "\uE711", ToolTip = Loc.Get("Cancel"), IsCancel = true };
        AutomationProperties.SetAutomationId(cancel, "CancelButton");
        AutomationProperties.SetName(cancel, Loc.Get("Cancel"));
        var none = TextButton("\uE785", Loc.Get("PdfNoPassword"), "NoPasswordButton", primary: false);
        none.Click += (_, _) => Finish(new PdfPasswordChoice(null));
        var protect = TextButton("\uE72E", Loc.Get("PdfProtect"), "ProtectButton", primary: true);
        protect.IsDefault = true;
        protect.Click += (_, _) => Protect();

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        buttons.Children.Add(cancel);
        buttons.Children.Add(none);
        buttons.Children.Add(protect);

        var root = new StackPanel { Margin = new Thickness(16) };
        root.Children.Add(card);
        root.Children.Add(buttons);
        Content = root;
        KeyDown += (_, e) => { if (e.Key == Key.Escape) DialogResult = false; };
        Loaded += (_, _) => _password.Focus();
    }

    /// <summary>Lo elegido; null si se cancela (entonces no se guarda).</summary>
    public PdfPasswordChoice? Choice { get; private set; }

    private Button TextButton(string glyph, string text, string id, bool primary)
    {
        var button = new Button
        {
            Style = (Style)FindResource("OutlineButton"),
            Margin = new Thickness(8, 0, 0, 0),
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children =
                {
                    new TextBlock { Text = glyph, FontFamily = (FontFamily)FindResource("IconFont"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) },
                    new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center },
                },
            },
        };
        if (primary)
        {
            button.SetResourceReference(BackgroundProperty, "Primary");
            button.SetResourceReference(ForegroundProperty, "OnPrimary");
            button.SetResourceReference(BorderBrushProperty, "Primary");
        }
        AutomationProperties.SetAutomationId(button, id);
        AutomationProperties.SetName(button, text);
        return button;
    }

    private void Protect()
    {
        var problem = Check(_password.Password, _repeat.Password);
        if (problem is not null)
        {
            _error.Text = Loc.Get(problem);
            _error.Visibility = Visibility.Visible;
            _password.Focus();
            return;
        }
        Finish(new PdfPasswordChoice(_password.Password));
    }

    /// <summary>La clave de <c>Loc</c> de lo que falla, o null si se puede proteger con ella.</summary>
    public static string? Check(string password, string repeat) =>
        password.Length == 0 ? "ErrPdfPasswordEmpty"
        : password != repeat ? "ErrPdfPasswordMismatch"
        : null;

    private void Finish(PdfPasswordChoice choice)
    {
        Choice = choice;
        DialogResult = true;
    }

    /// <summary>Pregunta y devuelve lo elegido, o null si se cancela.</summary>
    public static PdfPasswordChoice? Ask(Window? owner)
    {
        var window = new PdfPasswordWindow(owner);
        return Dialogs.ShowModal(window) == true ? window.Choice : null;
    }
}
