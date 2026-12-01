using AI.MIS.Application.Copilot;
using AI.MIS.Application.Copilot.Interface;
using AI.MIS.Domain.Entities;
using AI.MIS.Infrastructure.Database;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace AI.MIS.Infrastructure.MISReport
{
    public class BranchSevice : BaseService<BranchInfo>, IBranchInfoService
    {
        private readonly IOptions<DatabaseOptions> _options;

        public BranchSevice(IOptions<DatabaseOptions> options)
        {
            _options = options;
        }

        public async Task<IList<BranchInfo>> GetBranchList(string programCode, bool isActive)
        {
            var connectionString = _options.Value.MISDbConnection;
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("The MIS report database is not configured.");

            const string query = """
                SELECT ProgramCode,DivisionCode,BranchCode, BranchName,WorkStationNo
                FROM [ERP_MIS].[dbo].[BranchInfo]
                WHERE ProgramCode = @ProgramCode AND IsActive = @IsActive AND IsDeleted = 0
                ORDER BY BranchCode;
                """;

            await using var connection = new SqlConnection(connectionString);
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@ProgramCode", programCode);
            command.Parameters.AddWithValue("@IsActive", isActive);
            await connection.OpenAsync();
            await using var reader = await command.ExecuteReaderAsync();
            var programCodeOrdinal = reader.GetOrdinal("ProgramCode");
            var divisionCodeOrdinal = reader.GetOrdinal("DivisionCode");
            var branchCodeOrdinal = reader.GetOrdinal("BranchCode");
            var branchNameOrdinal = reader.GetOrdinal("BranchName");
            var workstationOrdinal = reader.GetOrdinal("WorkStationNo");

            var branches = new List<BranchInfo>();
            while (await reader.ReadAsync())
            {
                branches.Add(new BranchInfo
                {
                    ProgramCode = reader.IsDBNull(programCodeOrdinal) ? string.Empty : reader.GetString(programCodeOrdinal),
                    DivisionCode = reader.IsDBNull(divisionCodeOrdinal) ? string.Empty : reader.GetString(divisionCodeOrdinal),
                    BranchCode = reader.IsDBNull(branchCodeOrdinal) ? string.Empty : reader.GetString(branchCodeOrdinal),
                    BranchName = reader.IsDBNull(branchNameOrdinal) ? string.Empty : reader.GetString(branchNameOrdinal),
                    WorkStationNo = reader.IsDBNull(workstationOrdinal) ? string.Empty : reader.GetString(workstationOrdinal),
                    IsActive = isActive,
                    IsDeleted = false,
                });
            }

            return branches;
        }
    }

}
