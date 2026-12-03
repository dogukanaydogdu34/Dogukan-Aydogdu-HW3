using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CetContact.Data;
using CetContact.Models;
using CetContact.Services;

namespace CetContact.ViewModels;

public partial class PhoneDraftItem : ObservableObject
{
    [ObservableProperty]
    public partial string Label { get; set; } = "Mobile";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ValidationMessage))]
    [NotifyPropertyChangedFor(nameof(HasValidationError))]
    public partial string Number { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ValidationMessage))]
    [NotifyPropertyChangedFor(nameof(HasValidationError))]
    public partial string InputWarning { get; set; } = string.Empty;

    public string ValidationMessage => !string.IsNullOrEmpty(InputWarning)
        ? InputWarning
        : string.IsNullOrEmpty(Number) || ContactValidator.IsAsciiDigitsOnly(Number)
            ? string.Empty
            : "Only digits 0-9 are allowed. Spaces and symbols are not accepted.";

    public bool HasValidationError => !string.IsNullOrEmpty(ValidationMessage);

    partial void OnNumberChanged(string value)
    {
        try
        {
            InputWarning = string.Empty;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Phone input error: {ex}");
        }
    }
}

public partial class ContactViewModel : ObservableObject
{
    private readonly CetContactDatabase _database;
    private readonly List<PhoneContact> _allContacts = [];
    private int? _editingContactId;
    private bool _isFiltering;
    private bool _isInitialized;
    private bool _isInitializing;

    public ContactViewModel(CetContactDatabase database)
    {
        _database = database;
        ResetPhoneDrafts();
    }

    public ObservableCollection<PhoneContact> Contacts { get; } = [];
    public ObservableCollection<PhoneDraftItem> PhoneDrafts { get; } = [];

    [ObservableProperty]
    public partial string SearchQuery { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NameError))]
    [NotifyPropertyChangedFor(nameof(HasNameError))]
    public partial string Name { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EmailError))]
    [NotifyPropertyChangedFor(nameof(HasEmailError))]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    public partial PhoneContact? SelectedContact { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatusMessage))]
    public partial string StatusMessage { get; set; } = string.Empty;

    public bool HasStatusMessage => !string.IsNullOrEmpty(StatusMessage);

    public string SaveButtonText => _editingContactId == null ? "Add" : "Update";

    public string NameError =>
        !string.IsNullOrEmpty(Name) && string.IsNullOrWhiteSpace(Name)
            ? "Name cannot be whitespace only."
            : string.Empty;

    public bool HasNameError => !string.IsNullOrEmpty(NameError);

    public string EmailError =>
        string.IsNullOrWhiteSpace(Email) || ContactValidator.IsValidEmail(Email)
            ? string.Empty
            : "Enter a valid email address (e.g. user@domain.com).";

    public bool HasEmailError => !string.IsNullOrEmpty(EmailError);

    public async Task InitializeAsync()
    {
        if (_isInitialized || _isInitializing) return;

        _isInitializing = true;
        try
        {
            _isInitialized = await LoadContactsAsync();
        }
        catch (Exception ex)
        {
            ReportError("Initialize", ex);
        }
        finally
        {
            _isInitializing = false;
        }
    }

    partial void OnSearchQueryChanged(string value)
    {
        try
        {
            ApplyFilter(value);
        }
        catch (Exception ex)
        {
            ReportError("OnSearchQueryChanged", ex);
        }
    }

    partial void OnSelectedContactChanged(PhoneContact? value)
    {
        try
        {
            if (_isFiltering)
                return;

            if (value == null)
            {
                _editingContactId = null;
                OnPropertyChanged(nameof(SaveButtonText));
                Name = string.Empty;
                Email = string.Empty;
                ResetPhoneDrafts();
                return;
            }

            _editingContactId = value.Id;
            OnPropertyChanged(nameof(SaveButtonText));
            Name = value.Name ?? string.Empty;
            Email = value.Email ?? string.Empty;

            PhoneDrafts.Clear();
            if (value.PhoneNumbers.Count > 0)
            {
                foreach (var p in value.PhoneNumbers)
                {
                    PhoneDrafts.Add(new PhoneDraftItem
                    {
                        Label = string.IsNullOrWhiteSpace(p.Label) ? "Mobile" : p.Label,
                        Number = p.Number
                    });
                }
            }
            else if (!string.IsNullOrWhiteSpace(value.PhoneNumber))
            {
                PhoneDrafts.Add(new PhoneDraftItem
                {
                    Label = "Mobile",
                    Number = value.PhoneNumber
                });
            }
            else
            {
                ResetPhoneDrafts();
            }
        }
        catch (Exception ex)
        {
            ReportError("OnSelectedContactChanged", ex);
        }
    }

    private void ResetPhoneDrafts()
    {
        try
        {
            PhoneDrafts.Clear();
            PhoneDrafts.Add(new PhoneDraftItem { Label = "Mobile", Number = string.Empty });
        }
        catch (Exception ex)
        {
            ReportError("ResetPhoneDrafts", ex);
        }
    }

    [RelayCommand]
    private void AddPhoneField()
    {
        try
        {
            PhoneDrafts.Add(new PhoneDraftItem { Label = "Mobile", Number = string.Empty });
        }
        catch (Exception ex)
        {
            ReportError("AddPhoneField", ex);
        }
    }

    [RelayCommand]
    private void RemovePhoneField(PhoneDraftItem? item)
    {
        try
        {
            if (item == null) return;

            if (PhoneDrafts.Count > 1)
            {
                PhoneDrafts.Remove(item);
            }
            else
            {
                item.Number = string.Empty;
            }
        }
        catch (Exception ex)
        {
            ReportError("RemovePhoneField", ex);
        }
    }

    private async Task<bool> LoadContactsAsync()
    {
        try
        {
            var contacts = _database.GetAll();
            _allContacts.Clear();
            _allContacts.AddRange(contacts);
            ApplyFilter(SearchQuery);
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"LoadContactsAsync error: {ex}");
            await ShowAlertAsync("Database error", "Contacts could not be loaded. Use Reload to try again.");
            return false;
        }
    }

    private static string NormalizeDigits(string? input)
    {
        try
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            return new string(input.Where(c => c >= '0' && c <= '9').ToArray());
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("The phone search could not be processed.", ex);
        }
    }

    private void ApplyFilter(string? query)
    {
        _isFiltering = true;
        try
        {
            string trimmed = (query ?? string.Empty).Trim();
            Contacts.Clear();

            if (string.IsNullOrEmpty(trimmed))
            {
                foreach (var c in _allContacts)
                    Contacts.Add(c);
            }
            else
            {
                string lower = trimmed.ToLowerInvariant();
                string normalizedQueryDigits = NormalizeDigits(trimmed);

                var filtered = _allContacts.Where(c =>
                {
                    bool nameMatch = !string.IsNullOrWhiteSpace(c.Name)
                                     && c.Name.ToLowerInvariant().Contains(lower);
                    bool emailMatch = !string.IsNullOrWhiteSpace(c.Email)
                                      && c.Email.ToLowerInvariant().Contains(lower);

                    bool legacyPhoneMatch = !string.IsNullOrWhiteSpace(c.PhoneNumber)
                        && (c.PhoneNumber.Contains(trimmed)
                            || (!string.IsNullOrEmpty(normalizedQueryDigits)
                                && NormalizeDigits(c.PhoneNumber).Contains(normalizedQueryDigits)));

                    bool multiPhoneMatch = c.PhoneNumbers.Any(p =>
                        !string.IsNullOrWhiteSpace(p.Number)
                        && (p.Number.Contains(trimmed)
                            || (!string.IsNullOrEmpty(normalizedQueryDigits)
                                && NormalizeDigits(p.Number).Contains(normalizedQueryDigits))));

                    return nameMatch || emailMatch || legacyPhoneMatch || multiPhoneMatch;
                });

                foreach (var match in filtered)
                    Contacts.Add(match);
            }

            SelectedContact = _editingContactId.HasValue
                ? Contacts.FirstOrDefault(c => c.Id == _editingContactId.Value)
                : null;
        }
        catch (Exception ex)
        {
            ReportError("Search", ex);
        }
        finally
        {
            _isFiltering = false;
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            var draftTuples = PhoneDrafts.Select(d => (d.Label, d.Number));
            var (isValid, errorMessage) = ContactValidator.Validate(Name, Email, draftTuples);

            if (!isValid)
            {
                await ShowAlertAsync("Validation warning", errorMessage);
                return;
            }

            string cleanName = Name.Trim();
            string cleanEmail = Email.Trim();

            var validPhoneEntities = PhoneDrafts
                .Where(d => !string.IsNullOrWhiteSpace(d.Number))
                .Select(d => new ContactPhoneNumber
                {
                    Label = string.IsNullOrWhiteSpace(d.Label) ? "Mobile" : d.Label.Trim(),
                    Number = d.Number.Trim()
                })
                .ToList();

            if (_editingContactId == null)
            {
                var newContact = new PhoneContact
                {
                    Name = cleanName,
                    Email = cleanEmail
                };
                _database.AddContact(newContact, validPhoneEntities);
            }
            else
            {
                var updatedContact = new PhoneContact
                {
                    Id = _editingContactId.Value,
                    Name = cleanName,
                    Email = cleanEmail
                };
                _database.Update(updatedContact, validPhoneEntities);
            }

            Clear();
            await LoadContactsAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"SaveAsync error: {ex}");
            await ShowAlertAsync("Save error", "The contact could not be saved. Please try again.");
        }
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        try
        {
            int? targetId = _editingContactId ?? SelectedContact?.Id;
            if (targetId == null)
            {
                await ShowAlertAsync("Select a contact", "Please select a contact to delete.");
                return;
            }

            string displayName = string.IsNullOrWhiteSpace(Name) ? "This contact" : $"'{Name.Trim()}'";
            bool confirmed = await ShowConfirmAsync(
                "Confirm deletion",
                $"Are you sure you want to delete {displayName}?");

            if (!confirmed)
                return;

            _database.Delete(targetId.Value);
            Clear();
            await LoadContactsAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"DeleteAsync error: {ex}");
            await ShowAlertAsync("Delete error", "The contact could not be deleted. Please try again.");
        }
    }

    [RelayCommand]
    private void Clear()
    {
        try
        {
            _editingContactId = null;
            OnPropertyChanged(nameof(SaveButtonText));
            if (SelectedContact != null)
            {
                SelectedContact = null;
            }
            else
            {
                Name = string.Empty;
                Email = string.Empty;
                ResetPhoneDrafts();
            }
        }
        catch (Exception ex)
        {
            ReportError("Clear", ex);
        }
    }

    [RelayCommand]
    private async Task ReloadAsync()
    {
        try
        {
            StatusMessage = string.Empty;
            _isInitialized = await LoadContactsAsync();
        }
        catch (Exception ex)
        {
            ReportError("Reload", ex);
        }
    }

    public void ReportError(string operation, Exception exception)
    {
        System.Diagnostics.Debug.WriteLine($"{operation}: {exception}");
        try
        {
            StatusMessage = "The action could not be completed. Please try again.";
        }
        catch (Exception notificationError)
        {
            System.Diagnostics.Debug.WriteLine(notificationError);
        }
    }

    private static Page? GetActivePage()
    {
        return Application.Current?.Windows.FirstOrDefault()?.Page;
    }

    private static async Task ShowAlertAsync(string title, string message)
    {
        try
        {
            if (GetActivePage() is Page page)
            {
                await page.DisplayAlertAsync(title, message, "OK");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"ShowAlertAsync error: {ex}");
        }
    }

    private static async Task<bool> ShowConfirmAsync(string title, string message)
    {
        try
        {
            if (GetActivePage() is Page page)
            {
                return await page.DisplayAlertAsync(title, message, "Yes", "No");
            }
            return false;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"ShowConfirmAsync error: {ex}");
            return false;
        }
    }
}
