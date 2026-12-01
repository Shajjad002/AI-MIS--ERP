using AI.MIS.Application.Copilot.Interface;
using AI.MIS.Application.Copilot.Models;
using AI.MIS.Application.Copilot.SPModels;
using AI.MIS.Domain.Entities;
using Azure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;

namespace AI.MIS.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class LoanProposalController : ControllerBase
    {
        private readonly ILoanProposalService _loanProposalService;
        private readonly IBranchInfoService _branchInfoService;
        private readonly IConfiguration _configuration;
        private readonly ILoanProductMappingService _loanProductMappingService;
        private readonly ILogger<LoanProposalController> _logger;

        public LoanProposalController(ILoanProposalService loanProposalService, IBranchInfoService branchInfoService, IConfiguration configuration, ILoanProductMappingService loanProductMappingService, ILogger<LoanProposalController> logger)
        {
            _loanProposalService = loanProposalService;
            _branchInfoService = branchInfoService;
            _configuration = configuration;
            _loanProductMappingService = loanProductMappingService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetLoanProposalSummaryList([FromQuery] LoanProposalSearchModel viewModel)
        {
            var _response = new BaseResponse();
            var isBranchUser = User.IsInRole("Branch User");
            var assignedBranches = User.FindAll("branch_code")
                .Select(claim => claim.Value.Trim())
                .Where(code => code.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (isBranchUser && assignedBranches.Length == 0)
                return Forbid();

            if (assignedBranches.Length > 0)
            {
                var requestedBranches = (viewModel.BranchCode ?? string.Empty)
                    .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                if (requestedBranches.Length > 0 && requestedBranches.Any(code => !assignedBranches.Contains(code, StringComparer.OrdinalIgnoreCase)))
                    return Forbid();

                viewModel.BranchCode = requestedBranches.Length == 0
                    ? string.Join(",", assignedBranches)
                    : string.Join(",", requestedBranches);
            }
            else if (isBranchUser)
            {
                return Forbid();
            }

            var isBranchScoped = isBranchUser || assignedBranches.Length > 0;
            if (!TryGetDateRange(viewModel.ProbableDisburseDateFrom, viewModel.ProbableDisburseDateTo, out var probableDisbursementDays) ||
                !TryGetDateRange(viewModel.ProposalCreateDateFrom, viewModel.ProposalCreateDateTo, out var proposalCreateDays))
                return BadRequest(new { message = "For each date range, enter both dates as yyyy-MM-dd and make sure the start date is not after the end date." });

            if (!isBranchScoped && viewModel.IsBranchLevel == null && probableDisbursementDays > 45)
            {
                return Ok(new BaseResponse()
                {
                    IsSuccessful = false,
                    Message = "You cannot see proposals more than 45 days without selecting proposed loan amount",
                });
            }
            if (!isBranchScoped && viewModel.IsBranchLevel == null && proposalCreateDays > 45)
            {
                return Ok(new BaseResponse()
                {
                    IsSuccessful = false,
                    Message = "You cannot see proposals more than 45 days without selecting proposed loan amount",
                });
            }

            try
            {
                var result = await _loanProposalService.GetLoanProposalSummaryList(viewModel);
                _response.IsSuccessful = true;
                _response.Message = "OK";
                _response.Data = result;
                return Ok(_response);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Unable to load loan proposal analysis results.");
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new BaseResponse
                {
                    IsSuccessful = false,
                    Message = "Loan proposal data is temporarily unavailable. Check the MIS database connection and try again."
                });
            }

        }


        [HttpGet("initial-values")]
        public async Task<IActionResult> GetInitialValue([FromQuery] string? branchCode)
        {
            try
            {
                var branches = await _branchInfoService.GetBranchList("001", true);
                var shaktiSectorList = await _loanProposalService.GetShaktiSectorList();
                var loanProposalStatusList = GetEnumForBind<LoanProposalStatus>();
                var loanAccountStatusList = GetEnumForBind<LoanAccountStatus>();
                var assignedBranches = GetAssignedBranchCodes();
                var isBranchUser = User.IsInRole("Branch User");
                if (isBranchUser && assignedBranches.Length == 0)
                    return Forbid();

                var isBranchScoped = !User.IsInRole("Administrator") && assignedBranches.Length > 0;
                var selectedBranchCode = branchCode?.Trim() ?? string.Empty;
                if (isBranchScoped && string.IsNullOrEmpty(selectedBranchCode) && assignedBranches.Length == 1)
                    selectedBranchCode = assignedBranches[0];

                if (isBranchScoped)
                {
                    if (!string.IsNullOrEmpty(selectedBranchCode) &&
                        !assignedBranches.Contains(selectedBranchCode, StringComparer.OrdinalIgnoreCase))
                        return Forbid();

                    branches = branches
                        .Where(branch => assignedBranches.Contains(branch.BranchCode, StringComparer.OrdinalIgnoreCase))
                        .ToList();
                }
                if (!string.IsNullOrEmpty(selectedBranchCode))
                {
                    var matchingBranch = branches.FirstOrDefault(branch =>
                        string.Equals(branch.BranchCode, selectedBranchCode, StringComparison.OrdinalIgnoreCase));
                    if (matchingBranch == null)
                    {
                        if (isBranchScoped)
                            return Forbid();
                        return BadRequest(new { message = "The selected branch is not available." });
                    }

                    selectedBranchCode = matchingBranch.BranchCode;
                }

                var loanProductModel = new LoanProductSearchViewModel
                {
                    ProgramCode = "001",
                    BranchCode = selectedBranchCode
                };
                var loanProductSPList = new List<LoanProductMappingDistinctListSp>();
                var loanProductList = new List<LoanProductMapping>();

                if (!string.IsNullOrEmpty(selectedBranchCode))
                {
                    loanProductList = (await _loanProductMappingService
                        .GetLoanProductListByBranch(loanProductModel.ProgramCode, selectedBranchCode))
                        .ToList();
                    var excludedProducts = _configuration
                        .GetValue<string>("Policies:ExcludeLoanProducts")?
                        .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                        ?? Array.Empty<string>();
                    loanProductList = loanProductList
                        .Where(product => !excludedProducts.Contains(product.ProductCode, StringComparer.OrdinalIgnoreCase))
                        .ToList();
                }
                else if (!isBranchScoped)
                {
                    loanProductSPList = (await _loanProductMappingService.GetLoanProductListFromSp(loanProductModel)).ToList();
                }

                return Ok(new BaseResponse
                {
                    IsSuccessful = true,
                    Message = "OK",
                    Data = new
                    {
                        ProgramCode = "001",
                        DivisionCode = "01",
                        BranchCode = selectedBranchCode,
                        IsBranchScoped = isBranchScoped,
                        BranchList = branches.OrderBy(branch => branch.BranchCode)
                            .Select(branch => new { branch.BranchCode, branch.BranchName })
                            .ToList(),
                        ShaktiSectorList = shaktiSectorList.OrderBy(sector => sector.SortingOrder).ToList(),
                        LoanProposalStatusList = loanProposalStatusList,
                        LoanAccountStatusList = loanAccountStatusList,
                        LoanProductSPList = loanProductSPList,
                        LoanProductList = loanProductList,
                        WorkstationSystemDay = DateTime.Now
                    }
                });
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Unable to load loan proposal analysis search options.");
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new BaseResponse
                {
                    IsSuccessful = false,
                    Message = "Loan proposal search options are temporarily unavailable. Check the database connections and try again."
                });
            }
        }


        private string[] GetAssignedBranchCodes()
        {
            return User.FindAll("branch_code")
                .Select(claim => claim.Value.Trim())
                .Where(code => code.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        private static List<SelectListItem> GetEnumForBind<TEnum>() where TEnum : struct, Enum
        {
            return Enum.GetValues<TEnum>()
                .Select(value =>
                {
                    var member = typeof(TEnum).GetMember(value.ToString()).FirstOrDefault();
                    var description = member?.GetCustomAttribute<DescriptionAttribute>()?.Description;

                    return new SelectListItem
                    {
                        Value = Convert.ToInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                        Text = string.IsNullOrWhiteSpace(description) ? value.ToString() : description
                    };
                })
                .ToList();
        }

        private static bool TryGetDateRange(string? from, string? to, out double days)
        {
            days = 0;
            if (string.IsNullOrWhiteSpace(from) && string.IsNullOrWhiteSpace(to))
                return true;
            if (!DateTime.TryParseExact(from, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fromDate) ||
                !DateTime.TryParseExact(to, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var toDate) ||
                toDate < fromDate)
                return false;
            days = (toDate - fromDate).TotalDays;
            return true;
        }
    }
}
