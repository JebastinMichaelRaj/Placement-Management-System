namespace PlacementManagement.Data;

public static class DbExtensions
{
    /// <summary>
    /// Runs a COUNT(*) and a paged SELECT (OFFSET/FETCH) over the same FROM/WHERE clause in a single round trip.
    /// <paramref name="fromWhere"/> must start with FROM and contain only parameterised predicates.
    /// </summary>
    public static async Task<PagedResult<T>> QueryPagedAsync<T>(
        this SqlConnection connection, string selectList, string fromWhere, string orderBy,
        DynamicParameters parameters, int page, int pageSize)
    {
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var sql = $"SELECT COUNT(*) {fromWhere}; " +
                  $"SELECT {selectList} {fromWhere} ORDER BY {orderBy} OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

        using var multi = await connection.QueryMultipleAsync(sql, parameters);
        var total = await multi.ReadSingleAsync<int>();
        var items = (await multi.ReadAsync<T>()).ToList();
        return new PagedResult<T> { Items = items, Page = page, PageSize = pageSize, TotalCount = total };
    }

    public static string LikeParam(string input) => "%" + input.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
}
