using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.DAL.Models
{
    public record RMSSFilter
    (
        int? RMSSId,
        string? Name,
        string? Supplier,
        string? SupplierPartCode,
        int? vRMSS,
        bool? inUse
    );
}
