using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using SocScanner.App;
using SocScanner.App.Services;

namespace SocScanner.Tests;

/// <summary>Letra grande de Windows (General 6.5): WPF no la sigue sola y la aplicación amplía cada ventana.</summary>
[Collection("Estado global")]
public sealed class TextScaleTests : IDisposable
{
    private static readonly Rect Screen = new(0, 0, 1920, 1040);

    public TextScaleTests() => Ui.Reset();

    public void Dispose() => Ui.Run(() => TextScale.Use(1));

    [Fact]
    public void El_factor_sale_del_porcentaje_de_Windows()
    {
        Assert.Equal(1, TextScale.FromPercent(null));
        Assert.Equal(1, TextScale.FromPercent(100));
        Assert.Equal(1, TextScale.FromPercent("150"));
        Assert.Equal(1.5, TextScale.FromPercent(150));
        Assert.Equal(2.25, TextScale.FromPercent(300));
        Assert.InRange(TextScale.Read(), 1, 2.25);
    }

    [Fact]
    public void La_ventana_y_su_contenido_crecen_lo_mismo_sin_salirse_de_la_pantalla()
    {
        Ui.Run(() =>
        {
            var w = new Window { Width = 400, Height = 300, MinWidth = 200, MinHeight = 100, Content = new Grid(), WindowStartupLocation = WindowStartupLocation.CenterScreen };
            TextScale.Apply(w, 1.5, Screen);
            Assert.Equal(1.5, Assert.IsType<ScaleTransform>(((Grid)w.Content).LayoutTransform).ScaleX);
            Assert.Equal((600, 450, 300, 150), (w.Width, w.Height, w.MinWidth, w.MinHeight));
            Assert.Equal((660, 295), (w.Left, w.Top));
            TextScale.Apply(w, 1.5, Screen);   // una sola vez
            Assert.Equal(600, w.Width);

            // La principal (1040×760) al 150 %: cabe a lo ancho y se queda en el alto de la pantalla.
            var big = new Window { Width = 1040, Height = 760, MinHeight = 580, Content = new Grid(), Left = 50, Top = 50 };
            TextScale.Apply(big, 1.5, Screen);
            Assert.Equal((1560, 1040, 0), (big.Width, big.Height, big.Top));
            Assert.Equal(870, big.MinHeight);

            var owner = new Window { Left = 100, Top = 100, Width = 800, Height = 600 };
            new WindowInteropHelper(owner).EnsureHandle();
            var prompt = new Window { Owner = owner, Width = 300, SizeToContent = SizeToContent.Height, Content = new Grid(), WindowStartupLocation = WindowStartupLocation.CenterOwner };
            TextScale.Apply(prompt, 2, Screen);
            Assert.Equal(600, prompt.Width);
            Assert.True(double.IsNaN(prompt.Height));

            var maximized = new Window { Width = 400, Height = 300, Content = new Grid(), WindowState = WindowState.Maximized };
            TextScale.Apply(maximized, 1.5, Screen);
            Assert.Equal(600, maximized.Width);

            var empty = new Window { Width = 400 };
            TextScale.Apply(empty, 1.5, Screen);   // sin contenido que ampliar: nada
            Assert.Equal(400, empty.Width);
            owner.Close();
        });
    }

    [Fact]
    public void Al_cargarse_una_ventana_se_amplia_solo_con_letra_grande()
    {
        Ui.Run(() =>
        {
            var w = new Window { Width = 400, Height = 300, Content = new Grid() };
            TextScale.Use(1);
            TextScale.OnLoaded(w, null);
            Assert.Equal(400, w.Width);
            TextScale.Use(1.25);
            TextScale.OnLoaded(new Grid(), null);
            TextScale.OnLoaded(w, null);
            Assert.Equal(500, Math.Round(w.Width));
            Assert.Equal(1.25, ((ScaleTransform)Application.Current.Resources["TextScaleTransform"]).ScaleX);
        });
    }

    [Fact]
    public void La_ventana_principal_con_letra_grande_desplaza_el_panel_de_la_serie()
    {
        Ui.Run(() =>
        {
            var w = Ui.Show(new MainWindow());
            TextScale.Apply(w, 1.5, Screen);
            w.Height = 700;   // menos alto que lo que pide el panel de la izquierda al 150 %
            Ui.Find<RadioButton>(w, "BatchTile").IsChecked = true;
            w.UpdateLayout();
            var scroller = FirstScroller(w)!;
            Assert.True(scroller.ScrollableHeight > 0, "el panel de la izquierda no se desplaza");
            scroller.ScrollToEnd();
            w.UpdateLayout();
            Assert.Equal(scroller.ScrollableHeight, scroller.VerticalOffset);
            w.Close();
        });
    }

    [Fact]
    public void El_tamano_se_guarda_sin_la_letra_grande_para_no_crecer_en_cada_arranque()
    {
        Ui.Run(() =>
        {
            TextScale.Use(1.5);
            var w = Ui.Show(new MainWindow());
            w.Width = 1560;
            w.Height = 1035;
            w.Close();
            Assert.Equal((1040, 690), (SocScanner.App.App.Settings.WindowWidth, SocScanner.App.App.Settings.WindowHeight));
        });
    }

    private static ScrollViewer? FirstScroller(DependencyObject root)
    {
        if (root is ScrollViewer s)
            return s;
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
            if (FirstScroller(child) is { } found)
                return found;
        return null;
    }
}
