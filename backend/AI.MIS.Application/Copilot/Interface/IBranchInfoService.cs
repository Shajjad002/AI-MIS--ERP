using AI.MIS.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AI.MIS.Application.Copilot.Interface
{
    public interface IBranchInfoService : IBaseService<BranchInfo>
    {
        Task<IList<BranchInfo>> GetBranchList(string programCode, bool isActive);
    }
}
