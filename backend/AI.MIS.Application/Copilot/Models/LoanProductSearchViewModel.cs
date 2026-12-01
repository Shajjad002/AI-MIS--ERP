using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AI.MIS.Application.Copilot.Models
{
    public class LoanProductSearchViewModel : BaseViewModel
    {
        public string WorkStationNo { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
