using Basemix.Lib.Settings.Persistence;
using Basemix.Tests.sdk;
using Shouldly;

namespace Basemix.Tests.Integration;

public class SqliteOptionsRepositoryTests : SqliteIntegration
{
    private readonly SqliteOptionsRepository repository;

    public SqliteOptionsRepositoryTests(SqliteFixture fixture) : base(fixture)
    {
        this.repository = new SqliteOptionsRepository(fixture.GetConnection);
    }
    
    [Fact]
    public async Task Get_death_reasons_returns_all_default_reasons_in_alphabetical_order()
    {
        static DeathReason Builtin(long id, string slug, string reason) =>
            new(id, $"basemix:builtin:{slug}", reason, true, false);

        var expected = new List<DeathReason>
        {
            Builtin(11, "abscess", "Abscess"),
            Builtin(12, "abscess_facial", "Abscess - Facial"),
            Builtin(1, "accident", "Accident"),
            Builtin(14, "birthing_difficulties", "Birthing Difficulties"),
            Builtin(19, "heart", "Heart"),
            Builtin(20, "heart_heart_failure", "Heart - Heart Failure"),
            Builtin(24, "infection", "Infection"),
            Builtin(25, "infection_systemic", "Infection - Systemic"),
            Builtin(29, "malocclusion", "Malocclusion"),
            Builtin(21, "neurological", "Neurological"),
            Builtin(22, "neurological_pituitary_brain_tumour", "Neurological - Pituitary/Brain tumour"),
            Builtin(23, "neurological_stroke", "Neurological - Stroke"),
            Builtin(27, "operation_complications", "Operation - Complications"),
            Builtin(28, "operation_post_op_complications", "Operation - Post-op complications"),
            Builtin(13, "pregnancy", "Pregnancy"),
            Builtin(17, "renal", "Renal"),
            Builtin(18, "renal_kidney_failure", "Renal - Kidney Failure"),
            Builtin(7, "respiratory", "Respiratory"),
            Builtin(9, "respiratory_acute", "Respiratory - Acute"),
            Builtin(8, "respiratory_chronic", "Respiratory - Chronic"),
            Builtin(10, "respiratory_consolidated_lungs", "Respiratory - Consolidated Lungs"),
            Builtin(26, "sudden_death", "Sudden Death"),
            Builtin(2, "tumor_mass", "Tumor/Mass"),
            Builtin(3, "tumor_mass_abdominal", "Tumor/Mass - Abdominal"),
            Builtin(6, "tumor_mass_bladder", "Tumor/Mass - Bladder"),
            Builtin(4, "tumor_mass_mammary", "Tumor/Mass - Mammary"),
            Builtin(5, "tumor_mass_zymbals_gland", "Tumor/Mass - Zymbal's Gland"),
            Builtin(15, "urinary_tract", "Urinary Tract"),
            Builtin(16, "urinary_tract_infection", "Urinary Tract - Infection"),
            Builtin(30, "virus", "Virus"),
            Builtin(32, "virus_sdav", "Virus - SDAV"),
            Builtin(31, "virus_sendai", "Virus - Sendai"),
        };

        var reasons = await this.repository.GetDeathReasons();
        
        reasons.ShouldBeEquivalentTo(expected);
    }
}
