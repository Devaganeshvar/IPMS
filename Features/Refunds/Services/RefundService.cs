using IPMS.Core.Exceptions;
using IPMS.Features.Refunds.Entities;
using IPMS.Features.Refunds.Repositories;

namespace IPMS.Features.Refunds.Services;

/// Handles refund-related business operations.
public class RefundService
{
    private readonly RefundRepository _r;

    public RefundService(RefundRepository r)
    {
        _r = r;
    }

    public List<Refund> GetByPolicy(int pid)
    {
        return _r.GetByPolicy(pid);
    }

    public int Initiate(
        int pid,
        decimal amt,
        string method,
        string? txn = null)
    {
        ValidationHelper.Positive(
            amt,
            "Refund Amount");

        return _r.Initiate(
            pid,
            amt,
            method,
            txn);
    }
}