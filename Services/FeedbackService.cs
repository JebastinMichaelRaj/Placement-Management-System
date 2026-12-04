namespace PlacementManagement.Services;

public interface IFeedbackService
{
    Task<ServiceResult> SubmitAsync(FeedbackViewModel model, int studentId);
    Task<ServiceResult> ModerateAsync(int feedbackId, string decision, int userId, string? note);
}

public class FeedbackService : IFeedbackService
{
    private readonly IFeedbackRepository _feedback;
    private readonly ILogger<FeedbackService> _logger;

    public FeedbackService(IFeedbackRepository feedback, ILogger<FeedbackService> logger)
    {
        _feedback = feedback; _logger = logger;
    }

    public async Task<ServiceResult> SubmitAsync(FeedbackViewModel model, int studentId)
    {
        var reviewable = await _feedback.GetReviewableDrivesAsync(studentId);
        var drive = reviewable.FirstOrDefault(d => d.DriveId == model.DriveId);
        if (drive == null)
            return ServiceResult.Fail("You can only review companies whose drives you attended, and only once per drive.");

        try
        {
            var id = await _feedback.CreateAsync(new Feedback
            {
                CompanyId = drive.CompanyId, DriveId = drive.DriveId, StudentId = studentId,
                Rating = model.Rating!.Value, Review = model.Review.Trim()
            });
            return ServiceResult.Ok(id);
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            return ServiceResult.Fail("You have already reviewed this drive.");
        }
    }

    public async Task<ServiceResult> ModerateAsync(int feedbackId, string decision, int userId, string? note)
    {
        if (decision != FeedbackStatus.Approved && decision != FeedbackStatus.Rejected)
            return ServiceResult.Fail("Invalid moderation decision.");
        if (await _feedback.GetByIdAsync(feedbackId) == null)
            return ServiceResult.Fail("Feedback not found.");

        await _feedback.ModerateAsync(feedbackId, decision, userId, note?.Trim());
        _logger.LogInformation("Feedback {FeedbackId} {Decision} by user {UserId}", feedbackId, decision, userId);
        return ServiceResult.Ok(feedbackId);
    }
}
