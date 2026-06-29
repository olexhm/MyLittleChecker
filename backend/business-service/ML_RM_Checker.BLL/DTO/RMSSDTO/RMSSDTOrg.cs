using ML_RM_Checker.BLL.DTO.RMDTO;
using ML_RM_Checker.DAL.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.BLL.DTO.RMSSDTO
{
    public class RMSSDTOrg
    {
        public int RMSSId { get; set; }
        public string Name { get; set; }
        public string Supplier { get; set; }
        public string SupplierPartCode { get; set; }
        public bool NIR { get; set; }
        public bool IdIon { get; set; }
        public bool CFOtest { get; set; }
        public int? MaxCFO { get; set; }
        public int vRMSS { get; set; }
        public bool inUse { get; set; }

        List<RawMatBatchDTO> RawMatBatchDTOS { get; set; }
    }
}
