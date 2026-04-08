using BaseProject.Identity.Application.DTOs;
using BaseProject.SharedKernel.Results;
using MediatR;

namespace BaseProject.Identity.Application.Queries.GetCurrentUser;

public sealed record GetCurrentUserQuery(string KeycloakId) : IRequest<Result<UserResponse>>;
