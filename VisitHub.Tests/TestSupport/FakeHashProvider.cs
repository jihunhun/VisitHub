using CryptoManager.Cryptography.Interfaces;

namespace VisitHub.Tests.TestSupport;

/// <summary>테스트용 해시: "H:" + 원문</summary>
public sealed class FakeHashProvider : IHashProvider
{
    public string ComputeHash(string input) => "H:" + input;

    public byte[] ComputeHash(byte[] input) => throw new NotSupportedException();

    public bool VerifyHash(string input, string hash) => hash == "H:" + input;
}
