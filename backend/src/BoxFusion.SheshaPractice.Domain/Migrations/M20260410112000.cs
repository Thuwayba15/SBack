using FluentMigrator;
using Shesha.FluentMigrator;

namespace BoxFusion.SheshaPractice.Domain.Migrations;

[Migration(20260410112000)]
public class M20260410112000 : Migration
{
    public override void Up()
    {
        Create.Table("Mem_Visits").InSchema("dbo")
            .WithIdAsInt64()
            .WithFullAuditColumns()
            .WithColumn("PatientUserId").AsInt64().NotNullable()
            .WithColumn("FacilityId").AsInt32().Nullable()
            .WithColumn("AssignedClinicianUserId").AsInt64().Nullable()
            .WithColumn("VisitDate").AsDateTime().NotNullable()
            .WithColumn("Status").AsString(64).NotNullable()
            .WithColumn("PathwayKey").AsString(128).NotNullable();

        Create.Table("Mem_SymptomIntakes").InSchema("dbo")
            .WithIdAsInt64()
            .WithFullAuditColumns()
            .WithColumn("VisitId").AsInt64().NotNullable()
            .WithColumn("FreeTextComplaint").AsString(4000).Nullable()
            .WithColumn("SelectedSymptoms").AsString(2000).Nullable()
            .WithColumn("ExtractedPrimarySymptoms").AsString(2000).Nullable()
            .WithColumn("ExtractionSource").AsString(64).Nullable()
            .WithColumn("MappedInputValues").AsString(4000).Nullable()
            .WithColumn("FollowUpAnswersJson").AsString(int.MaxValue).Nullable()
            .WithColumn("SubjectiveSummary").AsString(4000).Nullable()
            .WithColumn("SubmittedAt").AsDateTime().NotNullable();

        Create.Table("Mem_TriageAssessments").InSchema("dbo")
            .WithIdAsInt64()
            .WithFullAuditColumns()
            .WithColumn("VisitId").AsInt64().NotNullable()
            .WithColumn("UrgencyLevel").AsString(32).NotNullable()
            .WithColumn("PriorityScore").AsDecimal(18, 2).NotNullable()
            .WithColumn("Explanation").AsString(2000).NotNullable()
            .WithColumn("RedFlagsDetected").AsString(2000).Nullable()
            .WithColumn("PositionPending").AsBoolean().WithDefaultValue(false)
            .WithColumn("QueueMessage").AsString(512).NotNullable()
            .WithColumn("LastQueueUpdatedAt").AsDateTime().NotNullable()
            .WithColumn("AssessedAt").AsDateTime().NotNullable();

        Execute.Sql(@"
            IF OBJECT_ID('dbo.Med_Visits', 'U') IS NOT NULL
            BEGIN
                INSERT INTO dbo.Mem_Visits
                ([CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[PatientUserId],[FacilityId],[AssignedClinicianUserId],[VisitDate],[Status],[PathwayKey])
                SELECT [CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[PatientUserId],[FacilityId],[AssignedClinicianUserId],[VisitDate],[Status],[PathwayKey]
                FROM dbo.Med_Visits;
            END
        ");

        Execute.Sql(@"
            IF OBJECT_ID('dbo.Med_SymptomIntakes', 'U') IS NOT NULL
            BEGIN
                INSERT INTO dbo.Mem_SymptomIntakes
                ([CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[VisitId],[FreeTextComplaint],[SelectedSymptoms],[ExtractedPrimarySymptoms],[ExtractionSource],[MappedInputValues],[FollowUpAnswersJson],[SubjectiveSummary],[SubmittedAt])
                SELECT [CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[VisitId],[FreeTextComplaint],[SelectedSymptoms],[ExtractedPrimarySymptoms],[ExtractionSource],[MappedInputValues],[FollowUpAnswersJson],[SubjectiveSummary],[SubmittedAt]
                FROM dbo.Med_SymptomIntakes;
            END
        ");

        Execute.Sql(@"
            IF OBJECT_ID('dbo.Med_TriageAssessments', 'U') IS NOT NULL
            BEGIN
                INSERT INTO dbo.Mem_TriageAssessments
                ([CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[VisitId],[UrgencyLevel],[PriorityScore],[Explanation],[RedFlagsDetected],[PositionPending],[QueueMessage],[LastQueueUpdatedAt],[AssessedAt])
                SELECT [CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[VisitId],[UrgencyLevel],[PriorityScore],[Explanation],[RedFlagsDetected],[PositionPending],[QueueMessage],[LastQueueUpdatedAt],[AssessedAt]
                FROM dbo.Med_TriageAssessments;
            END
        ");
    }

    public override void Down()
    {
        Delete.Table("Mem_TriageAssessments").InSchema("dbo");
        Delete.Table("Mem_SymptomIntakes").InSchema("dbo");
        Delete.Table("Mem_Visits").InSchema("dbo");
    }
}
