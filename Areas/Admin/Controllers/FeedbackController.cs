namespace PlacementManagement.Areas.Admin.Controllers;

/// <summary>Feedback moderation is restricted to the Admin role.</summary>
[Area("Admin"), Authorize(Roles = AppRoles.Admin)]
public class FeedbackController : Controller
{
    private readonly IFeedbackRepository _feedback;
    private readonly IFeedbackService _service;
    private readonly ILookupService _lookups;

    public FeedbackController(IFeedbackRepository feedback, IFeedbackService service, ILookupService lookups)
    {
        _feedback = feedback; _service = service; _lookups = lookups;
    }

    public async Task<IActionResult> Index(FeedbackFilter filter)
    {
        // Default queue = pending items. A literal empty "Status" in the query (All) is respected.
        if (!Request.Query.ContainsKey(nameof(FeedbackFilter.Status))) filter.Status = FeedbackStatus.Pending;

        var result = await _feedback.SearchAsync(filter);
        ViewBag.Companies = await _lookups.CompaniesAsync(filter.CompanyId, activeOnly: false);
        ViewBag.Statuses = _lookups.FeedbackStatuses(filter.Status);
        return View(new ListViewModel<FeedbackFilter, Feedback> { Filter = filter, Result = result });
    }

    [HttpPost]
    public async Task<IActionResult> Moderate(int id, string decision, string? note)
    {
        var result = await _service.ModerateAsync(id, decision, User.GetUserId(), note);
        if (result.Succeeded) TempData["Success"] = $"Feedback {decision.ToLowerInvariant()}.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Index));
    }
}
