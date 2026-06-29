using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace ML_RM_Checker.BLL.DTO.RMDTO
{
    
    public class RMConsumeDTO
    {
        [Required, Range(0, double.MaxValue)]
        public int Quantity { get; set; }
    }
}
