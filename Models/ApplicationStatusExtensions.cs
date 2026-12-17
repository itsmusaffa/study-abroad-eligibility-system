using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace StudyAbroad.Models;

public static class ApplicationStatusExtensions
{
    public static string Label(this ApplicationStatus status) => status switch
    {
        ApplicationStatus.Planning => "Planning",
        ApplicationStatus.PreparingDocuments => "Preparing Documents",
        ApplicationStatus.Applied => "Applied",
        ApplicationStatus.AwaitingDecision => "Awaiting Decision",
        ApplicationStatus.OfferReceived => "Offer Received",
        ApplicationStatus.VisaProcessing => "Visa Processing",
        ApplicationStatus.Completed => "Completed",
        _ => status.ToString()
    };

    public static string BadgeClass(this ApplicationStatus status) => status switch
    {
        ApplicationStatus.Planning => "badge-soft-slate",
        ApplicationStatus.PreparingDocuments => "badge-soft-amber",
        ApplicationStatus.Applied => "badge-soft-blue",
        ApplicationStatus.AwaitingDecision => "badge-soft-violet",
        ApplicationStatus.OfferReceived => "badge-soft-green",
        ApplicationStatus.VisaProcessing => "badge-soft-sky",
        ApplicationStatus.Completed => "badge-soft-green",
        _ => "badge-soft-slate"
    };
}
