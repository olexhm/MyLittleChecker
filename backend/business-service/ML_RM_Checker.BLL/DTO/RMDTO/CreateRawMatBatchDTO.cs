using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace ML_RM_Checker.BLL.DTO.RMDTO
{
    public class CreateRawMatBatchDTO
    {
        [Required,MaxLength(50)]
        public string NameFound { get; set; }
        [Required, MaxLength(50)]
        public string SupplierFound { get; set; }
        [Required, MaxLength(50)]
        public string SupplierPartCodeFound { get; set; }
        public bool? NirOK { get; set; }
        public bool? idIonOK { get; set; }
        [Range(0, double.MaxValue)]
        public int? CFOFound { get; set; }
        [Required]
        public int RMSSId { get; set; }
        [Required, Range(0, double.MaxValue)]
        public int Stock { get; set; }
    }
}
