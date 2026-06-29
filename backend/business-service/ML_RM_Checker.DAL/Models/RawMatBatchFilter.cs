namespace ML_RM_Checker.DAL.Models
{
    public record RawMatBatchFilter
    (
        string? NameFound,
        string? SupplierFound,
        bool? StatusForLiberation,
        int? RMSSId,
        int? BatchId,
        int? MinStock,
        int? MaxStock
    )
    {
        public bool? StatusForLibetation { get; set; }
        public bool? EffectiveStatusForLiberation => StatusForLiberation ?? StatusForLibetation;
    }
}
