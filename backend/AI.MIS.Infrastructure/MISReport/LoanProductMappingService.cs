using AI.MIS.Application.Copilot;
using AI.MIS.Application.Copilot.Interface;
using AI.MIS.Application.Copilot.Models;
using AI.MIS.Application.Copilot.SPModels;
using AI.MIS.Application.Copilot.SPModels.MIS;
using AI.MIS.Domain.Entities;
using AI.MIS.Infrastructure.Database;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using System.Globalization;

namespace AI.MIS.Infrastructure.MISReport;

public sealed class LoanProductMappingService : BaseService<LoanProductMapping>, ILoanProductMappingService
{
    private readonly IOptions<DatabaseOptions> _options;

    public LoanProductMappingService(IOptions<DatabaseOptions> options)
    {
        _options = options;
    }

    public async Task<IList<LoanProductMappingDistinctListSp>> GetLoanProductListFromSp(LoanProductSearchViewModel viewModel)
    {
        var connectionString = _options.Value.MISDbConnection;
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("The MIS report database is not configured.");

        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand($"[ERP_MIS].[dbo].[{MISSPEnum.USP_GetMappingLoanProductList}]", connection)
        {
            CommandType = System.Data.CommandType.StoredProcedure,
            CommandTimeout = _options.Value.MISReportCommandTimeoutSeconds
        };

        command.Parameters.AddWithValue("@ProgramCode", (object?)viewModel.ProgramCode ?? DBNull.Value);
        command.Parameters.AddWithValue("@ZoneCode", (object?)viewModel.ZoneCode ?? DBNull.Value);
        command.Parameters.AddWithValue("@RegionCode", (object?)viewModel.RegionCode ?? DBNull.Value);
        command.Parameters.AddWithValue("@AreaCode", (object?)viewModel.AreaCode ?? DBNull.Value);
        command.Parameters.AddWithValue("@BranchCode", (object?)viewModel.BranchCode ?? DBNull.Value);
        command.Parameters.AddWithValue("@IsActive", viewModel.IsActive);
        command.Parameters.AddWithValue("@PageSize", viewModel.PageSize);
        command.Parameters.AddWithValue("@PageNo", viewModel.PageNo);

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        var productCodeOrdinal = reader.GetOrdinal(nameof(LoanProductMappingDistinctListSp.ProductCode));
        var productNameOrdinal = reader.GetOrdinal(nameof(LoanProductMappingDistinctListSp.ProductName));
        var result = new List<LoanProductMappingDistinctListSp>();

        while (await reader.ReadAsync())
        {
            result.Add(new LoanProductMappingDistinctListSp
            {
                ProductCode = ReadString(reader, productCodeOrdinal),
                ProductName = ReadString(reader, productNameOrdinal),
            });
        }

        return result;
    }

    public async Task<IList<LoanProductMapping>> GetLoanProductListByBranch(string programCode, string branchCode)
    {
        var products = await GetLoanProductListFromSp(new LoanProductSearchViewModel
        {
            ProgramCode = programCode,
            BranchCode = branchCode,
            IsActive = true,
        });

        return products.Select(product => new LoanProductMapping
        {
            ProductCode = product.ProductCode,
            ProductName = product.ProductName,
            ProgramCode = programCode,
            BranchCode = branchCode,
            IsActive = true,
        }).ToList();
    }

    private static string ReadString(SqlDataReader reader, int ordinal)
    {
        if (reader.IsDBNull(ordinal))
        throw new InvalidOperationException($"The loan-product mapping procedure returned NULL for column {reader.GetName(ordinal)}.");

        return Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture)
        ?? throw new InvalidOperationException($"The loan-product mapping procedure returned an invalid value for column {reader.GetName(ordinal)}.");
    }
}
