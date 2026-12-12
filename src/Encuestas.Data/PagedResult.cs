namespace Encuestas.Data;

/// <summary>Una página de resultados junto con la información necesaria para paginar en la vista.</summary>
public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, long TotalCount)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}

/// <summary>Valores de paginación comunes a los listados.</summary>
public static class Paging
{
    public const int DefaultPageSize = 10;

    /// <summary>
    /// Corrige valores fuera de rango que lleguen desde la URL: antes de la primera página se
    /// muestra la primera y después de la última, la última.
    /// </summary>
    public static (int Page, int PageSize) Normalize(int page, int pageSize, long totalCount)
    {
        var size = pageSize < 1 ? DefaultPageSize : pageSize;
        var lastPage = Math.Max(1, (int)Math.Ceiling((double)totalCount / size));
        return (Math.Clamp(page, 1, lastPage), size);
    }
}
