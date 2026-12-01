using AI.MIS.Application.Copilot.Interface;
using AI.MIS.Domain.Entities;
using AI.MIS.Infrastructure.Database;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace AI.MIS.Infrastructure.Repositories;

public sealed class SqlShaktiSectorRepository(IOptions<DatabaseOptions> options) : IShaktiSectorRepository
{
    public async Task<IList<ShaktiSector>> GetActiveLoanPurposeSectorsAsync()
    {
        var connectionString = options.Value.MISDbConnection;
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("The MIS report database is not configured.");

        const string query = @" SELECT * FROM [ERP_MIS].[dbo].[ShaktiSector]
            WHERE ProductType = 1 AND IsActive = 1 AND IsDeleted = 0";

        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand(query, connection);
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        var ordinals = Enumerable.Range(0, reader.FieldCount)
            .ToDictionary(reader.GetName, index => index, StringComparer.OrdinalIgnoreCase);
        var sectors = new List<ShaktiSector>();

        while (await reader.ReadAsync())
        {
            sectors.Add(new ShaktiSector
            {
                SectorCode = ReadString(reader, ordinals, nameof(ShaktiSector.SectorCode)),
                SectorName = ReadString(reader, ordinals, nameof(ShaktiSector.SectorName)),
                ParentSectorCode = ReadString(reader, ordinals, nameof(ShaktiSector.ParentSectorCode)),
                SectorLevel = ReadValue<int>(reader, ordinals, nameof(ShaktiSector.SectorLevel)),
                ProductType = ReadValue<int>(reader, ordinals, nameof(ShaktiSector.ProductType)),
                IsPurpose = ReadValue<bool>(reader, ordinals, nameof(ShaktiSector.IsPurpose)),
                Description = ReadString(reader, ordinals, nameof(ShaktiSector.Description)),
                MRASectorCode = ReadString(reader, ordinals, nameof(ShaktiSector.MRASectorCode)),
                SortingOrder = ReadValue<int>(reader, ordinals, nameof(ShaktiSector.SortingOrder)),
                IsActive = true,
                IsDeleted = false,
            });
        }

        return sectors;
    }

    private static string ReadString(SqlDataReader reader, IReadOnlyDictionary<string, int> ordinals, string name) =>
        ordinals.TryGetValue(name, out var ordinal) && !reader.IsDBNull(ordinal)
            ? reader.GetString(ordinal)
            : string.Empty;

    private static T ReadValue<T>(SqlDataReader reader, IReadOnlyDictionary<string, int> ordinals, string name) where T : struct
    {
        if (!ordinals.TryGetValue(name, out var ordinal) || reader.IsDBNull(ordinal))
            return default;

        var value = reader.GetValue(ordinal);
        return value is T typedValue ? typedValue : (T)Convert.ChangeType(value, typeof(T));
    }
}
