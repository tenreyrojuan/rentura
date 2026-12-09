using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Auth.Common;

namespace Rentura.Application.Features.Auth.RefreshSession;

public sealed record RefreshSessionCommand(string? RefreshToken) : ICommand<AuthSessionResponse>;
