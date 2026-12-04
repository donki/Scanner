using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using SocScanner.Output;
using SocScanner.Scanning;
using SocScanner.Session;
using SocScanner.Settings;

namespace SocScanner.Tests;

/// <summary>El PDF con contraseña: AES-256 revisión 6, comprobado contra la norma y contra un lector.</summary>
[Collection("Estado global")]
public sealed class PdfEncryptionTests
{
    [Fact]
    public void Hash_de_la_revision_6_coincide_con_el_de_un_lector_de_PDF()
    {
        // Valores sacados de pypdf (AlgV5.calculate_hash) con la misma contraseña, sal y datos.
        var salt = Enumerable.Range(1, 8).Select(i => (byte)i).ToArray();
        var pw = Encoding.UTF8.GetBytes("secreto");
        Assert.Equal("1997871b478e495985affcb3397ee9390c86b9060918a80064057799191ef8ee",
            Convert.ToHexStringLower(PdfEncryption.Hash(pw, salt, [])));
        Assert.Equal("e76c12bd2b3671b0d1d1d496dc9178416bc8c763d9f5d5217901d2b1ecd13cf9",
            Convert.ToHexStringLower(PdfEncryption.Hash(pw, salt, Enumerable.Range(0, 48).Select(i => (byte)i).ToArray())));
    }

    [Fact]
    public void La_contrasena_buena_abre_y_saca_la_clave_y_la_mala_no()
    {
        var crypt = PdfEncryption.Create("contraseña€");
        var pw = PdfEncryption.PasswordBytes("contraseña€");

        // Contraseña de usuario: hash(contraseña, sal de validación) = los 32 primeros bytes de /U.
        Assert.Equal(48, crypt.U.Length);
        Assert.Equal(crypt.U[..32], PdfEncryption.Hash(pw, crypt.U[32..40], []));
        Assert.NotEqual(crypt.U[..32], PdfEncryption.Hash(PdfEncryption.PasswordBytes("otra"), crypt.U[32..40], []));
        // Y la de propietario (la misma), con /U de datos.
        Assert.Equal(crypt.O[..32], PdfEncryption.Hash(pw, crypt.O[32..40], crypt.U));

        // /UE y /OE dan la misma clave del fichero, y con ella /Perms dice «adb» y los permisos.
        var fileKey = FileKey(crypt, "contraseña€");
        using var aes = Aes.Create();
        aes.Key = PdfEncryption.Hash(pw, crypt.O[40..48], crypt.U);
        Assert.Equal(fileKey, aes.DecryptCbc(crypt.OE, new byte[16], PaddingMode.None));
        aes.Key = fileKey;
        var perms = aes.DecryptEcb(crypt.Perms, PaddingMode.None);
        Assert.Equal(PdfEncryption.Permissions, BitConverter.ToInt32(perms, 0));
        Assert.Equal("Tadb", Encoding.ASCII.GetString(perms, 8, 4));

        // Lo cifrado lleva su vector delante y se descifra con la clave del fichero.
        var sealedText = crypt.Encrypt(Encoding.ASCII.GetBytes("hola"));
        Assert.Equal("hola", Encoding.ASCII.GetString(aes.DecryptCbc(sealedText[16..], sealedText[..16], PaddingMode.PKCS7)));
        Assert.NotEqual(sealedText, crypt.Encrypt(Encoding.ASCII.GetBytes("hola")));   // vector nuevo cada vez
        Assert.Throws<ArgumentException>(() => PdfEncryption.Create(""));
    }

    [Fact]
    public void La_contrasena_va_en_UTF8_normalizada_y_como_mucho_127_bytes()
    {
        Assert.Equal(Encoding.UTF8.GetBytes("ñ"), PdfEncryption.PasswordBytes("ñ"));   // n + tilde = ñ
        Assert.Equal(127, PdfEncryption.PasswordBytes(new string('a', 200)).Length);
        Assert.Equal(5, PdfEncryption.PasswordBytes("clave").Length);
    }

    [Fact]
    public void Pdf_con_contrasena_no_deja_nada_a_la_vista_y_la_tabla_sigue_bien()
    {
        var pages = new[] { Images.Page(ColorMode.Color), Images.Page(ColorMode.BlackWhite) };
        using var ms = new MemoryStream();
        PdfWriter.Write(ms, pages, 80, new DateTime(2026, 12, 4), "secreto");
        var text = Encoding.Latin1.GetString(ms.ToArray());

        Assert.StartsWith("%PDF-1.7", text);
        Assert.Contains("/Extensions << /ADBE << /BaseVersion /1.7 /ExtensionLevel 8 >> >>", text);
        Assert.Contains("/Filter /Standard /V 5 /R 6 /Length 256", text);
        Assert.Contains("/CFM /AESV3", text);
        Assert.Matches(@"/Encrypt 10 0 R /ID \[<[0-9A-F]{32}> <[0-9A-F]{32}>\]", text);
        Assert.DoesNotContain("sOC Scanner", text);   // la información, cifrada
        Assert.DoesNotContain("/Im0 Do", text);       // el contenido de las páginas, cifrado
        Assert.DoesNotContain("D:2026", text);

        var startxref = int.Parse(Regex.Match(text, @"startxref\n(\d+)").Groups[1].Value);
        var entries = Regex.Matches(text[startxref..], @"(\d{10}) 00000 n");
        Assert.Equal(10, entries.Count);   // catálogo, páginas, info, 3 por hoja y /Encrypt
        for (var i = 0; i < entries.Count; i++)
            Assert.StartsWith($"{i + 1} 0 obj", text[int.Parse(entries[i].Groups[1].Value)..]);

        // El contenido de la primera página se descifra con la contraseña y es el de siempre.
        var crypt = Regex.Match(text, @"/O <(?<o>[0-9A-F]+)> /U <(?<u>[0-9A-F]+)> /OE <[0-9A-F]+> /UE <(?<ue>[0-9A-F]+)>");
        var u = Convert.FromHexString(crypt.Groups["u"].Value);
        using var aes = Aes.Create();
        aes.Key = PdfEncryption.Hash(PdfEncryption.PasswordBytes("secreto"), u[40..48], []);
        aes.Key = aes.DecryptCbc(Convert.FromHexString(crypt.Groups["ue"].Value), new byte[16], PaddingMode.None);
        var content = Regex.Match(text, @"5 0 obj\n<< /Length (\d+) >>\nstream\n");
        var data = Encoding.Latin1.GetBytes(text.Substring(content.Index + content.Length, int.Parse(content.Groups[1].Value)));
        Assert.StartsWith("q ", Encoding.ASCII.GetString(aes.DecryptCbc(data[16..], data[..16], PaddingMode.PKCS7)));
    }

    [Fact]
    public void Sin_contrasena_el_PDF_queda_como_siempre()
    {
        using var ms = new MemoryStream();
        PdfWriter.Write(ms, [Images.Page()], 80, null, password: "");
        var text = Encoding.Latin1.GetString(ms.ToArray());
        Assert.StartsWith("%PDF-1.4", text);
        Assert.DoesNotContain("/Encrypt", text);
        Assert.Contains("/Producer (sOC Scanner)", text);
    }

    [Fact]
    public async Task Guardar_el_documento_con_contrasena_lo_cifra_y_en_otros_formatos_no_cuenta()
    {
        using var tmp = new TempFolder();
        var flow = new ScanWorkflow(() => new ScannerSettings());
        flow.Document.Add([Images.Page()]);
        var saved = await flow.SaveDocumentAsync(tmp.File("doc.pdf"), OutputFormat.Pdf, 80, "secreto");
        Assert.Contains("/Encrypt", Encoding.Latin1.GetString(File.ReadAllBytes(saved[0])));

        var png = ImageSaver.Save([Images.Page()], OutputFormat.Png, tmp.File("hoja.png"), 80, "secreto");
        Assert.Equal(1, Images.FrameCount(png[0]));
    }

    private static byte[] FileKey(PdfEncryption crypt, string password)
    {
        using var aes = Aes.Create();
        aes.Key = PdfEncryption.Hash(PdfEncryption.PasswordBytes(password), crypt.U[40..48], []);
        return aes.DecryptCbc(crypt.UE, new byte[16], PaddingMode.None);
    }
}
