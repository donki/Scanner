using System.Diagnostics;
using System.Windows;
using System.Windows.Media.Imaging;
using SocScanner.App.Services;
using SocScanner.Localization;
using SocScanner.Settings;

namespace SocScanner.App;

/// <summary>«Acerca de»: versión, novedades, contacto, idioma, privacidad, licencia y aviso legal.</summary>
public partial class AboutWindow : Window
{
    private const string ContactAddress = "https://github.com/donki/Scanner/issues";

    public AboutWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => ThemeManager.ApplyToWindow(this);
        LogoImage.Source = new BitmapImage(new Uri("pack://application:,,,/sOCScanner;component/Assets/logo.png"));
        VersionLabel.Text = "v" + WhatsNew.CurrentVersion();
    }

    private void OnContactClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Dialogs.Start(new ProcessStartInfo(ContactAddress) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            AppLog.Write($"contacto: {ex}");
            PromptWindow.Alert(this, Loc.Get("Contact"), ContactAddress);
        }
    }

    private void OnNewsClick(object sender, RoutedEventArgs e) => Dialogs.ShowModal(new WhatsNewWindow { Owner = this });

    /// <summary>Los textos del XAML se fijan al construir: esta ventana se cierra y se vuelve a abrir ya traducida.</summary>
    private void Use(string language)
    {
        if (Loc.Language == language)
            return;
        Close();
        // Cuando esta ventana ya se ha ido: cambiar el idioma rehace la principal (su dueña).
        Application.Current.Dispatcher.BeginInvoke(() =>
        {
            Loc.Use(language);
            Dialogs.ShowModal(new AboutWindow { Owner = App.MainView });
        });
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
