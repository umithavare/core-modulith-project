using BaseProject.Identity.Application.DTOs;
using BaseProject.Identity.Domain.Repositories;
using BaseProject.SharedKernel.Results;
using MediatR;

namespace BaseProject.Identity.Application.Queries.GetCurrentUser;

public sealed class GetCurrentUserQueryHandler(
    IApplicationUserRepository userRepository)
    : IRequestHandler<GetCurrentUserQuery, Result<UserResponse>>
{
    public async Task<Result<UserResponse>> Handle(
        GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByKeycloakIdAsync(
            request.KeycloakId, cancellationToken);

        if (user is null)
            return Result.Failure<UserResponse>(Error.NotFound);

        return Result.Success(new UserResponse(
            user.Id, user.KeycloakId, user.DisplayName, user.Email,
            user.AvatarUrl, user.PhoneNumber, user.LastLoginAt));
    }
}
