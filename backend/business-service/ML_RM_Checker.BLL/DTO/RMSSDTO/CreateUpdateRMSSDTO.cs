using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace ML_RM_Checker.BLL.DTO.RMSSDTO
{
    public class CreateUpdateRMSSDTO
    {
        [Required,MaxLength(50)]
        public string Name { get; set; }
        [Required, MaxLength(50)]
        public string Supplier { get; set; }
        [Required, MaxLength(50)]
        public string SupplierPartCode { get; set; }
        [Required]
        public bool NIR { get; set; }
        [Required]
        public bool IdIon { get; set; }
        [Required]
        public bool CFOtest { get; set; }
        [Range(0,double.MaxValue)]
        public int MaxCFO { get; set; }
        [Required]
        public bool inUse { get; set; }
    }
}
