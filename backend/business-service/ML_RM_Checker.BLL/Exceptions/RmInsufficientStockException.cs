namespace ML_RM_Checker.BLL.Exceptions;

public class RmInsufficientStockException : RMExceptions
{
    public RmInsufficientStockException(int quantity, int stock) 
        : base($"Not enough stock to consume {quantity} grams. Current stock: {stock} grams.", 400)
    {
    }
}
