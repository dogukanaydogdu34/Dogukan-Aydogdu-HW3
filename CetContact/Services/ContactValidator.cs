using System.Net.Mail;

namespace CetContact.Services;

public static class ContactValidator
{
    public static bool IsAsciiDigitsOnly(string? value)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;

            foreach (char ch in value)
            {
                if (ch < '0' || ch > '9')
                    return false;
            }
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            return false;
        }
    }

    public static bool IsValidEmail(string? email)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            string trimmed = email.Trim();
            int atIndex = trimmed.IndexOf('@');
            int lastDotIndex = trimmed.LastIndexOf('.');

            if (atIndex <= 0 || lastDotIndex <= atIndex + 1 || lastDotIndex >= trimmed.Length - 1)
                return false;

            if (trimmed.Contains(' '))
                return false;

            var mailAddress = new MailAddress(trimmed);
            return string.Equals(mailAddress.Address, trimmed, StringComparison.Ordinal);
        }
        catch (FormatException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            return false;
        }
    }

    public static (bool IsValid, string Message) Validate(
        string? name,
        string? email,
        IEnumerable<(string Label, string Number)> phones)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(name))
                return (false, "Please enter a name.");

            if (!IsValidEmail(email))
                return (false, "Please enter a valid email address (e.g. user@domain.com).");

            var phoneList = phones?.ToList() ?? [];
            var nonEmptyPhones = phoneList.Where(p => !string.IsNullOrWhiteSpace(p.Number)).ToList();

            if (nonEmptyPhones.Count == 0)
                return (false, "Please enter at least one phone number.");

            if (nonEmptyPhones.Any(p => !IsAsciiDigitsOnly(p.Number)))
                return (false, "Phone numbers must contain digits 0-9 only.");

            return (true, string.Empty);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            return (false, "The input could not be validated. Please check the fields and try again.");
        }
    }
}
