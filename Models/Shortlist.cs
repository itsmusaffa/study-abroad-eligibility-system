namespace StudyAbroad.Models;

public class Shortlist
{
    public int Id { get; set; }

    [System.ComponentModel.DataAnnotations.Required]
    public string UserId { get; set; } = "";

    [System.ComponentModel.DataAnnotations.Required]
    public int RequirementId { get; set; }
    public Requirement? Requirement { get; set; }

    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}
