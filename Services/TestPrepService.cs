namespace StudyAbroad.Services;

public enum TestKind { Ielts = 1, Toefl = 2 }

/// <summary>One converted section result, e.g. Listening 30/40 → band 7.0.</summary>
public sealed class SectionResult
{
    public string Section { get; init; } = string.Empty;
    public decimal Band { get; init; }
    public string Detail { get; init; } = string.Empty; // raw score shown next to the band
}

public sealed class IeltsResult
{
    public required SectionResult Listening { get; init; }
    public required SectionResult Reading { get; init; }
    public required SectionResult Writing { get; init; }
    public required SectionResult Speaking { get; init; }
    public decimal Overall { get; init; }   // official rounding rule applied
    public decimal ExactAverage { get; init; }
    public decimal ToeflEquivalent { get; init; }
    public string RoundingNote { get; init; } = string.Empty;
}

public sealed class ToeflResult
{
    public required SectionResult Reading { get; init; }
    public required SectionResult Listening { get; init; }
    public required SectionResult Speaking { get; init; }
    public required SectionResult Writing { get; init; }
    public int Total { get; init; }
    public decimal IeltsEquivalent { get; init; }
}

public sealed class PlanWeek
{
    public int Week { get; init; }
    public string Theme { get; init; } = string.Empty;
    public List<string> Tasks { get; init; } = new();
}

public sealed class StudyPlan
{
    public TestKind Kind { get; init; }
    public decimal CurrentScore { get; init; }
    public decimal TargetScore { get; init; }
    public decimal Gap { get; init; }
    public int Weeks { get; init; }
    public int HoursPerWeek { get; init; }
    public string Headline { get; init; } = string.Empty;
    public List<string> FocusOrder { get; init; } = new();
    public List<PlanWeek> WeekList { get; set; } = new();
    public List<string> DailyHabits { get; init; } = new();
    public List<string> Resources { get; init; } = new();
    public List<string> Checkpoints { get; init; } = new();
    public string Disclaimer { get; init; } = "Rule-based guidance from your gap, not official IELTS/TOEFL advice. Verify benchmarks on the official test websites.";
}

/// <summary>
/// IELTS/TOEFL band math and a deterministic study-plan generator.
/// Scoring tables are the publicly documented conversions (approximate — test-to-test
/// variation exists, always cross-check the official tables). Stateless.
/// </summary>
public sealed class TestPrepService
{
    // ---------- IELTS raw (0-40) → band. Academic reading differs from Listening. ----------
    // Each row: (minimum raw, band). First match wins.
    private static readonly (int MinRaw, decimal Band)[] ListeningTable =
    {
        (39, 9m), (37, 8.5m), (35, 8m), (32, 7.5m), (30, 7m),
        (26, 6.5m), (23, 6m), (18, 5.5m), (16, 5m), (13, 4.5m), (10, 4m), (0, 3.5m)
    };
    private static readonly (int MinRaw, decimal Band)[] AcademicReadingTable =
    {
        (39, 9m), (37, 8.5m), (35, 8m), (33, 7.5m), (30, 7m),
        (27, 6.5m), (23, 6m), (19, 5.5m), (15, 5m), (13, 4.5m), (10, 4m), (0, 3.5m)
    };

    public static decimal RawToBand(int raw, IReadOnlyList<(int MinRaw, decimal Band)> table)
        => table.First(t => raw >= t.MinRaw).Band;

    public IeltsResult ComputeIelts(int listeningRaw, int readingRaw, decimal writingBand, decimal speakingBand)
    {
        var l = RawToBand(Math.Clamp(listeningRaw, 0, 40), ListeningTable);
        var r = RawToBand(Math.Clamp(readingRaw, 0, 40), AcademicReadingTable);
        var avg = (l + r + writingBand + speakingBand) / 4m;
        var overall = Math.Floor(avg * 2m + 0.5m) / 2m;
        var note = $"Section average = {avg:0.00} → overall {overall:0.0} (official rule: .25 rounds up to .5, .75 rounds up to next whole band).";

        return new IeltsResult
        {
            Listening = new SectionResult { Section = "Listening", Band = l, Detail = $"{Math.Clamp(listeningRaw, 0, 40)}/40 raw" },
            Reading = new SectionResult { Section = "Reading", Band = r, Detail = $"{Math.Clamp(readingRaw, 0, 40)}/40 raw (Academic)" },
            Writing = new SectionResult { Section = "Writing", Band = writingBand, Detail = "examiner-scored" },
            Speaking = new SectionResult { Section = "Speaking", Band = speakingBand, Detail = "examiner-scored" },
            ExactAverage = avg,
            Overall = overall,
            ToeflEquivalent = IeltsToToefl(overall),
            RoundingNote = note
        };
    }

    public ToeflResult ComputeToefl(int reading, int listening, int speaking, int writing)
    {
        reading = Math.Clamp(reading, 0, 30); listening = Math.Clamp(listening, 0, 30);
        speaking = Math.Clamp(speaking, 0, 30); writing = Math.Clamp(writing, 0, 30);
        var total = reading + listening + speaking + writing;
        SectionResult Mk(string s, int v) => new() { Section = s, Band = v, Detail = $"{v}/30" };
        return new ToeflResult
        {
            Reading = Mk("Reading", reading),
            Listening = Mk("Listening", listening),
            Speaking = Mk("Speaking", speaking),
            Writing = Mk("Writing", writing),
            Total = total,
            IeltsEquivalent = ToeflToIelts(total)
        };
    }

    // Approximate ETS/IDP equivalency guides (documented as approximate).
    public static decimal ToeflToIelts(int total) => total switch
    {
        >= 115 => 8.5m, >= 110 => 8.0m, >= 102 => 7.5m, >= 94 => 7.0m, >= 79 => 6.5m,
        >= 60 => 6.0m, >= 46 => 5.5m, >= 35 => 5.0m, >= 0 => 4.0m
    };

    public static decimal IeltsToToefl(decimal ielts) => ielts switch
    {
        >= 8.5m => 118m, >= 8.0m => 113m, >= 7.5m => 106m, >= 7.0m => 98m, >= 6.5m => 87m,
        >= 6.0m => 72m, >= 5.5m => 52m, >= 5.0m => 42m, _ => 30m
    };

    // ---------- Study plan generator (deterministic) ----------
    public StudyPlan BuildPlan(TestKind kind, decimal current, decimal target)
    {
        var max = kind == TestKind.Ielts ? 9m : 120m;
        var step = kind == TestKind.Ielts ? 0.5m : 1m;
        current = Math.Clamp(current, 0m, max);
        target = Math.Clamp(target, 0m, max);
        if (target <= 0m) target = current; // no target chosen yet — maintain
        if (target < current) (current, target) = (target, current); // we plan from current → higher target

        var gap = target - current;
        var weeks = GapWeeks(kind, gap);
        var hours = Math.Clamp(6 + (int)Math.Ceiling(gap * (kind == TestKind.Ielts ? 3m : 0.25m)), 6, 15);

        var formats = kind == TestKind.Ielts ? "Task 1 & Task 2" : "independent + integrated tasks";
        var plan = new StudyPlan
        {
            Kind = kind,
            CurrentScore = current,
            TargetScore = target,
            Gap = gap,
            Weeks = weeks,
            HoursPerWeek = hours,
            Headline = gap <= 0.1m
                ? "You're at (or above) your target — switch to maintenance + full mocks."
                : $"Close a {gap:0.#}-{(kind == TestKind.Ielts ? "band" : "point")} gap in ~{weeks} weeks (~{hours} h/week).",
            FocusOrder = new()
            {
                "Writing (usually the slowest band to move)",
                "Reading",
                "Listening",
                "Speaking",
                "Vocabulary (Academic Word List — 10 words/day)",
                "Grammar (conditionals, articles, complex sentences)"
            },
            DailyHabits = new()
            {
                "30 min reading: one academic text (editorial, IELTS passage, Scientific American) — underline thesis & connectives",
                "20 min listening: shadow one 3–4 min clip (BBC 6 Minute English / TED-Ed) — repeat aloud",
                "15 min vocabulary: 10 Academic Word List words in your own sentences",
                "15 min grammar: one rule + 5 sentences (error journal — log every mistake, review Sundays)"
            },
            Resources = new()
            {
                "British Council — free IELTS practice + free courses (takeielts.britishcouncil.org)",
                "IELTS.org — official sample tests & scoring descriptors",
                "Road to IELTS (free tier) — Listening/Reading practice",
                "Magoosh TOEFL free practice — no account needed for sample questions",
                "E2 Test Prep — free YouTube lessons for both tests",
                "NotebookLM / Anki for spaced repetition of your error journal"
            },
            Checkpoints = new()
            {
                "Every 2 weeks: timed full mock (Listening + Reading in one sitting)",
                "Every 4 weeks: one full timed mock with Writing + Speaking, self-marked against official band descriptors",
                "If a section has not moved after 4 weeks, spend the next 2 weeks on that section only",
                "Final week: taper — light practice, sleep, logistics (ID, venue, arrival)"
            }
        };

        plan.WeekList = BuildWeeks(kind, weeks, hours, formats);
        return plan;
    }

    private static int GapWeeks(TestKind kind, decimal gap)
    {
        if (kind == TestKind.Ielts)
            return gap <= 0.5m ? 4 : gap <= 1.0m ? 6 : gap <= 1.5m ? 8 : gap <= 2.0m ? 10 : 12;
        return gap <= 10 ? 4 : gap <= 20 ? 6 : gap <= 30 ? 8 : gap <= 40 ? 10 : 12;
    }

    private static List<PlanWeek> BuildWeeks(TestKind kind, int weeks, int hours, string formats)
    {
        var list = new List<PlanWeek>();
        var writingFocus = kind == TestKind.Ielts
            ? new[] { "Task 2 essay structure (intro → 2 body → conclusion)", "Task 1: describe the main trend, then compare", "2 timed essays, self-marked", "1 timed essay + get one marked" }
            : new[] { "Independent essay templates", "Integrated writing from a lecture/reading excerpt", "2 timed tasks, self-marked", "1 marked task" };

        for (var w = 1; w <= weeks; w++)
        {
            var theme = w switch
            {
                1 => "Diagnostic & foundations",
                2 => "Listening focus",
                3 => "Reading focus",
                4 => "Writing focus — " + formats,
                5 => "Speaking focus",
                _ when w == weeks => "Full mock & taper",
                _ => "Mixed practice + weak-section rescue"
            };
            var tasks = new List<string> { $"~{hours} h this week (spread across 6 days, one rest day)" };
            if (w == 1)
            {
                tasks.AddRange(new[]
                {
                    "Sit one full timed mock to baseline all four sections",
                    "Score it against official descriptors; log every error type in your error journal",
                    "Set your target score & book the test date"
                });
            }
            else if (theme.StartsWith("Listening"))
            {
                tasks.AddRange(new[] { "4× 20-min dictations (Section 2 & 3 audio)", "2× full Listening sections, timed", "Accent variety: UK, US, AU recordings", "Review every wrong answer — why? prediction vs. mishearing" });
            }
            else if (theme.StartsWith("Reading"))
            {
                tasks.AddRange(new[] { "3 timed Academic passages (20 min each)", "Skimming/scanning drills — 5 min per passage, twice", "True/False/Not Given & matching headings — 30 questions", "Build your synonym notebook (10 pairs/day)" });
            }
            else if (theme.StartsWith("Writing"))
            {
                tasks.AddRange(writingFocus);
            }
            else if (theme.StartsWith("Speaking"))
            {
                tasks.AddRange(new[] { "Part 2: 8 cue cards — 1 min prep, 2 min speak, record & review", "Part 1 & 3: practise fluency with a study partner or mirror", "Focus: fewer hesitation fillers, better linking words" });
            }
            else if (theme.StartsWith("Full mock"))
            {
                tasks.AddRange(new[] { "One full timed mock under real conditions", "Review honestly; decide go/no-go for the test date", "Light vocabulary + sleep — protect test-day performance" });
            }
            else
            {
                tasks.AddRange(new[] { "2 Listening + 2 Reading timed sections", "1 Writing task each from today's weakest area", "Speaking: 3 cue cards", "Sunday: review week's error journal (30 min)" });
            }
            list.Add(new PlanWeek { Week = w, Theme = theme, Tasks = tasks });
        }
        return list;
    }
}
