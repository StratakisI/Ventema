using System.Security.Cryptography;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Fields;

public record AddFieldStakeholderCommand(
    Guid FieldId,
    string? ExternalName,
    string? Email,
    FieldAccessRole AccessRole,
    StakeholderRelationship RelationshipType,
    decimal NetOilSharePercent,
    decimal ExpenseSharePercent) : IRequest<FieldStakeholderDto>;

public class AddFieldStakeholderCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<AddFieldStakeholderCommand, FieldStakeholderDto>
{
    public async Task<FieldStakeholderDto> Handle(
        AddFieldStakeholderCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (field, _) = await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext,
            request.FieldId,
            userId,
            FieldAccessRole.Owner,
            includeDetails: false,
            asTracking: true,
            cancellationToken);

        var normalizedEmail = string.IsNullOrWhiteSpace(request.Email)
            ? null
            : request.Email.Trim().ToLowerInvariant();

        UserProfile? matchedUser = null;
        if (normalizedEmail is not null)
        {
            matchedUser = await dbContext.UserProfiles
                .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

            if (matchedUser?.Id == field.OwnerId)
            {
                throw new ConflictException("The field owner already has full access to this field.");
            }

            var duplicate = field.Stakeholders.Any(s =>
                (matchedUser != null && s.UserId == matchedUser.Id) ||
                (s.ExternalEmail != null && s.ExternalEmail.ToLower() == normalizedEmail));

            if (duplicate)
            {
                throw new ConflictException("This collaborator is already added to the field.");
            }
        }

        ValidateTotalShares(field.Stakeholders, null, request.NetOilSharePercent, request.ExpenseSharePercent);

        var stakeholder = new FieldStakeholder
        {
            FieldId = field.Id,
            UserId = matchedUser?.Id,
            User = matchedUser,
            ExternalName = string.IsNullOrWhiteSpace(request.ExternalName)
                ? matchedUser?.DisplayName
                : request.ExternalName.Trim(),
            ExternalEmail = normalizedEmail,
            InvitationToken = matchedUser is null && normalizedEmail is not null
                ? Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24))
                : null,
            AccessRole = request.AccessRole,
            RelationshipType = request.RelationshipType,
            NetOilSharePercent = request.NetOilSharePercent,
            ExpenseSharePercent = request.ExpenseSharePercent
        };

        dbContext.FieldStakeholders.Add(stakeholder);
        await dbContext.SaveChangesAsync(cancellationToken);

        return FieldMapper.ToStakeholderDto(stakeholder);
    }

    internal static void ValidateTotalShares(
        IEnumerable<FieldStakeholder> existingStakeholders,
        Guid? excludeId,
        decimal newOilPercent,
        decimal newExpensePercent)
    {
        var others = existingStakeholders.Where(s => s.Id != excludeId).ToList();
        var totalOil = others.Sum(s => s.NetOilSharePercent) + newOilPercent;
        var totalExpense = others.Sum(s => s.ExpenseSharePercent) + newExpensePercent;

        if (totalOil > 100m)
        {
            throw new ValidationException("Total net oil share across stakeholders cannot exceed 100%.");
        }

        if (totalExpense > 100m)
        {
            throw new ValidationException("Total expense share across stakeholders cannot exceed 100%.");
        }
    }
}

public record UpdateFieldStakeholderCommand(
    Guid FieldId,
    Guid StakeholderId,
    string? ExternalName,
    FieldAccessRole AccessRole,
    StakeholderRelationship RelationshipType,
    decimal NetOilSharePercent,
    decimal ExpenseSharePercent) : IRequest<FieldStakeholderDto>;

public class UpdateFieldStakeholderCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<UpdateFieldStakeholderCommand, FieldStakeholderDto>
{
    public async Task<FieldStakeholderDto> Handle(
        UpdateFieldStakeholderCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (field, _) = await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext,
            request.FieldId,
            userId,
            FieldAccessRole.Owner,
            includeDetails: false,
            asTracking: true,
            cancellationToken);

        var stakeholder = field.Stakeholders.FirstOrDefault(s => s.Id == request.StakeholderId)
            ?? throw new NotFoundException("Stakeholder entry was not found on this field.");

        AddFieldStakeholderCommandHandler.ValidateTotalShares(
            field.Stakeholders,
            stakeholder.Id,
            request.NetOilSharePercent,
            request.ExpenseSharePercent);

        if (!string.IsNullOrWhiteSpace(request.ExternalName))
        {
            stakeholder.ExternalName = request.ExternalName.Trim();
        }

        stakeholder.AccessRole = request.AccessRole;
        stakeholder.RelationshipType = request.RelationshipType;
        stakeholder.NetOilSharePercent = request.NetOilSharePercent;
        stakeholder.ExpenseSharePercent = request.ExpenseSharePercent;

        await dbContext.SaveChangesAsync(cancellationToken);
        return FieldMapper.ToStakeholderDto(stakeholder);
    }
}

public record RemoveFieldStakeholderCommand(Guid FieldId, Guid StakeholderId) : IRequest;

public class RemoveFieldStakeholderCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<RemoveFieldStakeholderCommand>
{
    public async Task Handle(RemoveFieldStakeholderCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (field, _) = await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext,
            request.FieldId,
            userId,
            FieldAccessRole.Owner,
            includeDetails: false,
            asTracking: true,
            cancellationToken);

        var stakeholder = field.Stakeholders.FirstOrDefault(s => s.Id == request.StakeholderId)
            ?? throw new NotFoundException("Stakeholder entry was not found on this field.");

        dbContext.FieldStakeholders.Remove(stakeholder);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

public record AcceptFieldInvitationCommand(string InvitationToken) : IRequest<FieldDetailDto>;

public class AcceptFieldInvitationCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<AcceptFieldInvitationCommand, FieldDetailDto>
{
    public async Task<FieldDetailDto> Handle(
        AcceptFieldInvitationCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var stakeholder = await dbContext.FieldStakeholders
            .FirstOrDefaultAsync(
                s => s.InvitationToken == request.InvitationToken && s.UserId == null,
                cancellationToken)
            ?? throw new NotFoundException("Invitation token is invalid or has already been claimed.");

        var field = await dbContext.Fields
            .Include(f => f.Owner)
            .Include(f => f.TreeGroups)
            .Include(f => f.Stakeholders)
                .ThenInclude(s => s.User)
            .FirstOrDefaultAsync(f => f.Id == stakeholder.FieldId, cancellationToken)
            ?? throw new NotFoundException("Field was not found.");

        if (field.OwnerId == userId)
        {
            throw new ConflictException("You are already the owner of this field.");
        }

        stakeholder.UserId = userId;
        stakeholder.InvitationToken = null;
        await dbContext.SaveChangesAsync(cancellationToken);

        var role = FieldAccessEvaluator.ResolveUserRole(field, userId) ?? stakeholder.AccessRole;
        return FieldMapper.ToDetailDto(field, role);
    }
}
