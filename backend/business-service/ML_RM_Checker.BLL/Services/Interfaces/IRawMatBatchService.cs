using Microsoft.EntityFrameworkCore.Metadata.Internal;
using ML_RM_Checker.BLL.DTO.RMDTO;
using ML_RM_Checker.DAL.Entities;
using ML_RM_Checker.DAL.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.BLL.Services.Interfaces
{
    public interface IRawMatBatchService: IService<int, RawMatBatchDTO, RawMatBatchFilter,RMUpdateDTO>
    {
        public bool Adjust(int key, RawMatBatchDTO dto, RMAdjustDTO newStock);

        public bool Consume(int key, RawMatBatchDTO dto, RMConsumeDTO dtoC);
    }
}
