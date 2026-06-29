using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.BLL.DTO.RMSSDTO
{
    public class RMSSfilterDTO
    {
        public int? RMSSId { get; set; }
        public string? Name { get; set; }
        public string? Supplier { get; set; }
        public string? SupplierPartCode { get; set; }
        public int? vRMSS { get; set; }
        public bool? inUse { get; set; }
    }
}
