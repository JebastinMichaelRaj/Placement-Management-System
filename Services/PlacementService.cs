namespace PlacementManagement.Services;

public interface IPlacementService
{
    Task<ServiceResult> SaveOutcomeAsync(PlacementRecordViewModel model, int userId);
}

public class PlacementService : IPlacementService
{
    private readonly IApplicationRepository _applications;
    private readonly IPlacementRepository _placements;
    private readonly ILogger<PlacementService> _logger;

    public PlacementService(IApplicationRepository applications, IPlacementRepository placements, ILogger<PlacementService> logger)
    {
        _applications = applications; _placements = placements; _logger = logger;
    }

    public async Task<ServiceResult> SaveOutcomeAsync(PlacementRecordViewModel model, int userId)
    {
        var app = await _applications.GetByIdAsync(model.ApplicationId);
        if (app == null) return ServiceResult.Fail("Application not found.");

        if (app.Status != model.Outcome && !ApplicationStatus.CanTransition(app.Status, model.Outcome))
            return ServiceResult.Fail($"An application in '{app.Status}' status cannot be changed to '{model.Outcome}'.");

        var selected = model.Outcome == ApplicationStatus.Selected;
        var record = new PlacementRecord
        {
            ApplicationId = model.ApplicationId,
            Outcome = model.Outcome,
            PackageLpa = selected ? model.PackageLpa : null,
            JoiningDate = selected ? model.JoiningDate : null,
            Remarks = model.Remarks?.Trim()
        };

        try
        {
            await _placements.SaveOutcomeAsync(record, userId);
        }
        catch (InvalidOperationException ex)
        {
            return ServiceResult.Fail(ex.Message);
        }

        _logger.LogInformation("Placement outcome {Outcome} recorded for application {ApplicationId} by user {UserId}", model.Outcome, model.ApplicationId, userId);
        return ServiceResult.Ok(model.ApplicationId);
    }
}
