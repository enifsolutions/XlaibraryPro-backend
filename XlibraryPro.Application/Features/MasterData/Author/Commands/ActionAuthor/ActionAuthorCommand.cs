using MediatR;

namespace XlibraryPro.Application.Features.MasterData.Author.Commands.ActionAuthor;

public record ActionAuthorCommand(
    long      Id,
    string    VAction,
    string    FirstName,
    string?   MiddleName,
    string    LastName,
    DateOnly? BirthDate,
    DateOnly? DeathDate,
    string?   Notes
) : IRequest<int>;
