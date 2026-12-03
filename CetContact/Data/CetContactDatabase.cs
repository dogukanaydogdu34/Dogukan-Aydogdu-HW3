using CetContact.Models;
using SQLite;

namespace CetContact.Data;

public class CetContactDatabase
{
    private SQLiteConnection? _db;
    private readonly string _dbPath;

    public CetContactDatabase(string? databasePath = null)
    {
        try
        {
            _dbPath = databasePath ?? Path.Combine(FileSystem.AppDataDirectory, "contacts.db3");
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("The contacts database location could not be determined.", ex);
        }
    }

    private SQLiteConnection GetConnection()
    {
        try
        {
            if (_db == null)
            {
                _db = new SQLiteConnection(_dbPath);
                _db.CreateTable<PhoneContact>();
                _db.CreateTable<ContactPhoneNumber>();
            }
            return _db;
        }
        catch (Exception ex)
        {
            _db = null;
            throw new InvalidOperationException($"Database could not be opened: {ex.Message}", ex);
        }
    }

    public List<PhoneContact> GetAll()
    {
        try
        {
            var db = GetConnection();

            var contacts = db.Table<PhoneContact>().OrderBy(p => p.Name).ToList();
            var allPhones = db.Table<ContactPhoneNumber>().ToList();
            var phonesByContact = allPhones.GroupBy(p => p.ContactId)
                                           .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var contact in contacts)
            {
                contact.PhoneNumbers.Clear();
                if (phonesByContact.TryGetValue(contact.Id, out var cPhones))
                {
                    foreach (var ph in cPhones)
                        contact.PhoneNumbers.Add(ph);
                }
                else if (!string.IsNullOrWhiteSpace(contact.PhoneNumber))
                {
                    contact.PhoneNumbers.Add(new ContactPhoneNumber
                    {
                        ContactId = contact.Id,
                        Label = "Mobile",
                        Number = contact.PhoneNumber
                    });
                }
            }

            return contacts;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to load contacts from database: {ex.Message}", ex);
        }
    }

    public int AddContact(PhoneContact contact, IEnumerable<ContactPhoneNumber> phones)
    {
        try
        {
            var db = GetConnection();
            var phoneList = phones?.ToList() ?? [];
            contact.PhoneNumber = phoneList.FirstOrDefault()?.Number ?? string.Empty;

            db.RunInTransaction(() =>
            {
                int inserted = db.Insert(contact);
                if (inserted <= 0 || contact.Id <= 0)
                    throw new InvalidOperationException("Contact record could not be inserted.");

                foreach (var phone in phoneList)
                {
                    phone.Id = 0;
                    phone.ContactId = contact.Id;
                    db.Insert(phone);
                }
            });

            return contact.Id;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to add contact: {ex.Message}", ex);
        }
    }

    public void Update(PhoneContact contact, IEnumerable<ContactPhoneNumber> phones)
    {
        try
        {
            var db = GetConnection();
            var phoneList = phones?.ToList() ?? [];
            contact.PhoneNumber = phoneList.FirstOrDefault()?.Number ?? string.Empty;

            db.RunInTransaction(() =>
            {
                int updated = db.Update(contact);
                if (updated <= 0)
                    throw new InvalidOperationException("Contact record was not updated.");

                db.Table<ContactPhoneNumber>().Delete(p => p.ContactId == contact.Id);
                foreach (var phone in phoneList)
                {
                    phone.Id = 0;
                    phone.ContactId = contact.Id;
                    db.Insert(phone);
                }
            });
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to update contact: {ex.Message}", ex);
        }
    }

    public void Delete(int id)
    {
        try
        {
            var db = GetConnection();

            db.RunInTransaction(() =>
            {
                db.Table<ContactPhoneNumber>().Delete(p => p.ContactId == id);
                int deleted = db.Delete<PhoneContact>(id);
                if (deleted <= 0)
                    throw new InvalidOperationException("Contact record was not deleted.");
            });
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to delete contact: {ex.Message}", ex);
        }
    }
}
