using System.ComponentModel.DataAnnotations;

namespace StudyAbroad.Models;

public class University
{
    public int Id { get; set; }

    [Required, StringLength(160)]
    public string Name { get; set; } = "";

    [Required]
    public int CountryId { get; set; }
    public Country? Country { get; set; }

    [Required, StringLength(80)]
    public string City { get; set; } = "";

    [Display(Name = "World ranking (approx.)")]
    public int? WorldRanking { get; set; }

    [StringLength(300)]
    public string? Website { get; set; }

    [StringLength(600)]
    public string? Description { get; set; }

    public ICollection<Requirement> Requirements { get; set; } = new List<Requirement>();
}
