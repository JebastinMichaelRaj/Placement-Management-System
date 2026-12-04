namespace PlacementManagement.Services;

public interface ILookupService
{
    Task<SelectList> CompaniesAsync(int? selected = null, bool activeOnly = true);
    SelectList Branches(string? selected = null);
    SelectList ApplicationStatuses(string? selected = null);
    SelectList DriveStatuses(string? selected = null);
    SelectList FeedbackStatuses(string? selected = null);
}

public class LookupService : ILookupService
{
    private readonly ICompanyRepository _companies;
    public LookupService(ICompanyRepository companies) => _companies = companies;

    public async Task<SelectList> CompaniesAsync(int? selected = null, bool activeOnly = true) =>
        new SelectList(await _companies.GetAllAsync(activeOnly), nameof(Company.CompanyId), nameof(Company.Name), selected);

    public SelectList Branches(string? selected = null) => new SelectList(Lookups.Branches, selected);
    public SelectList ApplicationStatuses(string? selected = null) => new SelectList(ApplicationStatus.All, selected);
    public SelectList DriveStatuses(string? selected = null) => new SelectList(Lookups.DriveStatuses, selected);
    public SelectList FeedbackStatuses(string? selected = null) => new SelectList(FeedbackStatus.All, selected);
}
