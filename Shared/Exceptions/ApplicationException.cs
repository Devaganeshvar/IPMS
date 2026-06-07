namespace IPMS.Core.Exceptions;

/// Root exception for all IPMS application exceptions.
public class IPMSException : Exception
{
    public IPMSException(string message)
        : base(message)
    {
    }

    public IPMSException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

public class ValidationException : IPMSException
{
    public ValidationException(string message)
        : base(message)
    {
    }
}

public class DuplicateRecordException : IPMSException
{
    public DuplicateRecordException(string message)
        : base(message)
    {
    }
}

public class AuthenticationException : IPMSException
{
    public AuthenticationException(string message)
        : base(message)
    {
    }
}

public class RecordNotFoundException : IPMSException
{
    public RecordNotFoundException(string message)
        : base(message)
    {
    }
}

public class PolicyStateException : IPMSException
{
    public PolicyStateException(string message)
        : base(message)
    {
    }
}

public class ClaimStateException : IPMSException
{
    public ClaimStateException(string message)
        : base(message)
    {
    }
}

public class PaymentException : IPMSException
{
    public PaymentException(string message)
        : base(message)
    {
    }
}

public class BackNavigationException : Exception
{
    public BackNavigationException()
        : base("Back navigation requested.")
    {
    }
}
