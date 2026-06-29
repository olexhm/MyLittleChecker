using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.DAL.Entities
{
    public class OldRMSSEntity
    {
        public int IdGraveyard { get; set; }
        public int OriginRMSSId { get; set; }
        public string Name { get; set; }
        public string Supplier { get; set; }
        public string SupplierPartCode { get; set; }
        public bool NIR { get; set; }
        public bool IdIon { get; set; }
        public bool CFOtest { get; set; }
        public int? MaxCFO { get; set; }
        public int vRMSS { get; set; }
        public bool inUse { get; set; }
    }
}
