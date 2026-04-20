using FluentMigrator;
using Shesha.FluentMigrator;

namespace BoxFusion.SheshaPractice.Domain.Migrations;

[Migration(20260410114000)]
public class M20260410114000 : Migration
{
    public override void Up()
    {
        Create.Table("Mem_EncounterNotes").InSchema("dbo")
            .WithIdAsInt64()
            .WithFullAuditColumns()
            .WithColumn("VisitId").AsInt64().NotNullable()
            .WithColumn("CreatedByClinicianUserId").AsInt64().NotNullable()
            .WithColumn("IntakeSubjective").AsString(8000).Nullable()
            .WithColumn("Subjective").AsString(8000).Nullable()
            .WithColumn("Objective").AsString(8000).Nullable()
            .WithColumn("Assessment").AsString(8000).Nullable()
            .WithColumn("Plan").AsString(8000).Nullable()
            .WithColumn("ClinicianTimelineSummary").AsString(2000).Nullable()
            .WithColumn("PatientTimelineSummary").AsString(2000).Nullable()
            .WithColumn("Status").AsString(32).NotNullable()
            .WithColumn("FinalizedAt").AsDateTime().Nullable();

        Create.Table("Mem_ConsultationTranscripts").InSchema("dbo")
            .WithIdAsInt64()
            .WithFullAuditColumns()
            .WithColumn("EncounterNoteId").AsInt64().NotNullable()
            .WithColumn("CapturedByClinicianUserId").AsInt64().NotNullable()
            .WithColumn("InputMode").AsString(32).NotNullable()
            .WithColumn("RawTranscriptText").AsString(int.MaxValue).Nullable()
            .WithColumn("TranslatedTranscriptText").AsString(int.MaxValue).Nullable()
            .WithColumn("LanguageDetected").AsString(32).Nullable()
            .WithColumn("CapturedAt").AsDateTime().NotNullable();

        Create.Table("Mem_VitalSigns").InSchema("dbo")
            .WithIdAsInt64()
            .WithFullAuditColumns()
            .WithColumn("VisitId").AsInt64().NotNullable()
            .WithColumn("RecordedByClinicianUserId").AsInt64().NotNullable()
            .WithColumn("Phase").AsString(32).NotNullable()
            .WithColumn("IsLatest").AsBoolean().WithDefaultValue(true)
            .WithColumn("BloodPressureSystolic").AsInt32().Nullable()
            .WithColumn("BloodPressureDiastolic").AsInt32().Nullable()
            .WithColumn("HeartRate").AsInt32().Nullable()
            .WithColumn("RespiratoryRate").AsInt32().Nullable()
            .WithColumn("TemperatureCelsius").AsDecimal(18, 2).Nullable()
            .WithColumn("OxygenSaturation").AsInt32().Nullable()
            .WithColumn("BloodGlucose").AsDecimal(18, 2).Nullable()
            .WithColumn("WeightKg").AsDecimal(18, 2).Nullable()
            .WithColumn("RecordedAt").AsDateTime().NotNullable();

        Execute.Sql(@"
            IF OBJECT_ID('dbo.Med_EncounterNotes', 'U') IS NOT NULL
            BEGIN
                INSERT INTO dbo.Mem_EncounterNotes
                ([CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[VisitId],[CreatedByClinicianUserId],[IntakeSubjective],[Subjective],[Objective],[Assessment],[Plan],[ClinicianTimelineSummary],[PatientTimelineSummary],[Status],[FinalizedAt])
                SELECT [CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[VisitId],[CreatedByClinicianUserId],[IntakeSubjective],[Subjective],[Objective],[Assessment],[Plan],[ClinicianTimelineSummary],[PatientTimelineSummary],[Status],[FinalizedAt]
                FROM dbo.Med_EncounterNotes;
            END
        ");

        Execute.Sql(@"
            IF OBJECT_ID('dbo.Med_ConsultationTranscripts', 'U') IS NOT NULL
            BEGIN
                INSERT INTO dbo.Mem_ConsultationTranscripts
                ([CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[EncounterNoteId],[CapturedByClinicianUserId],[InputMode],[RawTranscriptText],[TranslatedTranscriptText],[LanguageDetected],[CapturedAt])
                SELECT [CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[EncounterNoteId],[CapturedByClinicianUserId],[InputMode],[RawTranscriptText],[TranslatedTranscriptText],[LanguageDetected],[CapturedAt]
                FROM dbo.Med_ConsultationTranscripts;
            END
        ");

        Execute.Sql(@"
            IF OBJECT_ID('dbo.Med_VitalSigns', 'U') IS NOT NULL
            BEGIN
                INSERT INTO dbo.Mem_VitalSigns
                ([CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[VisitId],[RecordedByClinicianUserId],[Phase],[IsLatest],[BloodPressureSystolic],[BloodPressureDiastolic],[HeartRate],[RespiratoryRate],[TemperatureCelsius],[OxygenSaturation],[BloodGlucose],[WeightKg],[RecordedAt])
                SELECT [CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[VisitId],[RecordedByClinicianUserId],[Phase],[IsLatest],[BloodPressureSystolic],[BloodPressureDiastolic],[HeartRate],[RespiratoryRate],[TemperatureCelsius],[OxygenSaturation],[BloodGlucose],[WeightKg],[RecordedAt]
                FROM dbo.Med_VitalSigns;
            END
        ");
    }

    public override void Down()
    {
        Delete.Table("Mem_VitalSigns").InSchema("dbo");
        Delete.Table("Mem_ConsultationTranscripts").InSchema("dbo");
        Delete.Table("Mem_EncounterNotes").InSchema("dbo");
    }
}
