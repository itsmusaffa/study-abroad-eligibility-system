using System.ComponentModel.DataAnnotations;

namespace StudyAbroad.Models;

public class Country
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    public string Name { get; set; } = "";

    [Required, StringLength(8)]
    public string Code { get; set; } = ""; // ISO-ish, e.g. US, GB, CA

    [StringLength(16)]
    public string FlagEmoji { get; set; } = "";

    [StringLength(40)]
    public string Currency { get; set; } = "USD";

    [Display(Name = "Visa requirements")]
    public string VisaRequirements { get; set; } = "";

    [Display(Name = "Required funds for visa (USD)")]
    [Range(0, 10_000_000)]
    public decimal RequiredFundsUsd { get; set; }

    [Display(Name = "Minimum IELTS for visa")]
    [Range(0, 9)]
    public double MinLanguageScore { get; set; }

    [Display(Name = "Living cost per year (USD)")]
    [Range(0, 1_000_000)]
    public decimal LivingCostPerYearUsd { get; set; }

    [Display(Name = "Visa fee (USD, one-time)")]
    [Range(0, 100_000)]
    public decimal VisaFeeUsd { get; set; }

    [Display(Name = "Work rights")]
    public string? WorkRights { get; set; }

    [Display(Name = "Scholarships note")]
    public string? ScholarshipsNote { get; set; }

    public ICollection<University> Universities { get; set; } = new List<University>();
    public ICollection<CountryDocument> Documents { get; set; } = new List<CountryDocument>();
}

public class CountryDocument
{
    public int Id { get; set; }

    [Required]
    public int CountryId { get; set; }
    public Country? Country { get; set; }

    [Required, StringLength(160)]
    public string Name { get; set; } = "";

    public bool IsRequired { get; set; } = true;
}
