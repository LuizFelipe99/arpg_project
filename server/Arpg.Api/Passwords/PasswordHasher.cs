using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;

namespace Arpg.Api.Passwords;

public sealed class PasswordHasher
{
    private const string Prefix = "argon2id";
    private const char Separator = '$';
    private const int MemoryKilobytes = 19456;
    private const int Iterations = 2;
    private const int Parallelism = 1;
    private const int SaltLength = 16;
    private const int HashLength = 32;

    private readonly SemaphoreSlim _availableCores = new(Environment.ProcessorCount);
    private readonly Lazy<Task<string>> _unknownAccountHash;

    public PasswordHasher()
    {
        _unknownAccountHash = new Lazy<Task<string>>(() => HashAsync(Guid.NewGuid().ToString()));
    }

    public async Task<string> HashAsync(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltLength);
        var cost = new HashCost(MemoryKilobytes, Iterations, Parallelism);
        var hash = await DeriveAsync(password, salt, cost);
        return string.Join(
            Separator,
            Prefix,
            cost.MemoryKilobytes,
            cost.Iterations,
            cost.Parallelism,
            Convert.ToBase64String(salt),
            Convert.ToBase64String(hash));
    }

    public async Task<bool> VerifyAsync(string password, string? storedHash)
    {
        var comparedHash = storedHash ?? await _unknownAccountHash.Value;
        var parts = comparedHash.Split(Separator);
        if (parts is not [Prefix, var memory, var iterations, var parallelism, var salt, var expectedHash])
        {
            return false;
        }

        var cost = new HashCost(int.Parse(memory), int.Parse(iterations), int.Parse(parallelism));
        var actualHash = await DeriveAsync(password, Convert.FromBase64String(salt), cost);
        var isMatching = CryptographicOperations.FixedTimeEquals(actualHash, Convert.FromBase64String(expectedHash));
        return isMatching && storedHash is not null;
    }

    private async Task<byte[]> DeriveAsync(string password, byte[] salt, HashCost cost)
    {
        await _availableCores.WaitAsync();
        try
        {
            return await ComputeAsync(password, salt, cost);
        }
        finally
        {
            _availableCores.Release();
        }
    }

    private static async Task<byte[]> ComputeAsync(string password, byte[] salt, HashCost cost)
    {
        using var argon = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            MemorySize = cost.MemoryKilobytes,
            Iterations = cost.Iterations,
            DegreeOfParallelism = cost.Parallelism
        };
        return await argon.GetBytesAsync(HashLength);
    }

    private readonly record struct HashCost(int MemoryKilobytes, int Iterations, int Parallelism);
}
