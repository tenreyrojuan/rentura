using Rentura.Application.Abstractions.Messaging;
using Rentura.Application.Features.Auth.Common;

namespace Rentura.Application.Features.Auth.Logout;

public sealed record LogoutCommand(string? RefreshToken) : ICommand<LogoutResponse>;
