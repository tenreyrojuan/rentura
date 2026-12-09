using System.Buffers.Text;
using System.Security.Cryptography;
using Rentura.Application.Abstractions;

namespace Rentura.Infrastructure.Security;

internal sealed class OpaqueRefreshTokenGenerator : IRefreshTokenGenerator
{
    private const int TokenByteLength = 64;

    public string Generate()
    {
        Span<byte> randomBytes = stackalloc byte[TokenByteLength];
        RandomNumberGenerator.Fill(randomBytes);
        return Base64Url.EncodeToString(randomBytes);
    }
}
