namespace PlacementManagement.Controllers;

[Authorize(Roles = AppRoles.Student)]
public class FeedbackController : Controller
{
    private readonly IFeedbackRepository _feedback;
    private readonly IFeedbackService _service;

    public FeedbackController(IFeedbackRepository feedback, IFeedbackService service)
    {
        _feedback = feedback; _service = service;
    }

    private int StudentId => User.GetStudentId() ?? throw new InvalidOperationException("Student profile not found for this account.");

    public async Task<IActionResult> Index(FeedbackFilter filter)
    {
        filter.StudentId = StudentId;
        ViewBag.Reviewable = await _feedback.GetReviewableDrivesAsync(StudentId);
        var result = await _feedback.SearchAsync(filter);
        return View(new ListViewModel<FeedbackFilter, Feedback> { Filter = filter, Result = result });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int driveId)
    {
        var drive = (await _feedback.GetReviewableDrivesAsync(StudentId)).FirstOrDefault(d => d.DriveId == driveId);
        if (drive == null)
        {
            TempData["Error"] = "You can only review companies whose drives you attended (once per drive).";
            return RedirectToAction(nameof(Index));
        }
        return View(new FeedbackViewModel { DriveId = driveId, CompanyName = drive.CompanyName, RoleTitle = drive.RoleTitle });
    }

    [HttpPost]
    public async Task<IActionResult> Create(FeedbackViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var drive = (await _feedback.GetReviewableDrivesAsync(StudentId)).FirstOrDefault(d => d.DriveId == model.DriveId);
            model.CompanyName = drive?.CompanyName ?? ""; model.RoleTitle = drive?.RoleTitle ?? "";
            return View(model);
        }

        var result = await _service.SubmitAsync(model, StudentId);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }
        TempData["Success"] = "Thanks! Your review was submitted and awaits moderation.";
        return RedirectToAction(nameof(Index));
    }
}
