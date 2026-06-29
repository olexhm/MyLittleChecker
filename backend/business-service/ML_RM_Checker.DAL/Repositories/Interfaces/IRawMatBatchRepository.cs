using Microsoft.EntityFrameworkCore.Metadata.Internal;
using ML_RM_Checker.DAL.Entities;
using ML_RM_Checker.DAL.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.DAL.Repositories.Interfaces
{
    public interface IRawMatBatchRepository : IRepository<int , RawMatBatchEntity, RawMatBatchFilter>
    {
        public bool Adjust(int key, RawMatBatchEntity entity);
    }
}
