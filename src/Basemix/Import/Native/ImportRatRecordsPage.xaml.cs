using Basemix.Services;
using Basemix.Shared;

namespace Basemix.Import.Native;

public partial class ImportRatRecordsPage : ContentPage
{
    private ImportRatRecordsViewModel? viewModel;

    public ImportRatRecordsPage()
    {
        this.InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (this.viewModel == null)
        {
            this.viewModel = ServiceHelper.GetRequiredService<ImportRatRecordsViewModel>();
            await this.viewModel.InitializeAsync();
        }

        this.Refresh();
    }

    private void Refresh()
    {
        if (this.viewModel == null)
        {
            return;
        }

        var vm = this.viewModel;
        this.LoadErrorLabel.Text = vm.LoadError;
        this.LoadErrorLabel.IsVisible = !string.IsNullOrEmpty(vm.LoadError);

        var validation = vm.ValidationResult;
        this.SummarySection.IsVisible = validation != null;
        if (validation != null)
        {
            this.RatsCountLabel.Text = $"{validation.NumberOfRatsToAdd}";
            this.LittersCountLabel.Text = $"{validation.NumberOfLittersToAdd}";
            this.OwnersCountLabel.Text = $"{validation.NumberOfOwnersToAdd}";
            this.ProblemsSection.IsVisible = validation.Problems.Any();
            this.ProblemsHeader.IsVisible = validation.Problems.Any();
            this.ProblemsHeader.Text = $"The following {validation.Problems.Count} problems were noted:";
        }

        this.ProblemsList.BindingContext = null;
        this.ProblemsList.BindingContext = vm;

        this.ImportSection.IsVisible = vm.LoadedData != null;
    }

    private async void OnLoadClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null)
        {
            return;
        }

        await this.viewModel.LoadSpreadsheet();
        this.Refresh();
    }

    private async void OnImportClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null || this.viewModel.LoadedData == null)
        {
            return;
        }

        this.ImportButton.IsEnabled = false;
        this.LoadErrorLabel.IsVisible = false;
        this.viewModel.OwnerName = this.OwnerNameEntry.Text;
        var imported = false;
        try
        {
            await this.viewModel.Import();
            imported = this.viewModel.Imported;
        }
        catch (Exception ex)
        {
            this.LoadErrorLabel.Text = $"Import failed: {ex.Message}";
            this.LoadErrorLabel.IsVisible = true;
        }
        finally
        {
            this.ImportButton.IsEnabled = true;
        }

        this.Refresh();
        if (imported)
        {
            await ServiceHelper.GetRequiredService<IUserMessageService>().ShowSuccessAsync("Import complete.");
        }
    }
}
