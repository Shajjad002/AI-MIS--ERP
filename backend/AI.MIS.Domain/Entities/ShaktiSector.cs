using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AI.MIS.Domain.Entities
{
    public class ShaktiSector : BaseEntity
    {
        public string SectorCode { get; set; }
        public string SectorName { get; set; }
        public string ParentSectorCode { get; set; }
        public int SectorLevel { get; set; }
        public int ProductType { get; set; }
        public bool IsPurpose { get; set; }
        public string Description { get; set; }
        public string MRASectorCode { get; set; }
        public int SortingOrder { get; set; }

        [NotMapped]
        public List<ShaktiSector> SubSectorList { get; set; }

        [NotMapped]
        public string LoanProductCode { get; set; }

        [NotMapped]
        public string LoanProductName { get; set; }

        [NotMapped]
        public string SubSectorCode { get; set; }
        [NotMapped]
        public string SubSectorName { get; set; }
        [NotMapped]
        public int SubSectorLevel { get; set; }
        [NotMapped]
        public string SubSubSectorCode { get; set; }
        [NotMapped]
        public string SubSubSectorName { get; set; }
        [NotMapped]
        public int SubSubSectorLevel { get; set; }
        [NotMapped]
        public int SubSubSectorSortingOrder { get; set; }

        [NotMapped]
        public int SectorSortingOrder { get; set; }

    }
}
