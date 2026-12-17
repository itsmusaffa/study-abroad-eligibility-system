using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyAbroad.Data;
using StudyAbroad.Models;
using StudyAbroad.Models.ViewModels;

namespace StudyAbroad.Controllers;

public class CostController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _config;

    public CostController(ApplicationDbContext db, UserManager<ApplicationUser> userManager, IConfiguration config)
    {
        _db = db;
        _userManager = userManager;
        _config = config;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index(int? requirementId)
    {
        var bdtRate = decimal.TryParse(_config["Currency:BdtRatePerUsd"], out var r) ? r : 122m;
        var userId = _userManager.GetUserId(User);
        var profile = userId == null ? null : await _db.StudentProfiles.FirstOrDefaultAsync(p => p.UserId == userId);

        var requirements = await _db.Requirements
            .Include(x => x.University!).ThenInclude(u => u.Country)
            .Include(x => x.Program)
            .OrderBy(x => x.University!.Country!.Name).ThenBy(x => x.University!.Name).ThenBy(x => x.Program!.Name)
            .ToListAsync();

        var vm = new CostPageViewModel
        {
            Requirements = requirements,
            SelectedRequirementId = requirementId,
            Profile = profile,
            BdtRate = bdtRate
        };

        if (requirementId.HasValue)
        {
            var req = requirements.FirstOrDefault(x => x.Id == requirementId);
            if (req != null)
            {
                vm.Estimate = new CostEstimateViewModel
                {
                    Requirement = req,
                    CountryName = req.University!.Country!.Name,
                    FlagEmoji = req.University.Country.FlagEmoji,
                    TuitionPerYear = req.TuitionPerYearUsd,
                    LivingPerYear = req.University.Country.LivingCostPerYearUsd,
                    VisaFee = req.University.Country.VisaFeeUsd,
                    RequiredFunds = req.University.Country.RequiredFundsUsd,
                    Budget = profile?.AnnualBudgetUsd
                };
            }
        }
        return View(vm);
    }
}
