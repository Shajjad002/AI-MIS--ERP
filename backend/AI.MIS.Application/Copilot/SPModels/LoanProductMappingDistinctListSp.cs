using AI.MIS.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AI.MIS.Application.Copilot.SPModels
{
    public class LoanProductMappingDistinctListSp : BaseEntity
    {
        public string ProductCode { get; set; }
        public string ProductName { get; set; }
    }
}
