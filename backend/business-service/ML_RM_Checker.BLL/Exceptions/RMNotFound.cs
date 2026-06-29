namespace ML_RM_Checker.BLL.Exceptions;

public class RMNotFound : RMExceptions
{
    public RMNotFound(int key)
        : base($"Batch with id {key} not found.", 404)
    {
    }
}
