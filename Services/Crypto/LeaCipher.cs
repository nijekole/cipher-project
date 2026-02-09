using System.Text;

namespace ProjekatZastita.Services.Crypto;

public sealed class LeaCipher : ICipher
{
    private const int Rounds = 24;
    private readonly uint[] _roundKeys = new uint[144];

    private static readonly uint[] Delta =
    [
        0xc3efe9db, 0x44626b02, 0x79e27c8a, 0x78df30ec,
        0x715ea49e, 0xc785da0a, 0xe04ef22a, 0xe5c40957
    ];

    private static uint ROL(uint value, int count) => (value << count) | (value >> (32 - count));
    private static uint ROR(uint value, int count) => (value >> count) | (value << (32 - count));

    public LeaCipher(string sharedKey)
    {
        if (string.IsNullOrWhiteSpace(sharedKey))
            throw new InvalidOperationException("Key (phrase) is required.");

        var keyBytes = new byte[16];
        var utf8Bytes = Encoding.UTF8.GetBytes(sharedKey);
        for (var i = 0; i < 16 && i < utf8Bytes.Length; i++)
            keyBytes[i] = utf8Bytes[i];

        KeySchedule(keyBytes);
    }

    private void KeySchedule(byte[] key)
    {
        if (key.Length != 16) throw new ArgumentException("Key must be 128 bits (16 bytes).", nameof(key));

        var t = new uint[4];
        for (var i = 0; i < 4; i++)
            t[i] = BitConverter.ToUInt32(key, i * 4);

        for (var i = 0; i < Rounds; i++)
        {
            t[0] = ROL(t[0] + ROL(Delta[i % 4], i), 1);
            t[1] = ROL(t[1] + ROL(Delta[i % 4], i + 1), 3);
            t[2] = ROL(t[2] + ROL(Delta[i % 4], i + 2), 6);
            t[3] = ROL(t[3] + ROL(Delta[i % 4], i + 3), 11);

            _roundKeys[i * 6 + 0] = t[0];
            _roundKeys[i * 6 + 1] = t[1];
            _roundKeys[i * 6 + 2] = t[2];
            _roundKeys[i * 6 + 3] = t[1];
            _roundKeys[i * 6 + 4] = t[3];
            _roundKeys[i * 6 + 5] = t[1];
        }
    }

    public byte[] EncryptBlock(byte[] block)
    {
        if (block.Length != 16) throw new ArgumentException("Block must be 16 bytes", nameof(block));

        var x = new uint[4];
        for (var i = 0; i < 4; i++)
            x[i] = BitConverter.ToUInt32(block, i * 4);

        for (var i = 0; i < Rounds; i++)
        {
            var rk0 = _roundKeys[i * 6 + 0];
            var rk1 = _roundKeys[i * 6 + 1];
            var rk2 = _roundKeys[i * 6 + 2];
            var rk3 = _roundKeys[i * 6 + 3];
            var rk4 = _roundKeys[i * 6 + 4];
            var rk5 = _roundKeys[i * 6 + 5];

            var nextX0 = ROL((x[0] ^ rk0) + (x[1] ^ rk1), 9);
            var nextX1 = ROR((x[1] ^ rk2) + (x[2] ^ rk3), 5);
            var nextX2 = ROR((x[2] ^ rk4) + (x[3] ^ rk5), 3);
            var nextX3 = x[0];

            x[0] = nextX0;
            x[1] = nextX1;
            x[2] = nextX2;
            x[3] = nextX3;
        }

        var result = new byte[16];
        for (var i = 0; i < 4; i++)
            Array.Copy(BitConverter.GetBytes(x[i]), 0, result, i * 4, 4);

        return result;
    }

    public byte[] DecryptBlock(byte[] block)
    {
        if (block.Length != 16) throw new ArgumentException("Block must be 16 bytes", nameof(block));

        var x = new uint[4];
        for (var i = 0; i < 4; i++)
            x[i] = BitConverter.ToUInt32(block, i * 4);

        for (var i = Rounds - 1; i >= 0; i--)
        {
            var rk0 = _roundKeys[i * 6 + 0];
            var rk1 = _roundKeys[i * 6 + 1];
            var rk2 = _roundKeys[i * 6 + 2];
            var rk3 = _roundKeys[i * 6 + 3];
            var rk4 = _roundKeys[i * 6 + 4];
            var rk5 = _roundKeys[i * 6 + 5];

            var x0 = x[3];
            var x1 = (ROR(x[0], 9) - (x0 ^ rk0)) ^ rk1;
            var x2 = (ROL(x[1], 5) - (x1 ^ rk2)) ^ rk3;
            var x3 = (ROL(x[2], 3) - (x2 ^ rk4)) ^ rk5;

            x[0] = x0;
            x[1] = x1;
            x[2] = x2;
            x[3] = x3;
        }

        var result = new byte[16];
        for (var i = 0; i < 4; i++)
            Array.Copy(BitConverter.GetBytes(x[i]), 0, result, i * 4, 4);

        return result;
    }
}
