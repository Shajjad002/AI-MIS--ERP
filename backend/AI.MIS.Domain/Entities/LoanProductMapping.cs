using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AI.MIS.Domain.Entities
{
    public partial class LoanProductMapping : BaseEntity
    {
        public string ProductCode { get; set; }
        public string ProgramCode { get; set; }
        public string BranchCode { get; set; }
        public string WorkStationNo { get; set; }
        public string AccountNo { get; set; }

        [NotMapped]
        public string ProductName { get; set; }
    }
}
