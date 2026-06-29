namespace ML_RM_Checker.BLL.DTO.RMDTO
{
    public class RawMatBatchDTO
    {
        public int BatchId { get; set; }
        public string NameFound { get; set; }
        public string SupplierFound { get; set; }
        public string SupplierPartCodeFound { get; set; }
        public bool? NirOK { get; set; }
        public bool? idIonOK { get; set; }
        public int? CFOFound { get; set; }
        public bool StatusForLiberation { get; set; }
        public int RMSSId { get; set; }
        public int vRMSSused { get; set; }
        public int Stock { get; set; }
    }
}
