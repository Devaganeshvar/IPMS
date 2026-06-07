using IPMS.Core.Exceptions;
using IPMS.Features.Policyholders.Services;

namespace IPMS.Features.Policyholders.Menus;

public class PolicyholderMenu
{
    private readonly PolicyholderService _service;

    public PolicyholderMenu(PolicyholderService service)
    {
        _service = service;
    }

    public void ShowAdminMenu()
    {
        while (true)
        {
            if (SessionManager.IsSessionExpired())
            {
                ConsoleHelper.Warning("Session expired.");
                SessionManager.Clear();
                return;
            }

            SessionManager.Refresh();
            ConsoleHelper.Banner("Manage Policyholders");

            ConsoleHelper.MenuOption(1, "Register New Policyholder");
            ConsoleHelper.MenuOption(2, "View Policyholders");
            ConsoleHelper.MenuOption(3, "Search Policyholder");
            ConsoleHelper.MenuOption(4, "Update Policyholder");
            ConsoleHelper.MenuOption(5, "Deactivate Policyholder");
            ConsoleHelper.MenuOption(6, "Delete Policyholder");
            ConsoleHelper.MenuOption(7, "KYC Management");
            ConsoleHelper.MenuOption(0, "Back");

            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 7))
                {
                    case 1:
                        Register();
                        break;

                    case 2:
                        ViewAll();
                        break;

                    case 3:
                        Search();
                        break;

                    case 4:
                        Update();
                        break;

                    case 5:
                        Deactivate();
                        break;

                    case 6:
                        Delete();
                        break;

                    case 7:
                        ShowKyc();
                        break;

                    case 0:
                        return;
                }
            }
            catch (BackNavigationException)
            {
            }
        }
    }

    public void ShowOfficerMenu()
    {
        while (true)
        {
            if (SessionManager.IsSessionExpired())
            {
                ConsoleHelper.Warning("Session expired.");
                SessionManager.Clear();
                return;
            }

            SessionManager.Refresh();
            ConsoleHelper.Banner("Customer Management");

            ConsoleHelper.MenuOption(1, "View Customers");
            ConsoleHelper.MenuOption(2, "Search Customer");
            ConsoleHelper.MenuOption(0, "Back");

            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 2))
                {
                    case 1:
                        ViewAll();
                        break;

                    case 2:
                        Search();
                        break;

                    case 0:
                        return;
                }
            }
            catch (BackNavigationException)
            {
            }
        }
    }

    private void ShowKyc()
    {
        while (true)
        {
            if (SessionManager.IsSessionExpired())
            {
                SessionManager.Clear();
                return;
            }

            SessionManager.Refresh();
            ConsoleHelper.Banner("KYC Management");

            ConsoleHelper.MenuOption(1, "Submit KYC");
            ConsoleHelper.MenuOption(2, "Verify KYC");
            ConsoleHelper.MenuOption(3, "View by Customer");
            ConsoleHelper.MenuOption(4, "Pending List");
            ConsoleHelper.MenuOption(0, "Back");

            try
            {
                switch (ConsoleHelper.PromptInt("Select", 0, 4))
                {
                    case 1:
                        SubmitKyc();
                        break;

                    case 2:
                        VerifyKyc();
                        break;

                    case 3:
                        ViewKyc();
                        break;

                    case 4:
                        PendingKyc();
                        break;

                    case 0:
                        return;
                }
            }
            catch (BackNavigationException)
            {
            }
        }
    }

    private void Register()
    {
        ConsoleHelper.Banner("Register Policyholder");

        try
        {
            var firstName = ConsoleHelper.PromptName("First Name");
            var lastName = ConsoleHelper.PromptName("Last Name");
            var email = ConsoleHelper.PromptEmail();
            var mobile = ConsoleHelper.PromptMobile();
            var address = ConsoleHelper.PromptRequired("Address");
            var dateOfBirth = ConsoleHelper.PromptValidatedDOB("Date of Birth");
            var password = ConsoleHelper.PromptValidatedPassword("Initial Password");

            if (email == null || mobile == null || password == null)
            {
                return;
            }

            var (userId, customerId) = _service.Register(
                firstName,
                lastName,
                email,
                mobile,
                address,
                dateOfBirth,
                password);

            ConsoleHelper.Success($"Registered! CID:{customerId} UID:{userId}");
        }
        catch (IPMSException ex)
        {
            ConsoleHelper.Error(ex.Message);
        }

        ConsoleHelper.PressAnyKey();
    }

    private void ViewAll()
    {
        var rows = _service
            .All()
            .Select(policyholder => new[]
            {
                policyholder.CustomerId.ToString(),
                policyholder.FullName,
                policyholder.MaskedEmail,
                policyholder.MaskedMob,
                policyholder.Age.ToString(),
                policyholder.IsActive ? "Active" : "Inactive"
            })
            .ToList();

        ConsoleHelper.PaginatedTable(
            new[] { "CID", "Name", "Email", "Mobile", "Age", "Status" },
            rows,
            new[] { 8, 22, 22, 14, 6, 10 });

        ConsoleHelper.PressAnyKey();
    }

    private void Search()
    {
        try
        {
            var searchText = ConsoleHelper.PromptRequired("Search (name/email/mobile)");
            var policyholders = _service.Search(searchText);

            var rows = policyholders
                .Select(policyholder => new[]
                {
                    policyholder.CustomerId.ToString(),
                    policyholder.FullName,
                    policyholder.MaskedEmail,
                    policyholder.MaskedMob
                })
                .ToList();

            ConsoleHelper.Table(
                new[] { "CID", "Name", "Email", "Mobile" },
                rows,
                new[] { 8, 22, 22, 14 });
        }
        catch (IPMSException ex)
        {
            ConsoleHelper.Error(ex.Message);
        }

        ConsoleHelper.PressAnyKey();
    }

    private void Update()
    {
        try
        {
            var customerId = ConsoleHelper.PromptInt("Customer ID");

            _service.Get(customerId);

            var mobile = ConsoleHelper.PromptMobile("New Mobile");
            var address = ConsoleHelper.PromptRequired("New Address");

            if (mobile == null)
            {
                return;
            }

            _service.Update(customerId, mobile, address);
            ConsoleHelper.Success("Updated.");
        }
        catch (IPMSException ex)
        {
            ConsoleHelper.Error(ex.Message);
        }

        ConsoleHelper.PressAnyKey();
    }

    private void Deactivate()
    {
        try
        {
            var customerId = ConsoleHelper.PromptInt("Customer ID");
            var policyholder = _service.Get(customerId);

            if (ConsoleHelper.Confirm($"Deactivate {policyholder.FullName}?"))
            {
                _service.Deactivate(customerId);
                ConsoleHelper.Success("Deactivated.");
            }
        }
        catch (IPMSException ex)
        {
            ConsoleHelper.Error(ex.Message);
        }

        ConsoleHelper.PressAnyKey();
    }

    private void Delete()
    {
        try
        {
            var customerId = ConsoleHelper.PromptInt("Customer ID");
            var policyholder = _service.Get(customerId);

            if (ConsoleHelper.ConfirmDelete(policyholder.FullName))
            {
                _service.Delete(customerId);
                ConsoleHelper.Success("Deleted.");
            }
        }
        catch (IPMSException ex)
        {
            ConsoleHelper.Error(ex.Message);
        }

        ConsoleHelper.PressAnyKey();
    }

    private void SubmitKyc()
    {
        ConsoleHelper.Banner("Submit KYC");

        try
        {
            var customerId = ConsoleHelper.PromptInt("Customer ID");
            var aadhaar = ConsoleHelper.PromptAadhaar("Aadhaar");
            var pan = ConsoleHelper.PromptPAN("PAN");
            var bankAccount = ConsoleHelper.PromptRequired("Bank Account");
            var street = ConsoleHelper.PromptRequired("Street");
            var city = ConsoleHelper.PromptRequired("City");
            var state = ConsoleHelper.PromptRequired("State");
            var pinCode = ConsoleHelper.PromptRequired("Pin Code");

            if (aadhaar == null || pan == null)
            {
                return;
            }

            var kycId = _service.SubmitKyc(
                customerId,
                aadhaar,
                pan,
                bankAccount,
                street,
                city,
                state,
                pinCode);

            ConsoleHelper.Success($"KYC submitted. KYC ID:{kycId}");
        }
        catch (IPMSException ex)
        {
            ConsoleHelper.Error(ex.Message);
        }

        ConsoleHelper.PressAnyKey();
    }

    private void VerifyKyc()
    {
        try
        {
            var kycId = ConsoleHelper.PromptInt("KYC ID");

            _service.VerifyKyc(kycId);
            ConsoleHelper.Success("KYC verified.");
        }
        catch (IPMSException ex)
        {
            ConsoleHelper.Error(ex.Message);
        }

        ConsoleHelper.PressAnyKey();
    }

    private void ViewKyc()
    {
        try
        {
            var customerId = ConsoleHelper.PromptInt("Customer ID");
            var kyc = _service.GetKyc(customerId);

            if (kyc == null)
            {
                ConsoleHelper.Info("No KYC found.");
                ConsoleHelper.PressAnyKey();
                return;
            }

            ConsoleHelper.Banner($"KYC-{kyc.KycId}");
            Console.WriteLine($"  Aadhaar : {ConsoleHelper.MaskPII(kyc.Aadhaar)}");
            Console.WriteLine($"  PAN     : {ConsoleHelper.MaskPII(kyc.Pan)}");
            Console.WriteLine($"  City    : {kyc.City}");
            Console.WriteLine($"  Status  : {(kyc.IsVerified ? kyc.VerifiedAt?.ToString("dd MMM yyyy") : "Pending")}");
        }
        catch (IPMSException ex)
        {
            ConsoleHelper.Error(ex.Message);
        }

        ConsoleHelper.PressAnyKey();
    }

    private void PendingKyc()
    {
        var rows = _service
            .PendingKyc()
            .Select(kyc => new[]
            {
                kyc.KycId.ToString(),
                kyc.CustomerId.ToString(),
                kyc.City,
                kyc.State
            })
            .ToList();

        ConsoleHelper.Table(
            new[] { "KYC ID", "CID", "City", "State" },
            rows,
            new[] { 10, 10, 20, 20 });

        ConsoleHelper.PressAnyKey();
    }
}

public class CustomerMenu : PolicyholderMenu
{
    public CustomerMenu(PolicyholderService service)
        : base(service)
    {
    }
}

public class KycMenu : PolicyholderMenu
{
    public KycMenu(PolicyholderService service)
        : base(service)
    {
    }
}
