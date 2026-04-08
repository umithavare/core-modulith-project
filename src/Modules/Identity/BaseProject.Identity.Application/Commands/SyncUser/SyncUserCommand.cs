using BaseProject.Identity.Application.DTOs;
using BaseProject.SharedKernel.Results;
using MediatR;

namespace BaseProject.Identity.Application.Commands.SyncUser;

public sealed record SyncUserCommand(
    string KeycloakId,
    string DisplayName,
    string Email) : IRequest<Result<UserResponse>>;
