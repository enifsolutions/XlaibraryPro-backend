namespace XlibraryPro.Domain.Interfaces;

/// <summary>Who is making the request, so that writes can record it.</summary>
public interface ICurrentLibrarian
{
    long? Id { get; }
}
