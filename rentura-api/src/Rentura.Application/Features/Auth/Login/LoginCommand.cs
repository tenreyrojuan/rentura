using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Auth.Common;

namespace Rentura.Application.Features.Auth.Login;

public sealed record LoginCommand(
    string? Email,
    string? Password,
    string? Role) : ICommand<AuthSessionResponse>;
