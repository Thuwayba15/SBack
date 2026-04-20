using FluentMigrator;
using Shesha.FluentMigrator;

namespace BoxFusion.SheshaPractice.Domain.Migrations;

[Migration(20260410092000)]
public class M20260410092000 : Migration
{
    public override void Up()
    {
        Create.Table("Med_Visits").InSchema("dbo")
            .WithIdAsInt64()
            .WithFullAuditColumns()
            .WithColumn("PatientUserId").AsInt64().NotNullable()
            .WithColumn("FacilityId").AsInt32().Nullable()
            .WithColumn("AssignedClinicianUserId").AsInt64().Nullable()
            .WithColumn("VisitDate").AsDateTime().NotNullable()
            .WithColumn("Status").AsString(64).NotNullable()
            .WithColumn("PathwayKey").AsString(128).NotNullable();

        Create.Table("Med_SymptomIntakes").InSchema("dbo")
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

        Create.Table("Med_TriageAssessments").InSchema("dbo")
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
    }

    public override void Down()
    {
        Delete.Table("Med_TriageAssessments").InSchema("dbo");
        Delete.Table("Med_SymptomIntakes").InSchema("dbo");
        Delete.Table("Med_Visits").InSchema("dbo");
    }
}
