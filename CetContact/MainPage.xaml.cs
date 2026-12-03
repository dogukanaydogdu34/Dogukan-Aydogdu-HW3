using CetContact.Services;
using CetContact.ViewModels;

namespace CetContact;

public partial class MainPage : ContentPage
{
    private readonly ContactViewModel _viewModel;
    private bool _restoringPhoneText;

    public MainPage(ContactViewModel viewModel)
    {
        _viewModel = viewModel;
        try
        {
            InitializeComponent();
            BindingContext = viewModel;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            Content = new Label { Text = "The contacts page could not be loaded. Please restart the app.", Margin = 20 };
        }
    }

    private void OnPhoneTextChanged(object? sender, TextChangedEventArgs e)
    {
        bool ownsRestoreGuard = false;
        try
        {
            if (_restoringPhoneText || sender is not Entry entry) return;
            string text = e.NewTextValue ?? string.Empty;
            if (text.Length == 0 || ContactValidator.IsAsciiDigitsOnly(text)) return;

            _restoringPhoneText = true;
            ownsRestoreGuard = true;
            string previous = e.OldTextValue ?? string.Empty;
            string restored = previous.Length == 0 || ContactValidator.IsAsciiDigitsOnly(previous)
                ? previous : string.Empty;
            entry.Text = restored;
            if (entry.BindingContext is PhoneDraftItem draft)
            {
                draft.Number = restored;
                draft.InputWarning = "Only digits 0-9 are allowed. Spaces and symbols were rejected.";
            }
        }
        catch (Exception ex)
        {
            _viewModel.ReportError("Phone input", ex);
        }
        finally
        {
            if (ownsRestoreGuard)
                _restoringPhoneText = false;
        }
    }

    protected override async void OnAppearing()
    {
        try
        {
            base.OnAppearing();
            await _viewModel.InitializeAsync();
        }
        catch (Exception ex)
        {
            _viewModel.ReportError("Page loading", ex);
        }
    }
}
