using System.Text;

namespace ProjekatZastita.Services.Crypto;

public sealed class PcbcModeCipher : ICipher
{
    private readonly ICipher _baseCipher;
    private readonly byte[] _iv;

    private byte[] _prevPlain = null!;
    private byte[] _prevCipher = null!;

    public PcbcModeCipher(ICipher baseCipher, string sharedKey)
    {
        _baseCipher = baseCipher;

        if (string.IsNullOrWhiteSpace(sharedKey))
            throw new InvalidOperationException("Key (phrase) is required.");

        var iv = Encoding.UTF8.GetBytes(sharedKey);
        if (iv.Length < 16)
        {
            var padded = new byte[16];
            Array.Copy(iv, padded, iv.Length);
            iv = padded;
        }
        else if (iv.Length > 16)
        {
            var trimmed = new byte[16];
            Array.Copy(iv, trimmed, 16);
            iv = trimmed;
        }

        _iv = iv;
        

        ResetState();
    }

    public void ResetState()
    {
        _prevPlain = new byte[16];
        _prevCipher = (byte[])_iv.Clone();
    }

    public byte[] EncryptBlock(byte[] block)
    {
        if (block.Length != 16) throw new ArgumentException("PCBC works with 16-byte blocks", nameof(block));

        var xored = Xor(block, _prevPlain, _prevCipher);
        var encrypted = _baseCipher.EncryptBlock(xored);

        _prevPlain = (byte[])block.Clone();
        _prevCipher = encrypted;

        return encrypted;
    }

    public byte[] DecryptBlock(byte[] block)
    {
        if (block.Length != 16) throw new ArgumentException("PCBC works with 16-byte blocks", nameof(block));

        var decrypted = _baseCipher.DecryptBlock(block);
        var plain = Xor(decrypted, _prevPlain, _prevCipher);

        _prevPlain = plain;
        _prevCipher = (byte[])block.Clone();

        return plain;
    }

    private static byte[] Xor(byte[] a, byte[] b, byte[] c)
    {
        var result = new byte[16];
        for (var i = 0; i < 16; i++)
            result[i] = (byte)(a[i] ^ b[i] ^ c[i]);
        return result;
    }
}
