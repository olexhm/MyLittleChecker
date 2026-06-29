using ML_RM_Checker.DAL.Entities;
using ML_RM_Checker.DAL.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.DAL.Repositories.Interfaces
{
    internal interface IOldRMBRepository : IRepository<int, RawMatBatchEntity, RawMatBatchFilter>
    {
    }
}
