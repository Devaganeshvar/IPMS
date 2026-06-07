namespace IPMS.Core.Records;

/// Represents an immutable monetary value.
/// Demonstrates:
/// - Struct usage
/// - Operator overloading
/// - Value equality
/// - Implicit conversions
public readonly struct Money : IEquatable<Money>
{
    public decimal Amount { get; }

    public static readonly Money Zero = new(0m);

    public Money(decimal amount) => Amount = Math.Round(amount, 2);

    public static Money operator +(Money a, Money b) => new(a.Amount + b.Amount);
    public static Money operator -(Money a, Money b) => new(a.Amount - b.Amount);
    public static Money operator *(Money a, decimal multiplier) => new(a.Amount * multiplier);

    public static bool operator ==(Money a, Money b) => a.Amount == b.Amount;
    public static bool operator !=(Money a, Money b) => a.Amount != b.Amount;
    public static bool operator >(Money a, Money b) => a.Amount > b.Amount;
    public static bool operator <(Money a, Money b) => a.Amount < b.Amount;

    public static implicit operator Money(decimal value) => new(value);
    public static implicit operator decimal(Money money) => money.Amount;

    public bool Equals(Money other) => Amount == other.Amount;
    public override bool Equals(object? obj) => obj is Money money && Equals(money);
    public override int GetHashCode() => Amount.GetHashCode();

    public override string ToString() => $"₹{Amount:N2}";
}

/// A generic wrapper for operation results.
/// Demonstrates:
/// - Records
/// - Generics
/// - Immutable data modeling
/// - Value-based equality
/// - 'with' expression support
public record OperationResult<T>(bool IsSuccess, T? Data, string Message)
{
    public static OperationResult<T> Ok(T data, string message = "Operation completed successfully")
        => new(true, data, message);

    public static OperationResult<T> Ok(string message = "Operation completed successfully")
        => new(true, default, message);

    public static OperationResult<T> Fail(string message)
        => new(false, default, message);

    /// Creates a modified copy of the result with an updated message.
    public OperationResult<T> WithMessage(string newMessage)
        => this with { Message = newMessage };
}

/// Backward-compatible service result wrapper.
/// Used for legacy support while migrating to OperationResult.
public class ServiceResult<T>
{
    public bool IsSuccess { get; private init; }
    public string Message { get; private init; } = string.Empty;
    public T? Data { get; private init; }

    public static ServiceResult<T> Ok(T data, string message = "Operation completed successfully")
        => new() { IsSuccess = true, Data = data, Message = message };

    public static ServiceResult<T> Ok(string message = "Operation completed successfully")
        => new() { IsSuccess = true, Message = message };

    public static ServiceResult<T> Fail(string message)
        => new() { IsSuccess = false, Message = message };
}