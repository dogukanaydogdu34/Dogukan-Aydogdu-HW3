using System.Collections.ObjectModel;
using SQLite;

namespace CetContact.Models;

[Table("Contact")]
public class PhoneContact
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [MaxLength(100)]
    public string? Name { get; set; }

    [MaxLength(100)]
    public string? PhoneNumber { get; set; }

    [MaxLength(200)]
    public string? Email { get; set; }

    [Ignore]
    public ObservableCollection<ContactPhoneNumber> PhoneNumbers { get; set; } = [];

    [Ignore]
    public string PhoneNumbersSummary => PhoneNumbers.Count > 0
        ? string.Join(" | ", PhoneNumbers.Select(p => $"{p.Label}: {p.Number}"))
        : (!string.IsNullOrWhiteSpace(PhoneNumber) ? PhoneNumber : "No phone numbers");
}

[Table("ContactPhoneNumber")]
public class ContactPhoneNumber
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int ContactId { get; set; }

    [MaxLength(40)]
    public string Label { get; set; } = "Mobile";

    [MaxLength(50)]
    public string Number { get; set; } = string.Empty;
}
