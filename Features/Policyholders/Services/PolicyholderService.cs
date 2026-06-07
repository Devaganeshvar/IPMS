using IPMS.Core.Exceptions;
using IPMS.Features.Policyholders.Entities;
using IPMS.Features.Policyholders.Repositories;

namespace IPMS.Features.Policyholders.Services;

/// Handles policyholder and KYC-related business operations.
public class PolicyholderService
{
    private readonly PolicyholderRepository _r;
    private readonly KycRepository _kyc;

    public PolicyholderService(
        PolicyholderRepository r,
        KycRepository kyc)
    {
        _r = r;
        _kyc = kyc;
    }

    //  Policyholder CRUD 

    public (int uid, int cid) Register(
        string fn,
        string ln,
        string email,
        string mob,
        string addr,
        DateTime dob,
        string pwd)
    {
        ValidationHelper.Name(fn, "First Name");
        ValidationHelper.Name(ln, "Last Name");
        ValidationHelper.Email(email);
        ValidationHelper.Mobile(mob);
        ValidationHelper.NotEmpty(addr, "Address");
        ValidationHelper.DateOfBirth(dob, 0);
        ValidationHelper.Password(pwd);

        var salt = PasswordHasher.GenerateSalt();

        return _r.Register(
            fn,
            ln,
            email,
            PasswordHasher.Hash(pwd, salt),
            salt,
            mob,
            addr,
            dob);
    }

    public Policyholder Get(int id)
    {
        return _r.GetById(id)
            ?? throw new RecordNotFoundException(
                $"Policyholder #{id} not found.");
    }

    public Policyholder? GetByUser(int uid)
    {
        return _r.GetByUserId(uid);
    }

    public List<Policyholder> All()
    {
        return _r.GetAll();
    }

    public List<Policyholder> Search(string q)
    {
        ValidationHelper.NotEmpty(q, "Search");
        return _r.Search(q);
    }

    public void Update(int id, string mob, string addr)
    {
        ValidationHelper.Mobile(mob);
        ValidationHelper.NotEmpty(addr, "Address");

        _r.Update(id, mob, addr);
    }

    public void Deactivate(int id)
    {
        var policyholder = Get(id);

        if (!policyholder.IsActive)
            throw new ValidationException(
                "Account already inactive.");

        _r.Deactivate(id);
    }

    public void Delete(int id)
    {
        Get(id);

        if (_r.HasActivePolicies(id))
        {
            throw new ValidationException(
                "Cannot delete: customer has active policies.");
        }

        _r.Delete(id);
    }

    // ── KYC Operations 

    public int SubmitKyc(
        int cid,
        string aadh,
        string pan,
        string bank,
        string street,
        string city,
        string state,
        string pin)
    {
        ValidationHelper.Aadhaar(aadh);
        ValidationHelper.PAN(pan);
        ValidationHelper.NotEmpty(bank, "Bank Account");

        if (string.IsNullOrWhiteSpace(pin) ||
            pin.Length != 6 ||
            !pin.All(char.IsDigit) ||
            pin[0] == '0')
        {
            throw new ValidationException(
                "Pin Code must be 6 digits, not starting with 0.");
        }

        return _kyc.Submit(
            cid,
            aadh,
            pan,
            bank,
            street,
            city,
            state,
            pin);
    }

    public void VerifyKyc(int kycId)
    {
        _kyc.Verify(
            kycId,
            SessionManager.LinkedEntityId ?? 0);
    }

    public KycRecord? GetKyc(int cid)
    {
        return _kyc.GetByCust(cid);
    }

    public List<KycRecord> PendingKyc()
    {
        return _kyc.Pending();
    }
}

/// Backward compatibility alias.
public class CustomerService : PolicyholderService
{
    public CustomerService(
        PolicyholderRepository r,
        KycRepository k)
        : base(r, k)
    {
    }
}

/// Wrapper service for KYC operations.
public class KycService
{
    private readonly PolicyholderService _s;

    public KycService(PolicyholderService s)
    {
        _s = s;
    }

    public int Submit(
        int cid,
        string a,
        string p,
        string b,
        string st,
        string city,
        string state,
        string pin)
    {
        return _s.SubmitKyc(
            cid,
            a,
            p,
            b,
            st,
            city,
            state,
            pin);
    }

    public void Verify(int id)
    {
        _s.VerifyKyc(id);
    }

    public KycRecord? GetByCust(int cid)
    {
        return _s.GetKyc(cid);
    }

    public List<KycRecord> Pending()
    {
        return _s.PendingKyc();
    }
}