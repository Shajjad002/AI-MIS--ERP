using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AI.MIS.Domain.Entities
{
    public partial class BranchInfo : BaseEntity
    {
        public string BranchCode { get; set; }
        public string AreaCode { get; set; }
        public string RegionCode { get; set; }
        public string ZoneCode { get; set; }
        public string ProgramCode { get; set; }
        public string WorkStationNo { get; set; }
        public string BranchName { get; set; }
        public string AddressCountryCode { get; set; }
        public string AddressDistrictCode { get; set; }
        public string AddressThanaCode { get; set; }
        public string AddressPostalCode { get; set; }
        public string AddressDetail { get; set; }
        public bool IsPKSF { get; set; }
        public string Latitude { get; set; }
        public string Longitude { get; set; }
        public string DivisionCode { get; set; }

        [NotMapped]
        public bool WillInvokeDefaultConfiguration { get; set; }

        [NotMapped]
        public string WorkStationName => BranchName;
        [NotMapped]
        public string CategoryCode { get; set; }
        [NotMapped]
        public string InstallmentPeriod { get; set; }
        [NotMapped]
        public DateOnly? CenterCategoryEffectiveDate { get; set; }
        [NotMapped]
        public DateTime SystemDay { get; set; }
        [NotMapped]
        public bool IsFaceRecognitionEnabled { get; set; }
        [NotMapped]
        public string RecoverableWeekDay { get; set; }
        [NotMapped]
        public int WeekNo { get; set; }
        [NotMapped]
        public int NumberRecoverableWeek { get; set; }
    }
}
