using BaseProject.Identity.Application.DTOs;
using BaseProject.Identity.Domain.Entities;
using BaseProject.Identity.Domain.Repositories;
using BaseProject.SharedKernel.Interfaces;
using BaseProject.SharedKernel.Results;
using MediatR;

namespace BaseProject.Identity.Application.Commands.SyncUser;

public sealed class SyncUserCommandHandler(
    IApplicationUserRepository userRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<SyncUserCommand, Result<UserResponse>>
{
    public async Task<Result<UserResponse>> Handle(
        SyncUserCommand request, CancellationToken cancellationToken)
    {
        var existingUser = await userRepository.GetByKeycloakIdAsync(
            request.KeycloakId, cancellationToken);

        if (existingUser is not null)
        {
            existingUser.RecordLogin();
            userRepository.Update(existingUser);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success(MapToResponse(existingUser));
        }

        var newUser = ApplicationUser.CreateFromKeycloak(
            request.KeycloakId, request.DisplayName, request.Email);

        await userRepository.AddAsync(newUser, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(MapToResponse(newUser));
    }

    private static UserResponse MapToResponse(ApplicationUser user) =>
        new(user.Id, user.KeycloakId, user.DisplayName, user.Email,
            user.AvatarUrl, user.PhoneNumber, user.LastLoginAt);
}
