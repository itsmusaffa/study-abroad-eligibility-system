using StudyAbroad.Models;

namespace StudyAbroad.Services;

/// <summary>Builds the default document checklist for a new application.</summary>
public static class DocumentCatalog
{
    private static readonly string[] CommonDocuments =
    {
        "Valid passport (at least 6 months validity)",
        "Passport-size photographs",
        "Academic transcripts (all degrees)",
        "Degree completion certificate",
        "Statement of Purpose (SOP)",
        "Letters of Recommendation (2)",
        "Curriculum Vitae / Resume",
        "English test score report (IELTS/TOEFL)",
        "Bank statement / financial solvency proof",
        "Visa application form & fee receipt"
    };

    public static List<string> BuildChecklist(Country country)
    {
        var docs = new List<string>(CommonDocuments);
        if (country?.Documents != null)
        {
            docs.AddRange(country.Documents.Select(d => d.Name));
        }
        return docs.Distinct().ToList();
    }
}
