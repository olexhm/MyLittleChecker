using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.DAL.Entities
{
    public class RMSSEntity
    {
        public int RMSSId { get; set; }
        public string Name { get; set; }
        public string Supplier {  get; set; }
        public string SupplierPartCode { get; set; }
        public bool NIR {  get; set; }
        public bool IdIon { get; set; }
        public bool CFOtest { get; set; }
        public int? MaxCFO { get; set; }
        public int vRMSS { get; set; }
        public bool inUse { get; set; }
        

        List<RawMatBatchEntity> RawMatBatchEntities = new List<RawMatBatchEntity>();
    }
}
