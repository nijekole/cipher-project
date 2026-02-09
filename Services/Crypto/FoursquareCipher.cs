using System.Text;

namespace ProjekatZastita.Services.Crypto;

public sealed class FoursquareCipher : ICipher
{
    private readonly byte[,] _matrix1;
    private readonly byte[,] _matrix2;

    public FoursquareCipher(string sharedKey)
    {
        if (string.IsNullOrWhiteSpace(sharedKey))
            throw new InvalidOperationException("Key (phrase) is required.");

        _matrix1 = GenerateMatrix(sharedKey);
        _matrix2 = GenerateMatrix(new string(sharedKey.ToCharArray().Reverse().ToArray()));
    }

    private static byte[,] GenerateMatrix(string key)
    {
        var matrix = new byte[16, 16];
        var used = new HashSet<byte>();
        var row = 0;
        var col = 0;

        var keyBytes = Encoding.UTF8.GetBytes(key);
        foreach (var b in keyBytes)
        {
            if (used.Add(b))
            {
                matrix[row, col++] = b;
                if (col == 16)
                {
                    col = 0;
                    row++;
                    if (row == 16) break;
                }
            }
        }

        for (var val = 0; val < 256 && row < 16; val++)
        {
            var b = (byte)val;
            if (used.Add(b))
            {
                matrix[row, col++] = b;
                if (col == 16)
                {
                    col = 0;
                    row++;
                    if (row == 16) break;
                }
            }
        }

        return matrix;
    }

    private static (int row, int col) FindPosition(byte[,] matrix, byte value)
    {
        for (var i = 0; i < 16; i++)
        {
            for (var j = 0; j < 16; j++)
            {
                if (matrix[i, j] == value)
                    return (i, j);
            }
        }
        return (0, 0);
    }

    public byte[] EncryptBlock(byte[] block)
    {
        if (block.Length != 16)
            throw new ArgumentException("Block must be 16 bytes", nameof(block));

        var result = new byte[16];

        for (var i = 0; i < 16; i += 2)
        {
            var b1 = block[i];
            var b2 = block[i + 1];

            var pos1 = FindPosition(_matrix1, b1);
            var pos2 = FindPosition(_matrix2, b2);

            result[i] = _matrix1[pos1.row, pos2.col];
            result[i + 1] = _matrix2[pos2.row, pos1.col];
        }

        return result;
    }

    public byte[] DecryptBlock(byte[] block)
    {
        return EncryptBlock(block);
    }
}
