using System.ComponentModel.DataAnnotations;

namespace StudyAbroad.Models;

public class StudyProgram
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = "";

    [Required]
    [Display(Name = "Degree level")]
    public string DegreeLevel { get; set; } = "Masters"; // Bachelors | Masters | PhD

    public ICollection<Requirement> Requirements { get; set; } = new List<Requirement>();
}
