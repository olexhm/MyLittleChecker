namespace ML_RM_Checker.BLL.Exceptions
{
    public class RmBlockedConsume : RMExceptions
    {
        public RmBlockedConsume(int key)
            : base($"Batch with id {key} is not liberated, you can't consume it.", 403)
        {
        }
    }
}
