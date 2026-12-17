using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyAbroad.Models.ViewModels;
using StudyAbroad.Services;

namespace StudyAbroad.Controllers;

[Authorize]
public class TestPrepController : Controller
{
    private readonly TestPrepService _prep = new();

    // ---------- IELTS band calculator ----------
    [HttpGet]
    public IActionResult Index() => View(new IeltsCalculatorVm());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Index(IeltsCalculatorVm vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var result = _prep.ComputeIelts(
            vm.ListeningRaw, vm.ReadingRaw, vm.WritingBand, vm.SpeakingBand);

        vm.Result = result;
        return View(vm);
    }

    // ---------- TOEFL score calculator ----------
    [HttpGet]
    public IActionResult Toefl() => View(new ToeflCalculatorVm());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Toefl(ToeflCalculatorVm vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var result = _prep.ComputeToefl(
            vm.Reading, vm.Listening, vm.Speaking, vm.Writing);

        vm.Result = result;
        return View(vm);
    }

    // ---------- Study plan generator ----------
    [HttpGet]
    public IActionResult Plan() => View(new StudyPlanVm());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Plan(StudyPlanVm vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var kind = vm.TestKind == "TOEFL" ? TestKind.Toefl : TestKind.Ielts;
        var plan = _prep.BuildPlan(kind, vm.CurrentScore, vm.TargetScore);
        vm.Plan = plan;
        return View(vm);
    }
}
