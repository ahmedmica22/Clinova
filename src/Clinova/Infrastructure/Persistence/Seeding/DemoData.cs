using Clinova.Application.DTOs;
using Clinova.Domain.Enums;

namespace Clinova.Infrastructure.Persistence.Seeding;

// Invented people and places for a development database. No entry describes a real person.
internal static class DemoData
{
    public sealed record DemoDoctor(string Email, string FirstName, string LastName, string Specialty,
        string Clinic, string Qualifications, string Biography, int Years, decimal Fee, decimal FollowUpFee);

    public sealed record DemoPatient(string Email, string FirstName, string LastName, DateOnly Born, Gender Gender);

    // The same invented note stands behind every demo visit.
    public static readonly RecordInput Record = new("Routine check-up (invented example).",
        "No concerns in this invented example.", null, "Follow-up if anything changes.", null,
        "Demo visit summary.", null);

    public static readonly ReviewInput[] Reviews =
    [
        new(5, "Listened carefully and explained everything."),
        new(4, "Good visit, I waited a little."),
        new(5, "الدكتور محترم جدًا وشرحه واضح."),
        new(5, "Very clean clinic and kind staff."),
        new(4, "كشف كويس والمواعيد مظبوطة."),
        new(3, "The visit was fine but started late."),
        new(5, null)
    ];

    public static readonly ClinicDetails[] Clinics =
    [
        new("Nile Care Clinic", "Family medicine and children's care.", "Cairo", "Maadi",
            "12 Lotus Street, Maadi", "02 5550 0101", true),
        new("Al Shifa Medical Center", "Heart, skin and general medicine.", "Cairo", "Nasr City",
            "45 Palm Avenue, Nasr City", "02 5550 0102", true),
        new("Dokki Specialists Clinic", "Dental and orthopedic care.", "Giza", "Dokki",
            "8 Garden Street, Dokki", "02 5550 0103", true),
        new("Alexandria Family Clinic", "Care for the whole family near the sea.", "Alexandria", "Smouha",
            "21 Corniche Lane, Smouha", "03 5550 0104", true)
    ];

    public static readonly DemoDoctor[] Doctors =
    [
        new("mona.elsayed@example.com", "Mona", "El Sayed", "Pediatrics", "Nile Care Clinic",
            "MBBCh, MSc Pediatrics", "Follows children from their first visit to their teens.", 11, 350, 150),
        new("karim.abdelaziz@example.com", "Karim", "Abdelaziz", "General Practice", "Nile Care Clinic",
            "MBBCh, Family Medicine Diploma", "Family doctor with a focus on long-term conditions.", 8, 250, 100),
        new("heba.mansour@example.com", "Heba", "Mansour", "Dermatology", "Al Shifa Medical Center",
            "MBBCh, MD Dermatology", "Treats acne, eczema and hair loss.", 13, 450, 200),
        new("tarek.fahmy@example.com", "Tarek", "Fahmy", "Cardiology", "Al Shifa Medical Center",
            "MBBCh, MD Cardiology", "Blood pressure, heart rhythm and prevention.", 18, 600, 250),
        new("nourhan.adel@example.com", "Nourhan", "Adel", "General Practice", "Al Shifa Medical Center",
            "MBBCh", "General check-ups and everyday complaints.", 5, 200, 80),
        new("sherif.gamal@example.com", "Sherif", "Gamal", "Orthopedics", "Dokki Specialists Clinic",
            "MBBCh, MSc Orthopedic Surgery", "Knee, back and sports injuries.", 15, 500, 200),
        new("dina.rashad@example.com", "Dina", "Rashad", "Dentistry", "Dokki Specialists Clinic",
            "BDS, Diploma in Restorative Dentistry", "Gentle dental care for adults and children.", 9, 300, 120),
        new("amr.zaki@example.com", "Amr", "Zaki", "Pediatrics", "Alexandria Family Clinic",
            "MBBCh, Pediatrics Fellowship", "Growth, nutrition and vaccination follow-up.", 12, 320, 130),
        new("salma.nabil@example.com", "Salma", "Nabil", "Dermatology", "Alexandria Family Clinic",
            "MBBCh, MSc Dermatology", "Skin allergies and pigmentation.", 7, 350, 150),
        new("hossam.lotfy@example.com", "Hossam", "Lotfy", "Cardiology", "Alexandria Family Clinic",
            "MBBCh, MSc Cardiology", "Heart check-ups and follow-up after treatment.", 14, 550, 220)
    ];

    public static readonly DemoPatient[] Patients =
    [
        new("yasmin.hany@example.com", "Yasmin", "Hany", new(1996, 3, 14), Gender.Female),
        new("omar.khaled@example.com", "Omar", "Khaled", new(1989, 7, 2), Gender.Male),
        new("mariam.tamer@example.com", "Mariam", "Tamer", new(2001, 11, 23), Gender.Female),
        new("youssef.ashraf@example.com", "Youssef", "Ashraf", new(1978, 1, 9), Gender.Male),
        new("nada.sameh@example.com", "Nada", "Sameh", new(1993, 5, 30), Gender.Female),
        new("mahmoud.ehab@example.com", "Mahmoud", "Ehab", new(1965, 9, 18), Gender.Male),
        new("farida.waleed@example.com", "Farida", "Waleed", new(1999, 12, 5), Gender.Female),
        new("ziad.magdy@example.com", "Ziad", "Magdy", new(2003, 4, 27), Gender.Male),
        new("rana.essam@example.com", "Rana", "Essam", new(1986, 8, 11), Gender.Female),
        new("hazem.reda@example.com", "Hazem", "Reda", new(1972, 2, 21), Gender.Male),
        new("laila.ayman@example.com", "Laila", "Ayman", new(1995, 6, 8), Gender.Female),
        new("adham.sherif@example.com", "Adham", "Sherif", new(1991, 10, 16), Gender.Male)
    ];
}
