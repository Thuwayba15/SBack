using FluentMigrator;
using Shesha.FluentMigrator;

namespace BoxFusion.SheshaPractice.Domain.Migrations;

[Migration(20260410113000)]
public class M20260410113000 : Migration
{
    public override void Up()
    {
        Create.Table("Mem_QueueTickets").InSchema("dbo")
            .WithIdAsInt64()
            .WithFullAuditColumns()
            .WithColumn("FacilityId").AsInt32().NotNullable()
            .WithColumn("VisitId").AsInt64().NotNullable()
            .WithColumn("TriageAssessmentId").AsInt64().NotNullable()
            .WithColumn("QueueDate").AsDateTime().NotNullable()
            .WithColumn("QueueNumber").AsInt32().NotNullable()
            .WithColumn("QueueStatus").AsString(32).NotNullable()
            .WithColumn("CurrentStage").AsString(64).NotNullable()
            .WithColumn("IsActive").AsBoolean().WithDefaultValue(true)
            .WithColumn("EnteredQueueAt").AsDateTime().NotNullable()
            .WithColumn("CalledAt").AsDateTime().Nullable()
            .WithColumn("ConsultationStartedAt").AsDateTime().Nullable()
            .WithColumn("ConsultationStartedByClinicianUserId").AsInt64().Nullable()
            .WithColumn("CompletedAt").AsDateTime().Nullable()
            .WithColumn("CancelledAt").AsDateTime().Nullable()
            .WithColumn("AssignedRoom").AsString(64).Nullable()
            .WithColumn("CurrentClinicianUserId").AsInt64().Nullable()
            .WithColumn("LastStatusChangedAt").AsDateTime().NotNullable();

        Create.Table("Mem_QueueEvents").InSchema("dbo")
            .WithIdAsInt64()
            .WithFullAuditColumns()
            .WithColumn("QueueTicketId").AsInt64().NotNullable()
            .WithColumn("EventType").AsString(64).NotNullable()
            .WithColumn("OldStatus").AsString(32).Nullable()
            .WithColumn("NewStatus").AsString(32).Nullable()
            .WithColumn("ChangedByClinicianUserId").AsInt64().Nullable()
            .WithColumn("Notes").AsString(2000).Nullable()
            .WithColumn("EventAt").AsDateTime().NotNullable();

        Execute.Sql(@"
            IF OBJECT_ID('dbo.Med_QueueTickets', 'U') IS NOT NULL
            BEGIN
                INSERT INTO dbo.Mem_QueueTickets
                ([CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[FacilityId],[VisitId],[TriageAssessmentId],[QueueDate],[QueueNumber],[QueueStatus],[CurrentStage],[IsActive],[EnteredQueueAt],[CalledAt],[ConsultationStartedAt],[ConsultationStartedByClinicianUserId],[CompletedAt],[CancelledAt],[AssignedRoom],[CurrentClinicianUserId],[LastStatusChangedAt])
                SELECT [CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[FacilityId],[VisitId],[TriageAssessmentId],[QueueDate],[QueueNumber],[QueueStatus],[CurrentStage],[IsActive],[EnteredQueueAt],[CalledAt],[ConsultationStartedAt],[ConsultationStartedByClinicianUserId],[CompletedAt],[CancelledAt],[AssignedRoom],[CurrentClinicianUserId],[LastStatusChangedAt]
                FROM dbo.Med_QueueTickets;
            END
        ");

        Execute.Sql(@"
            IF OBJECT_ID('dbo.Med_QueueEvents', 'U') IS NOT NULL
            BEGIN
                INSERT INTO dbo.Mem_QueueEvents
                ([CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[QueueTicketId],[EventType],[OldStatus],[NewStatus],[ChangedByClinicianUserId],[Notes],[EventAt])
                SELECT [CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[QueueTicketId],[EventType],[OldStatus],[NewStatus],[ChangedByClinicianUserId],[Notes],[EventAt]
                FROM dbo.Med_QueueEvents;
            END
        ");
    }

    public override void Down()
    {
        Delete.Table("Mem_QueueEvents").InSchema("dbo");
        Delete.Table("Mem_QueueTickets").InSchema("dbo");
    }
}
