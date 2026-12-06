using FlaUI.Core.AutomationElements;
using FlaUI.Core.Tools;
using Microsoft.Win32;

namespace SocScanner.UITests;

/// <summary>
/// La letra grande de Windows al 150 % (General 6.5): la ventana crece, el panel de la izquierda (con
/// la serie, que es el más largo) se desplaza y los mandos de abajo se siguen viendo. Cambia la
/// escala de texto del usuario durante la prueba: se coge el cerrojo del escritorio y se devuelve
/// siempre como estaba.
/// </summary>
public sealed class TextScaleTests
{
    private const string LockFile = @"D:\dev\tmp\escritorio.lock";
    private const string Key = @"Software\Microsoft\Accessibility";

    [Fact]
    public void Al_150_nada_se_corta_y_el_panel_de_la_serie_se_desplaza()
    {
        using var desktop = TakeLock();
        using var key = Registry.CurrentUser.CreateSubKey(Key);
        var before = key.GetValue("TextScaleFactor");
        try
        {
            key.SetValue("TextScaleFactor", 150, RegistryValueKind.DWord);
            using var app = ScanApp.Launch();
            var main = app.Main;
            var area = System.Windows.Forms.Screen.FromHandle(main.Properties.NativeWindowHandle.Value).WorkingArea;
            // 1040×760 al 150 %, sin salirse del área de trabajo.
            Assert.True(main.BoundingRectangle.Width >= Math.Min(1500, area.Width - 10), $"la ventana no crece: {main.BoundingRectangle}");
            Assert.True(main.BoundingRectangle.Height <= area.Height + 16, $"la ventana se sale de la pantalla: {main.BoundingRectangle}");

            ScanApp.Select(app.ById(main, "BatchTile"));
            Retry.WhileFalse(() => app.ById(main, "BatchNextText").Name.Length > 0, ScanApp.Timeout, throwOnTimeout: true);
            app.Capture(main, "serie-150");

            // El panel de la izquierda se desplaza y llega hasta el final (lo próximo que se guardará).
            var scroller = Retry.WhileNull(() => main.FindAllDescendants(app.Cf.ByControlType(FlaUI.Core.Definitions.ControlType.Pane))
                .FirstOrDefault(p => p.Patterns.Scroll.IsSupported && p.Patterns.Scroll.Pattern.VerticallyScrollable.Value), ScanApp.Timeout).Result;
            Assert.NotNull(scroller);
            scroller!.Patterns.Scroll.Pattern.SetScrollPercent(-1, 100);
            var next = app.ById(main, "BatchNextText");
            Retry.WhileTrue(() => next.IsOffscreen, ScanApp.Timeout, throwOnTimeout: true, timeoutMessage: "el final del panel no se ve al desplazarlo");
            app.Capture(main, "serie-150-abajo");

            // Los mandos de abajo, enteros dentro de la ventana.
            foreach (var id in new[] { "ScanButton", "StatusText" })
            {
                var r = app.ById(main, id).BoundingRectangle;
                Assert.True(r.Bottom <= main.BoundingRectangle.Bottom && r.Top >= main.BoundingRectangle.Top, $"{id} se sale de la ventana: {r} en {main.BoundingRectangle}");
            }

            // Los diálogos también crecen.
            ScanApp.PressNoWait(app.Button(main, "QualityButton"));
            var quality = app.WaitModal();
            app.Capture(quality, "calidad-150");
            quality.Close();
            app.WaitNoModal();
            ScanApp.PressNoWait(app.Button(main, "AboutButton"));
            var about = app.WaitModal();
            app.Capture(about, "acerca-150");
            about.Close();
            app.WaitNoModal();
        }
        finally
        {
            if (before is null)
                key.DeleteValue("TextScaleFactor", throwOnMissingValue: false);
            else
                key.SetValue("TextScaleFactor", before, RegistryValueKind.DWord);
        }
    }

    private static IDisposable TakeLock()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(LockFile)!);
        var until = DateTime.UtcNow.AddMinutes(30);
        while (true)
        {
            try
            {
                var stream = new FileStream(LockFile, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
                stream.Write(System.Text.Encoding.UTF8.GetBytes($"Scanner.UITests {Environment.ProcessId} {DateTime.Now:s}"));
                stream.Flush();
                return new Releaser(stream);
            }
            catch (IOException) when (File.Exists(LockFile))
            {
                if (DateTime.UtcNow - File.GetLastWriteTimeUtc(LockFile) > TimeSpan.FromMinutes(40))
                {
                    try { File.Delete(LockFile); } catch (IOException) { }
                    continue;
                }
                if (DateTime.UtcNow > until)
                    throw new TimeoutException("El cerrojo del escritorio lo tiene otro");
                Thread.Sleep(TimeSpan.FromSeconds(30));
            }
        }
    }

    private sealed class Releaser(FileStream stream) : IDisposable
    {
        public void Dispose()
        {
            stream.Dispose();
            try { File.Delete(LockFile); } catch (IOException) { }
        }
    }
}
