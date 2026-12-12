using Encuestas.Data;

namespace Encuestas.Tests;

public class PagedResultTests
{
    private static PagedResult<int> Create(int page, int pageSize, long totalCount) =>
        new(Array.Empty<int>(), page, pageSize, totalCount);

    [Fact]
    public void TotalPages_redondea_hacia_arriba()
    {
        Assert.Equal(3, Create(page: 1, pageSize: 10, totalCount: 21).TotalPages);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void PageSize_no_positivo_devuelve_cero_paginas_sin_dividir_entre_cero(int pageSize)
    {
        Assert.Equal(0, Create(page: 1, pageSize: pageSize, totalCount: 21).TotalPages);
    }

    [Theory]
    [InlineData(1, false, true)]
    [InlineData(2, true, true)]
    [InlineData(3, true, false)]
    public void HasPrevious_y_HasNext_segun_la_pagina(int page, bool hasPrevious, bool hasNext)
    {
        var result = Create(page, pageSize: 10, totalCount: 30);

        Assert.Equal(hasPrevious, result.HasPrevious);
        Assert.Equal(hasNext, result.HasNext);
    }

    [Fact]
    public void Resultado_vacio_no_tiene_paginas_ni_navegacion()
    {
        var result = Create(page: 1, pageSize: 10, totalCount: 0);

        Assert.Equal(0, result.TotalPages);
        Assert.False(result.HasPrevious);
        Assert.False(result.HasNext);
    }

    [Theory]
    [InlineData(-5, 1)]
    [InlineData(2, 2)]
    [InlineData(4, 3)]
    [InlineData(int.MaxValue, 3)]
    public void Normalize_lleva_la_pagina_al_rango_existente(int page, int expected)
    {
        Assert.Equal((expected, 10), Paging.Normalize(page, pageSize: 10, totalCount: 21));
    }

    [Fact]
    public void Normalize_sin_resultados_devuelve_la_primera_pagina()
    {
        Assert.Equal((1, Paging.DefaultPageSize), Paging.Normalize(page: 7, pageSize: 0, totalCount: 0));
    }

    [Fact]
    public void El_resumen_calcula_el_total_y_la_media()
    {
        var summary = new AnswerSummary(new Dictionary<int, long> { [5] = 2, [2] = 1 });

        Assert.Equal(3, summary.TotalCount);
        Assert.Equal(4, summary.Average);
        Assert.Equal(0, summary.CountFor(3));
        Assert.Equal(0, new AnswerSummary(new Dictionary<int, long>()).Average);
    }
}
