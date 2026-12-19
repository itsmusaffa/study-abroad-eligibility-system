using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StudyAbroad.Models;

namespace StudyAbroad.Data;

public static class DbSeeder
{
    public const string AdminEmail = "admin@iubat.edu";
    public const string AdminPassword = "Admin@123";
    public const string DemoStudentEmail = "demo@iubat.edu";
    public const string DemoStudentPassword = "Student@123";
    public const string DemoMentorPassword = "Mentor@123";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();
        await EnsureAuditLogTableAsync(db);

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { "Admin", "Student" })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var admin = await userManager.FindByEmailAsync(AdminEmail);
        if (admin == null)
        {
            admin = new ApplicationUser { UserName = AdminEmail, Email = AdminEmail, FullName = "System Administrator", EmailConfirmed = true };
            var result = await userManager.CreateAsync(admin, AdminPassword);
            if (result.Succeeded) await userManager.AddToRoleAsync(admin, "Admin");
        }

        var demo = await userManager.FindByEmailAsync(DemoStudentEmail);
        if (demo == null)
        {
            demo = new ApplicationUser
            {
                UserName = DemoStudentEmail,
                Email = DemoStudentEmail,
                FullName = "Musaffa Rahman",
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(demo, DemoStudentPassword);
            if (result.Succeeded) await userManager.AddToRoleAsync(demo, "Student");
        }

        if (!await db.StudentProfiles.AnyAsync(p => p.UserId == demo!.Id))
        {
            db.StudentProfiles.Add(new StudentProfile
            {
                UserId = demo!.Id,
                FullName = "Musaffa Rahman",
                LastDegree = "BSc in Computer Science and Engineering, IUBAT",
                Cgpa = 3.10,
                LanguageTest = "IELTS",
                LanguageScore = 6.5,
                AnnualBudgetUsd = 35000,
                PreferredProgram = "MSc in Computer Science",
                PreferredIntake = "Fall 2027",
                HomeCountry = "Bangladesh"
            });
            await db.SaveChangesAsync();
        }

        // Seed sample mentors even if Countries/Universities are already present
        if (!await db.Mentors.AnyAsync())
        {
            SeedMentors(db);
            await db.SaveChangesAsync();
        }

        if (await db.Countries.AnyAsync()) return; // sample data already seeded

        // ---------------- Sample dataset ----------------
        var countries = SeedCountries(db);
        var programs = SeedPrograms(db);
        await db.SaveChangesAsync(); // need generated ids

        var unis = SeedUniversities(db, countries);
        await db.SaveChangesAsync();

        SeedRequirements(db, unis, programs);
        await db.SaveChangesAsync();
    }

    private static void SeedMentors(ApplicationDbContext db)
    {
        var hasher = new PasswordHasher<Mentor>();

        var tanvir = new Mentor
        {
            FullName = "Tanvir Ahmed Chowdhury",
            Email = "tanvir.mentor@studyabroad.local",
            Country = "Canada",
            City = "Winnipeg, MB",
            Expertise = "CS Admissions & SOP Review",
            Bio = "MSc in Computer Science graduate from the University of Manitoba and former TA. I help Bangladeshi applicants craft strong SOPs, navigate PAL & GIC paperwork, and plan PGWP-friendly pathways.",
            HourlyRate = 0,
            WhatsApp = "+12045550142",
            Messenger = "tanvir.canada.mentor",
            IsAvailable = true
        };
        tanvir.PasswordHash = hasher.HashPassword(tanvir, DemoMentorPassword);

        var nusrat = new Mentor
        {
            FullName = "Nusrat Jahan Mim",
            Email = "nusrat.mentor@studyabroad.local",
            Country = "United Kingdom",
            City = "Manchester",
            Expertise = "UK Scholarships & CAS",
            Bio = "Chevening scholar and MSc Data Science alumna at the University of Manchester. I guide students through university shortlisting, CAS letters, IHS payments, and VFS Dhaka visa prep.",
            HourlyRate = 12,
            WhatsApp = "+447700900418",
            Messenger = "nusrat.uk.scholar",
            IsAvailable = true
        };
        nusrat.PasswordHash = hasher.HashPassword(nusrat, DemoMentorPassword);

        var rafiq = new Mentor
        {
            FullName = "Rafiqul Islam Siddiqui",
            Email = "rafiq.mentor@studyabroad.local",
            Country = "United States",
            City = "Boston, MA",
            Expertise = "F-1 Visa & Assistantships",
            Bio = "Graduate Research Assistant at Northeastern University pursuing MS in CS. I review cold emails to professors, DS-160 forms, and conduct mock F-1 visa interviews tailored for Dhaka embassy applicants.",
            HourlyRate = 20,
            WhatsApp = "+16175550193",
            Messenger = "rafiq.usa.f1",
            IsAvailable = true
        };
        rafiq.PasswordHash = hasher.HashPassword(rafiq, DemoMentorPassword);

        var farhana = new Mentor
        {
            FullName = "Farhana Yasmin",
            Email = "farhana.mentor@studyabroad.local",
            Country = "Germany",
            City = "Berlin",
            Expertise = "German Blocked Account & Visa",
            Bio = "Master's student in Computer Engineering at TU Berlin with zero tuition fees. I specialize in APS certificate prep, uni-assist applications, Sperrkonto (blocked account) setup, and DAAD motivation letters.",
            HourlyRate = 0,
            WhatsApp = "+491515550127",
            Messenger = "farhana.berlin.aps",
            IsAvailable = true
        };
        farhana.PasswordHash = hasher.HashPassword(farhana, DemoMentorPassword);

        var mehedi = new Mentor
        {
            FullName = "Mehedi Hasan",
            Email = "mehedi.mentor@studyabroad.local",
            Country = "Australia",
            City = "Sydney, NSW",
            Expertise = "GS Statement & Subclass 500 Visa",
            Bio = "Macquarie University IT postgraduate working part-time as a software developer in Sydney. I help students write authentic Genuine Student (GS) statements, choose OSHC plans, and land merit scholarships.",
            HourlyRate = 15,
            WhatsApp = "+61412555084",
            Messenger = "mehedi.sydney.au",
            IsAvailable = true
        };
        mehedi.PasswordHash = hasher.HashPassword(mehedi, DemoMentorPassword);

        db.Mentors.AddRange(tanvir, nusrat, rafiq, farhana, mehedi);
        db.SaveChanges(); // generate Mentor IDs before adding ratings

        // Seed realistic ratings so star ratings & review counts appear immediately
        db.MentorRatings.AddRange(
            new MentorRating
            {
                MentorId = tanvir.Id,
                Rating = 5,
                Comment = "Tanvir bhai reviewed my SOP line by line and explained the Manitoba PAL process so clearly. Completely free and super helpful!",
                CreatedAt = DateTime.UtcNow.AddDays(-18)
            },
            new MentorRating
            {
                MentorId = tanvir.Id,
                Rating = 5,
                Comment = "Helped me shortlist affordable Canadian universities and avoid mistakes in my study permit explanation letter.",
                CreatedAt = DateTime.UtcNow.AddDays(-7)
            },
            new MentorRating
            {
                MentorId = nusrat.Id,
                Rating = 5,
                Comment = "Nusrat apu's mock scholarship interview questions gave me huge confidence. Worth every dollar!",
                CreatedAt = DateTime.UtcNow.AddDays(-14)
            },
            new MentorRating
            {
                MentorId = rafiq.Id,
                Rating = 4,
                Comment = "Very practical feedback on my DS-160 and F-1 mock interview answers. Feel much more prepared now.",
                CreatedAt = DateTime.UtcNow.AddDays(-10)
            },
            new MentorRating
            {
                MentorId = farhana.Id,
                Rating = 5,
                Comment = "She broke down the entire APS Dhaka checklist and Sperrkonto steps in 20 minutes. Saved me weeks of confusion!",
                CreatedAt = DateTime.UtcNow.AddDays(-5)
            }
        );
    }

    private static Dictionary<string, Country> SeedCountries(ApplicationDbContext db)
    {
        var list = new List<Country>();

        void C(string name, string code, string flag, string currency,
               string visa, decimal funds, double minLang, decimal living, decimal visaFee,
               string work, string scholarships, params string[] docs)
        {
            var c = new Country
            {
                Name = name,
                Code = code,
                FlagEmoji = flag,
                Currency = currency,
                VisaRequirements = visa,
                RequiredFundsUsd = funds,
                MinLanguageScore = minLang,
                LivingCostPerYearUsd = living,
                VisaFeeUsd = visaFee,
                WorkRights = work,
                ScholarshipsNote = scholarships
            };
            foreach (var d in docs) c.Documents.Add(new CountryDocument { Name = d });
            list.Add(c);
        }

        C("United States", "US", "🇺🇸", "USD",
          "F-1 student visa (non-immigrant).\n• Form I-20 issued by the SEVP-certified university\n• SEVIS fee (I-901) payment receipt\n• DS-160 visa application form & interview at the US Embassy (Dhaka)\n• Valid passport, admission letter, financial proof for tuition + living\n• Interview required; show strong ties to home country",
          42000, 6.0, 15000, 185,
          "Up to 20 hrs/week on campus during term; CPT/OPT work authorisation available",
          "Assistantships, university merit scholarships (e.g. NEU, ASU merit awards)",
          "Form I-20 from university", "SEVIS I-901 fee receipt", "DS-160 confirmation page", "F-1 visa interview appointment letter", "Financial documents covering tuition + living (bank statement / affidavit)");

        C("United Kingdom", "GB", "🇬🇧", "GBP",
          "UK Student visa (formerly Tier 4).\n• Confirmation of Acceptance for Studies (CAS) from a licensed sponsor\n• Valid passport and CAS reference number\n• Proof of funds: tuition for 1 year + living costs (outside London: £1,023/month, London: £1,334/month)\n• TB test certificate and English language evidence (usually IELTS/UKVI)\n• Apply online; biometrics at VFS Dhaka",
          38000, 6.0, 14000, 490,
          "20 hrs/week during term; full-time during vacations",
          "Chevening Scholarships, GREAT Scholarships, university merit awards",
          "CAS (Confirmation of Acceptance for Studies)", "TB (tuberculosis) test certificate", "UKVI IELTS or equivalent SELT", "IHS (Immigration Health Surcharge) payment", "Biometric Residence Permit (after arrival)");

        C("Canada", "CA", "🇨🇦", "CAD",
          "Study permit (not a visa — needs eTA/TRV alongside).\n• Letter of Acceptance (LOA) from a DLI (Designated Learning Institution)\n• Provincial Attestation Letter (PAL) — new requirement\n• Proof of funds: tuition + living (currently CAD 20,635 GIC + first-year tuition)\n• IELTS/other English test, medical exam (if required), police certificate\n• Biometrics at VFS Dhaka; apply online via IRCC",
          24000, 6.0, 12000, 150,
          "Up to 20 hrs/week off campus during term; full-time in breaks",
          "Vanier Canada Graduate Scholarships, Ontario Graduate Scholarship, university entrance awards",
          "Letter of Acceptance from a DLI", "Provincial Attestation Letter (PAL)", "GIC (Guaranteed Investment Certificate) ~CAD 20,635", "Biometrics (VFS Dhaka)", "Medical examination (upfront, if required)");

        C("Australia", "AU", "🇦🇺", "AUD",
          "Subclass 500 Student visa.\n• Confirmation of Enrolment (CoE) from a CRICOS-registered provider\n• Overseas Student Health Cover (OSHC) for the full stay\n• Genuine Student (GS) statement and proof of funds (tuition + living ~AUD 24,505/yr)\n• English test requirement (IELTS/PTE/TOEFL)\n• Biometrics & health check at Australian VAC Dhaka",
          32000, 6.0, 16000, 460,
          "Up to 48 hrs per fortnight during term; unlimited in breaks",
          "Australia Awards Scholarships, destination-specific university scholarships (e.g. Macquarie Vice-Chancellor's award)",
          "Confirmation of Enrolment (CoE)", "OSHC health insurance certificate", "Genuine Student (GS) statement", "Health examination (Bupa panel physician)", "Biometrics at Australian VAC Dhaka");

        C("Germany", "DE", "🇩🇪", "EUR",
          "German National visa (Type D) for study.\n• Admission letter from a recognised German university\n• Blocked account (Sperrkonto) with ~€11,904/year, or scholarship proof\n• Health insurance (public or private)\n• APS certificate (Academic Evaluation Centre, Dhaka) — mandatory for Bangladeshi students\n• Visa interview at the German Embassy Dhaka",
          14000, 6.0, 11000, 75,
          "120 full days / 240 half days per year",
          "DAAD scholarships, Deutschlandstipendium, many public unis charge ~zero tuition",
          "APS certificate (Academic Evaluation Centre, Dhaka)", "Blocked account (Sperrkonto) ~€11,904 or scholarship proof", "Health insurance proof (German statutory or private)", "University admission / uni-assist confirmation", "Motivation letter in German or English");

        C("Malaysia", "MY", "🇲🇾", "MYR",
          "Student Pass (EMGS).\n• Offer letter from a Malaysian university with EMGS approval\n• Valid passport; EMGS medical screening on arrival\n• Proof of funds (bank statement) for tuition + living\n• English proficiency (IELTS/TOEFL or internal test; many unis waive with MOI letter)\n• Apply through the university — they handle EMGS processing",
          9000, 5.5, 6500, 50,
          "Up to 20 hrs/week during semester breaks (with permission)",
          "Malaysian International Scholarship (MIS), university merit scholarships",
          "EMGS approval letter", "Offer letter from Malaysian university", "Medical screening (on arrival in Malaysia)", "Passport with minimum 18 months validity");

        C("Japan", "JP", "🇯🇵", "JPY",
          "Student visa (Certificate of Eligibility route).\n• Certificate of Eligibility (COE) issued in Japan via your university\n• Admission letter; passport\n• Proof of funds for tuition + living (~JPY 2,000,000/year)\n• English proficiency OR Japanese (JLPT N2) depending on program\n• Submit COE + visa application to Embassy of Japan, Dhaka",
          18000, 6.0, 10000, 30,
          "Up to 28 hrs/week with a work permit (shikakugai katsudo kyoka)",
          "MEXT scholarships, JASSO, university-specific tuition waivers",
          "Certificate of Eligibility (COE)", "Admission letter / acceptance from Japanese university", "Guarantor or proof of financial support (in JP/EN)", "Work permit application (after arrival, optional)");

        C("Sweden", "SE", "🇸🇪", "SEK",
          "Swedish residence permit for studies.\n• Admission letter from a Swedish university (University Admissions Sweden)\n• Proof of funds: SEK 132,000/year (~USD 12,000)\n• Health insurance covering the first year (many unis provide Kammarkollegiet insurance)\n• Valid passport; apply online at the Swedish Migration Agency (migrationsverket.se)\n• Biometrics at VFS or the embassy Stockholm is handled online",
          13000, 6.0, 10500, 120,
          "Unlimited working hours during studies",
          "Swedish Institute Scholarships (SISGP), KTH/Lund/Uppsala global scholarships",
          "Admission letter from Swedish university", "Bank statement showing SEK 132,000+ per year", "Comprehensive health insurance (year 1)", "Biometrics (online + VFS Dhaka if requested)");

        db.Countries.AddRange(list);
        return list.ToDictionary(c => c.Name);
    }

    private static Dictionary<string, StudyProgram> SeedPrograms(ApplicationDbContext db)
    {
        string[] names =
        {
            "MSc in Computer Science", "MSc in Data Science", "MBA",
            "MSc in Electrical Engineering", "MSc in Mechanical Engineering",
            "MSc in Civil Engineering", "MSc in Public Health", "MSc in International Business"
        };
        var list = names.Select(n => new StudyProgram { Name = n, DegreeLevel = "Masters" }).ToList();
        db.Programs.AddRange(list);
        return list.ToDictionary(p => p.Name);
    }

    private static Dictionary<string, University> SeedUniversities(ApplicationDbContext db, Dictionary<string, Country> countries)
    {
        var list = new List<University>();

        void U(string name, string country, string city, int ranking, string website, string desc) =>
            list.Add(new University { Name = name, CountryId = countries[country].Id, City = city, WorldRanking = ranking, Website = website, Description = desc });

        // United States
        U("Northeastern University", "United States", "Boston, MA", 342, "https://www.northeastern.edu", "Private research university famous for cooperative education (co-op) and strong CS/Data Science programs.");
        U("University of Illinois Chicago", "United States", "Chicago, IL", 283, "https://www.uic.edu", "Public research university in downtown Chicago with affordable tuition and strong engineering.");
        U("Arizona State University", "United States", "Tempe, AZ", 192, "https://www.asu.edu", "Large public research university (ASU) known for innovation, online delivery and generous merit scholarships.");

        // United Kingdom
        U("University of Manchester", "United Kingdom", "Manchester", 34, "https://www.manchester.ac.uk", "Russell Group university, one of the UK's leading research institutions with a huge international cohort.");
        U("University of Glasgow", "United Kingdom", "Glasgow", 78, "https://www.glasgow.ac.uk", "Oldest university in Scotland; strong for CS, business and engineering.");
        U("University of Leeds", "United Kingdom", "Leeds", 82, "https://www.leeds.ac.uk", "Russell Group university known for engineering, data science and a lively student city.");

        // Canada
        U("University of Manitoba", "Canada", "Winnipeg, MB", 647, "https://umanitoba.ca", "Canadian research university with affordable tuition and good immigration pathways (PGWP).");
        U("Memorial University of Newfoundland", "Canada", "St. John's, NL", 751, "https://www.mun.ca", "Notably affordable Canadian public university with small classes.");
        U("University of Windsor", "Canada", "Windsor, ON", 651, "https://www.uwindsor.ca", "Public university in Ontario across the river from Detroit; co-op options available.");

        // Australia
        U("Macquarie University", "Australia", "Sydney, NSW", 133, "https://www.mq.edu.au", "Group of Eight-aligned research university; large international intake in Sydney.");
        U("University of Wollongong", "Australia", "Wollongong, NSW", 162, "https://www.uow.edu.au", "Public research university near Sydney, strong in CS, data science and engineering.");
        U("Curtin University", "Australia", "Perth, WA", 174, "https://www.curtin.edu.au", "Large public university in Perth; strong industry links and scholarships.");

        // Germany
        U("RWTH Aachen University", "Germany", "Aachen", 105, "https://www.rwth-aachen.de", "One of Europe's top technical universities; no tuition fees for most programs (small semester fee).");
        U("Technical University of Berlin", "Germany", "Berlin", 147, "https://www.tu.berlin", "Public technical university in the capital; strong CS and electrical engineering, minimal fees.");
        U("University of Stuttgart", "Germany", "Stuttgart", 278, "https://www.uni-stuttgart.de", "Public research university with strong engineering and industry connections (Mercedes, Porsche).");

        // Malaysia
        U("University of Malaya", "Malaysia", "Kuala Lumpur", 60, "https://www.um.edu.my", "Malaysia's top-ranked university; affordable fees and extensive English-medium programs.");
        U("Universiti Putra Malaysia", "Malaysia", "Serdang", 158, "https://www.upm.edu.my", "Leading research university, very affordable; strong CS, agriculture and public health.");
        U("Taylor's University", "Malaysia", "Subang Jaya", 253, "https://www.taylors.edu.my", "Top private university; modern campus, industry-focused programs.");

        // Japan
        U("University of Tokyo", "Japan", "Tokyo", 32, "https://www.u-tokyo.ac.jp", "Japan's top university. PEAK/GS programs taught in English; highly competitive.");
        U("Waseda University", "Japan", "Tokyo", 164, "https://www.waseda.jp", "Prestigious private university; many English-taught graduate programs (e.g. MBA, CS).");
        U("Osaka University", "Japan", "Osaka", 86, "https://www.osaka-u.ac.jp", "Former imperial university; strong engineering and science; G30 English programs.");

        // Sweden
        U("KTH Royal Institute of Technology", "Sweden", "Stockholm", 73, "https://www.kth.se", "Sweden's largest technical university; many English-taught MSc programs.");
        U("Lund University", "Sweden", "Lund", 75, "https://www.lunduniversity.se", "Historic research university (1666); strong CS, data science and business.");
        U("Uppsala University", "Sweden", "Uppsala", 98, "https://www.uu.se", "Scandinavia's oldest university (1477); broad English-taught master's portfolio.");

        db.Universities.AddRange(list);
        return list.ToDictionary(u => u.Name);
    }

    private static void SeedRequirements(ApplicationDbContext db, Dictionary<string, University> u, Dictionary<string, StudyProgram> p)
    {
        void R(string uni, string program, string intake, string deadline, decimal tuition,
               double cgpa, double ielts, int toefl, int years, bool scholarship)
        {
            db.Requirements.Add(new Requirement
            {
                UniversityId = u[uni].Id,
                ProgramId = p[program].Id,
                Intake = intake,
                ApplicationDeadline = DateTime.Parse(deadline),
                TuitionPerYearUsd = tuition,
                MinCgpa = cgpa,
                MinIelts = ielts,
                MinToefl = toefl,
                DurationYears = years,
                ScholarshipAvailable = scholarship
            });
        }

        // United States
        R("Northeastern University", "MSc in Computer Science", "Fall 2027", "2026-12-15", 48500, 3.0, 6.5, 79, 2, true);
        R("Northeastern University", "MSc in Data Science", "Fall 2027", "2026-12-15", 49800, 3.0, 7.0, 100, 2, true);
        R("University of Illinois Chicago", "MSc in Computer Science", "Fall 2027", "2027-01-15", 34500, 3.0, 6.5, 79, 2, false);
        R("University of Illinois Chicago", "MSc in Electrical Engineering", "Fall 2027", "2027-01-15", 33000, 3.0, 6.5, 79, 2, false);
        R("Arizona State University", "MSc in Computer Science", "Fall 2027", "2027-02-01", 31000, 2.75, 6.0, 61, 2, true);
        R("Arizona State University", "MSc in International Business", "Fall 2027", "2027-02-01", 29500, 2.75, 6.0, 61, 1, true);

        // United Kingdom
        R("University of Manchester", "MSc in Computer Science", "Fall 2027", "2027-01-31", 38000, 3.0, 6.5, 79, 1, true);
        R("University of Manchester", "MSc in Data Science", "Fall 2027", "2027-01-31", 39500, 3.25, 7.0, 100, 1, true);
        R("University of Glasgow", "MSc in Computer Science", "Fall 2027", "2027-03-31", 33000, 2.75, 6.0, 61, 1, true);
        R("University of Glasgow", "MBA", "Fall 2027", "2027-04-30", 41000, 2.75, 6.5, 79, 1, false);
        R("University of Leeds", "MSc in Computer Science", "Fall 2027", "2027-06-30", 32000, 2.75, 6.0, 61, 1, false);
        R("University of Leeds", "MSc in Mechanical Engineering", "Fall 2027", "2027-06-30", 30500, 2.75, 6.0, 61, 1, false);

        // Canada
        R("University of Manitoba", "MSc in Computer Science", "Fall 2027", "2027-02-28", 12500, 2.75, 6.5, 86, 2, true);
        R("University of Manitoba", "MSc in Civil Engineering", "Fall 2027", "2027-02-28", 11800, 2.5, 6.0, 80, 2, false);
        R("Memorial University of Newfoundland", "MSc in Computer Science", "Fall 2027", "2027-01-31", 8900, 2.75, 6.5, 80, 2, true);
        R("Memorial University of Newfoundland", "MSc in Electrical Engineering", "Fall 2027", "2027-01-31", 8500, 2.5, 6.0, 80, 2, false);
        R("University of Windsor", "MSc in Computer Science", "Fall 2027", "2026-12-01", 15500, 3.0, 6.5, 83, 2, false);
        R("University of Windsor", "MBA", "Fall 2027", "2027-03-15", 28500, 3.0, 7.0, 94, 2, true);

        // Australia
        R("Macquarie University", "MSc in Computer Science", "Fall 2027", "2027-01-31", 35000, 2.5, 6.5, 79, 2, true);
        R("Macquarie University", "MSc in Public Health", "Fall 2027", "2027-01-31", 32500, 2.5, 7.0, 94, 2, false);
        R("University of Wollongong", "MSc in Computer Science", "Fall 2027", "2027-02-28", 30000, 2.5, 6.0, 60, 2, true);
        R("University of Wollongong", "MSc in Data Science", "Fall 2027", "2027-02-28", 31000, 2.5, 6.5, 79, 2, true);
        R("Curtin University", "MSc in Computer Science", "Fall 2027", "2027-06-30", 26500, 2.5, 6.0, 50, 2, true);
        R("Curtin University", "MBA", "Fall 2027", "2026-11-30", 33000, 2.5, 6.5, 79, 1, false);

        // Germany (very low tuition; semester fee modelled as tuition)
        R("RWTH Aachen University", "MSc in Computer Science", "Fall 2027", "2026-11-30", 400, 3.25, 6.5, 79, 2, true);
        R("RWTH Aachen University", "MSc in Mechanical Engineering", "Fall 2027", "2027-03-01", 400, 3.25, 6.5, 79, 2, true);
        R("Technical University of Berlin", "MSc in Computer Science", "Fall 2027", "2027-05-31", 400, 3.0, 6.5, 79, 2, true);
        R("Technical University of Berlin", "MSc in Electrical Engineering", "Fall 2027", "2027-05-31", 400, 3.0, 6.5, 79, 2, false);
        R("University of Stuttgart", "MSc in Computer Science", "Fall 2027", "2027-01-15", 3300, 3.0, 6.5, 79, 2, false);
        R("University of Stuttgart", "MSc in Civil Engineering", "Fall 2027", "2027-01-15", 3300, 2.75, 6.0, 60, 2, false);

        // Malaysia
        R("University of Malaya", "MSc in Computer Science", "Fall 2027", "2027-05-31", 7500, 3.0, 5.5, 46, 2, true);
        R("University of Malaya", "MSc in Data Science", "Spring 2027", "2026-11-30", 8000, 3.0, 6.0, 60, 2, true);
        R("Universiti Putra Malaysia", "MSc in Computer Science", "Fall 2027", "2027-04-30", 4800, 2.75, 5.5, 46, 2, true);
        R("Universiti Putra Malaysia", "MSc in Public Health", "Fall 2027", "2027-04-30", 5500, 2.75, 6.0, 60, 2, false);
        R("Taylor's University", "MSc in Computer Science", "Fall 2027", "2027-06-30", 9500, 2.5, 5.5, 46, 1, true);
        R("Taylor's University", "MSc in International Business", "Fall 2027", "2026-12-15", 9000, 2.5, 6.0, 60, 1, false);

        // Japan
        R("University of Tokyo", "MSc in Computer Science", "Fall 2027", "2026-12-10", 5500, 3.5, 7.0, 100, 2, true);
        R("University of Tokyo", "MSc in Electrical Engineering", "Fall 2027", "2026-12-10", 5500, 3.25, 6.5, 79, 2, true);
        R("Waseda University", "MSc in Computer Science", "Fall 2027", "2027-02-20", 13500, 3.0, 6.5, 79, 2, false);
        R("Waseda University", "MBA", "Fall 2027", "2027-02-20", 15000, 3.0, 7.0, 100, 2, false);
        R("Osaka University", "MSc in Electrical Engineering", "Fall 2027", "2027-01-20", 5200, 3.25, 6.5, 79, 2, true);
        R("Osaka University", "MSc in Civil Engineering", "Fall 2027", "2027-01-20", 5200, 3.0, 6.5, 79, 2, false);

        // Sweden
        R("KTH Royal Institute of Technology", "MSc in Computer Science", "Fall 2027", "2027-01-15", 19000, 3.0, 6.5, 90, 2, true);
        R("KTH Royal Institute of Technology", "MSc in Electrical Engineering", "Fall 2027", "2027-01-15", 19000, 3.0, 6.5, 90, 2, true);
        R("Lund University", "MSc in Computer Science", "Fall 2027", "2027-01-15", 20000, 3.0, 6.5, 90, 2, true);
        R("Lund University", "MSc in Data Science", "Fall 2027", "2027-01-15", 20500, 3.25, 7.0, 100, 2, true);
        R("Uppsala University", "MSc in Computer Science", "Fall 2027", "2027-01-15", 15000, 2.75, 6.0, 60, 2, false);
        R("Uppsala University", "MSc in International Business", "Fall 2027", "2027-01-15", 14500, 2.5, 6.0, 60, 2, false);
    }

    private static async Task EnsureAuditLogTableAsync(ApplicationDbContext db)
    {
        if (db.Database.ProviderName?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true)
        {
            await db.Database.ExecuteSqlRawAsync("""
                CREATE TABLE IF NOT EXISTS "AuditLogs" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_AuditLogs" PRIMARY KEY AUTOINCREMENT,
                    "TimestampUtc" TEXT NOT NULL,
                    "EventType" TEXT NOT NULL,
                    "Outcome" TEXT NOT NULL,
                    "ActorUserId" TEXT NULL,
                    "ActorName" TEXT NULL,
                    "IpAddress" TEXT NULL,
                    "EntityType" TEXT NULL,
                    "EntityId" TEXT NULL,
                    "CorrelationId" TEXT NULL,
                    "Details" TEXT NULL
                );
                CREATE INDEX IF NOT EXISTS "IX_AuditLogs_TimestampUtc" ON "AuditLogs" ("TimestampUtc");
                CREATE INDEX IF NOT EXISTS "IX_AuditLogs_ActorUserId" ON "AuditLogs" ("ActorUserId");
                CREATE INDEX IF NOT EXISTS "IX_AuditLogs_EventType" ON "AuditLogs" ("EventType");
                CREATE INDEX IF NOT EXISTS "IX_AuditLogs_EntityType_EntityId" ON "AuditLogs" ("EntityType", "EntityId");
                """);
            return;
        }

        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'[dbo].[AuditLogs]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[AuditLogs] (
                    [Id] int IDENTITY(1,1) NOT NULL,
                    [TimestampUtc] datetime2 NOT NULL,
                    [EventType] nvarchar(80) NOT NULL,
                    [Outcome] nvarchar(20) NOT NULL,
                    [ActorUserId] nvarchar(450) NULL,
                    [ActorName] nvarchar(256) NULL,
                    [IpAddress] nvarchar(64) NULL,
                    [EntityType] nvarchar(80) NULL,
                    [EntityId] nvarchar(80) NULL,
                    [CorrelationId] nvarchar(64) NULL,
                    [Details] nvarchar(2000) NULL,
                    CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
                );
            END;
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AuditLogs_TimestampUtc' AND object_id = OBJECT_ID('AuditLogs'))
                CREATE INDEX [IX_AuditLogs_TimestampUtc] ON [dbo].[AuditLogs] ([TimestampUtc]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AuditLogs_ActorUserId' AND object_id = OBJECT_ID('AuditLogs'))
                CREATE INDEX [IX_AuditLogs_ActorUserId] ON [dbo].[AuditLogs] ([ActorUserId]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AuditLogs_EventType' AND object_id = OBJECT_ID('AuditLogs'))
                CREATE INDEX [IX_AuditLogs_EventType] ON [dbo].[AuditLogs] ([EventType]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AuditLogs_EntityType_EntityId' AND object_id = OBJECT_ID('AuditLogs'))
                CREATE INDEX [IX_AuditLogs_EntityType_EntityId] ON [dbo].[AuditLogs] ([EntityType], [EntityId]);
            """);
    }
}
