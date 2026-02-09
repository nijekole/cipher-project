namespace ProjekatZastita.Services.Crypto;

public interface ICipher
{
    byte[] EncryptBlock(byte[] block);
    byte[] DecryptBlock(byte[] block);
}
