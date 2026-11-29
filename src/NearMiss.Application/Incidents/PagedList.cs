namespace NearMiss.Application.Incidents;

public sealed record PagedList<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => throw new NotImplementedException();

    public bool HasPrevious => throw new NotImplementedException();

    public bool HasNext => throw new NotImplementedException();
}
