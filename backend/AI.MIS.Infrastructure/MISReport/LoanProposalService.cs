using AI.MIS.Application.Copilot;
using AI.MIS.Application.Copilot.Interface;
using AI.MIS.Application.Copilot.Models;
using AI.MIS.Application.Copilot.SPModels;
using AI.MIS.Application.Copilot.SPModels.MIS;
using AI.MIS.Domain.Entities;
using AI.MIS.Infrastructure.Database;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AI.MIS.Infrastructure.MISReport
{
    public class LoanProposalService : BaseService<LoanProposal>, ILoanProposalService
    {
        private readonly IOptions<DatabaseOptions> _options;
        private readonly IShaktiSectorRepository _shaktiSectorRepository;

        public LoanProposalService(IOptions<DatabaseOptions> options, IShaktiSectorRepository shaktiSectorRepository)
        {
            _options = options;
            _shaktiSectorRepository = shaktiSectorRepository;
        }

        public async Task<IList<LoanProposalSearchSP>> GetLoanProposalSummaryList(LoanProposalSearchModel viewModel)
        {
            try
            {
                var connectionString = _options.Value.MISDbConnection;
                if (string.IsNullOrWhiteSpace(connectionString))
                    throw new InvalidOperationException("The MIS report database is not configured.");

                await using var connection = new SqlConnection(connectionString);
                await using var command = new SqlCommand($"[ERP_MIS].[dbo].[{MISSPEnum.USP_GetLoanProposalSearchList}]", connection)
                {
                    CommandType = System.Data.CommandType.StoredProcedure,
                    CommandTimeout = _options.Value.MISReportCommandTimeoutSeconds
                };

                foreach (var property in typeof(LoanProposalSearchModel).GetProperties())
                {
                    if (property.Name is nameof(LoanProposalSearchModel.IsBranchLevel) or nameof(LoanProposalSearchModel.BranchLevelDisbursementRange))
                        continue;
                    var value = property.GetValue(viewModel);
                    command.Parameters.AddWithValue("@" + property.Name, value ?? DBNull.Value);
                }

                command.Parameters.AddWithValue("@IsBranchLevel", viewModel.IsBranchLevel ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@BranchLevelDisbursementRange", viewModel.BranchLevelDisbursementRange);

                await connection.OpenAsync();
                await using var reader = await command.ExecuteReaderAsync();
                var ordinals = Enumerable.Range(0, reader.FieldCount)
                    .ToDictionary(reader.GetName, index => index, StringComparer.OrdinalIgnoreCase);
                var properties = typeof(LoanProposalSearchSP).GetProperties();
                var result = new List<LoanProposalSearchSP>();
                while (await reader.ReadAsync())
                {
                    var row = new LoanProposalSearchSP();
                    foreach (var property in properties)
                    {
                        if (!ordinals.TryGetValue(property.Name, out var ordinal) || await reader.IsDBNullAsync(ordinal))
                            continue;
                        var value = reader.GetValue(ordinal);
                        var targetType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
                        property.SetValue(row, targetType.IsInstanceOfType(value) ? value : Convert.ChangeType(value, targetType));
                    }
                    result.Add(row);
                }
                return result;
            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
        }

        public async Task<IList<ShaktiSector>> GetShaktiSectorList()
        {
            var sectorList = await _shaktiSectorRepository.GetActiveLoanPurposeSectorsAsync();
            var parentSectorList = sectorList.Where(s => string.IsNullOrWhiteSpace(s.ParentSectorCode));

            foreach (var item in parentSectorList)
            {
                item.SubSectorList = new List<ShaktiSector>();

                var subSectorList = sectorList.Where(s => s.ParentSectorCode == item.SectorCode && s.IsActive && !s.IsDeleted);
                foreach (var subSector in subSectorList)
                {
                    var subSubSectorList = sectorList.Where(s => s.ParentSectorCode == subSector.SectorCode && s.IsActive && !s.IsDeleted);
                    item.SubSectorList.AddRange(subSubSectorList);
                }
            }

            return parentSectorList.ToList();
        }
    }



}
