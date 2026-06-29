using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace ML_RM_Checker.BLL.DTO.RMDTO
{
    public class RawMatBatchFilterDTO
    {
        public int? RMSSId { get; set; }
        public int? BatchId { get; set; }
        [MaxLength(50)]
        public string? NameFound { get; set; }
        [MaxLength(50)]
        public string? SupplierFound { get; set; }
        public bool? StatusForLiberation { get; set; }
        public bool? StatusForLibetation { get; set; }
        [Range(0, double.MaxValue)]
        public int? MinStock { get; set; }
        [Range(0, double.MaxValue)]
        public int? MaxStock { get; set; }
    }
}
