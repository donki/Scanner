using System.Security.Cryptography;
using System.Text;

namespace SocScanner.Output;

/// <summary>
/// Cifrado estándar de PDF con contraseña: AES de 256 bits, revisión 6 (ISO 32000-2, la de PDF 2.0,
/// que abren todos los lectores actuales). Se pide la contraseña para abrir el documento; una vez
/// abierto, se puede imprimir y copiar (no se pone ninguna restricción). Todo con lo que trae .NET.
/// </summary>
public sealed class PdfEncryption
{
    /// <summary>Todos los permisos (bits 1 y 2 a cero, como pide la norma).</summary>
    public const int Permissions = -4;

    private readonly byte[] _fileKey;

    private PdfEncryption(byte[] fileKey, byte[] u, byte[] ue, byte[] o, byte[] oe, byte[] perms)
    {
        _fileKey = fileKey;
        U = u;
        UE = ue;
        O = o;
        OE = oe;
        Perms = perms;
    }

    public byte[] U { get; }
    public byte[] UE { get; }
    public byte[] O { get; }
    public byte[] OE { get; }
    public byte[] Perms { get; }

    /// <summary>La contraseña sirve para abrir y como contraseña de propietario.</summary>
    public static PdfEncryption Create(string password) => Create(password, RandomNumberGenerator.GetBytes);

    /// <summary>Con los bytes aleatorios a la vista, para el banco de pruebas.</summary>
    internal static PdfEncryption Create(string password, Func<int, byte[]> random)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        var pw = PasswordBytes(password);
        var fileKey = random(32);

        var (u, ue) = Entry(pw, [], fileKey, random);
        var (o, oe) = Entry(pw, u, fileKey, random);

        var perms = new byte[16];
        BitConverter.GetBytes(Permissions).CopyTo(perms, 0);   // little endian
        perms[4] = perms[5] = perms[6] = perms[7] = 0xFF;
        perms[8] = (byte)'T';                                   // los metadatos también van cifrados
        perms[9] = (byte)'a';
        perms[10] = (byte)'d';
        perms[11] = (byte)'b';
        random(4).CopyTo(perms, 12);
        using var aes = Aes.Create();
        aes.Key = fileKey;
        perms = aes.EncryptEcb(perms, PaddingMode.None);
        return new PdfEncryption(fileKey, u, ue, o, oe, perms);
    }

    /// <summary>
    /// La entrada /U (o /O, con <paramref name="userData"/> = /U) y su clave cifrada /UE (/OE):
    /// hash(contraseña, sal de validación) + las dos sales; la clave del fichero, cifrada con
    /// hash(contraseña, sal de clave).
    /// </summary>
    private static (byte[] Entry, byte[] EncryptedKey) Entry(byte[] pw, byte[] userData, byte[] fileKey, Func<int, byte[]> random)
    {
        var validationSalt = random(8);
        var keySalt = random(8);
        var entry = Hash(pw, validationSalt, userData).Concat(validationSalt).Concat(keySalt).ToArray();
        using var aes = Aes.Create();
        aes.Key = Hash(pw, keySalt, userData);
        var encryptedKey = aes.EncryptCbc(fileKey, new byte[16], PaddingMode.None);
        return (entry, encryptedKey);
    }

    /// <summary>El hash de la revisión 6 (algoritmo 2.B de ISO 32000-2).</summary>
    internal static byte[] Hash(byte[] password, byte[] salt, byte[] userData)
    {
        var k = SHA256.HashData([.. password, .. salt, .. userData]);
        using var aes = Aes.Create();
        for (var round = 0; ; round++)
        {
            byte[] block = [.. password, .. k, .. userData];
            var k1 = new byte[block.Length * 64];
            for (var i = 0; i < 64; i++)
                block.CopyTo(k1, i * block.Length);
            aes.Key = k[..16];
            var e = aes.EncryptCbc(k1, k[16..32], PaddingMode.None);
            var mod = 0;
            for (var i = 0; i < 16; i++)
                mod += e[i];
            k = (mod % 3) switch
            {
                0 => SHA256.HashData(e),
                1 => SHA384.HashData(e),
                _ => SHA512.HashData(e),
            };
            if (round >= 63 && e[^1] <= round - 31)
                return k[..32];
        }
    }

    /// <summary>La contraseña en UTF-8, como mucho 127 bytes (lo que dice la norma).</summary>
    internal static byte[] PasswordBytes(string password)
    {
        var bytes = Encoding.UTF8.GetBytes(password.Normalize(NormalizationForm.FormKC));
        return bytes.Length <= 127 ? bytes : bytes[..127];
    }

    /// <summary>Cifra una cadena o el contenido de un flujo: vector inicial aleatorio delante y AES-256-CBC.</summary>
    public byte[] Encrypt(byte[] data) => Encrypt(data, RandomNumberGenerator.GetBytes(16));

    internal byte[] Encrypt(byte[] data, byte[] iv)
    {
        using var aes = Aes.Create();
        aes.Key = _fileKey;
        return [.. iv, .. aes.EncryptCbc(data, iv, PaddingMode.PKCS7)];
    }

    /// <summary>El diccionario /Encrypt.</summary>
    public string Dictionary() =>
        "<< /Filter /Standard /V 5 /R 6 /Length 256 " +
        "/CF << /StdCF << /AuthEvent /DocOpen /CFM /AESV3 /Length 32 >> >> /StmF /StdCF /StrF /StdCF " +
        $"/O <{Hex(O)}> /U <{Hex(U)}> /OE <{Hex(OE)}> /UE <{Hex(UE)}> /P {Permissions} /Perms <{Hex(Perms)}> /EncryptMetadata true >>";

    public static string Hex(byte[] data) => Convert.ToHexString(data);
}
