using FluentMigrator;
using Shesha.FluentMigrator;

namespace BoxFusion.SheshaPractice.Domain.Migrations;

[Migration(20260410115000)]
public class M20260410115000 : Migration
{
    public override void Up()
    {
        Create.Table("Mem_ClinicianFacilityAssignments").InSchema("dbo")
            .WithIdAsInt64()
            .WithFullAuditColumns()
            .WithColumn("ClinicianUserId").AsInt64().NotNullable()
            .WithColumn("FacilityId").AsInt32().NotNullable()
            .WithColumn("IsActive").AsBoolean().WithDefaultValue(true)
            .WithColumn("AssignedAt").AsDateTime().NotNullable()
            .WithColumn("Notes").AsString(512).Nullable();

        Create.Index("IX_Mem_ClinicianFacilityAssignments_ClinicianUserId")
            .OnTable("Mem_ClinicianFacilityAssignments").InSchema("dbo")
            .OnColumn("ClinicianUserId").Ascending();

        Create.Table("Mem_PatientAccessGrants").InSchema("dbo")
            .WithIdAsInt64()
            .WithFullAuditColumns()
            .WithColumn("PatientUserId").AsInt64().NotNullable()
            .WithColumn("ClinicianUserId").AsInt64().NotNullable()
            .WithColumn("VisitId").AsInt64().Nullable()
            .WithColumn("FacilityId").AsInt32().Nullable()
            .WithColumn("IsActive").AsBoolean().WithDefaultValue(true)
            .WithColumn("GrantedAt").AsDateTime().NotNullable()
            .WithColumn("ExpiresAt").AsDateTime().Nullable()
            .WithColumn("Reason").AsString(512).NotNullable();

        Create.Table("Mem_PatientAccessAudits").InSchema("dbo")
            .WithIdAsInt64()
            .WithFullAuditColumns()
            .WithColumn("PatientUserId").AsInt64().NotNullable()
            .WithColumn("ClinicianUserId").AsInt64().NotNullable()
            .WithColumn("VisitId").AsInt64().Nullable()
            .WithColumn("FacilityId").AsInt32().Nullable()
            .WithColumn("AccessType").AsString(64).NotNullable()
            .WithColumn("AccessReason").AsString(64).NotNullable()
            .WithColumn("Notes").AsString(512).Nullable()
            .WithColumn("AccessedAt").AsDateTime().NotNullable();

        Execute.Sql(@"
            IF OBJECT_ID('dbo.Med_ClinicianFacilityAssignments', 'U') IS NOT NULL
            BEGIN
                INSERT INTO dbo.Mem_ClinicianFacilityAssignments
                ([CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[ClinicianUserId],[FacilityId],[IsActive],[AssignedAt],[Notes])
                SELECT [CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[ClinicianUserId],[FacilityId],[IsActive],[AssignedAt],[Notes]
                FROM dbo.Med_ClinicianFacilityAssignments;
            END
        ");

        Execute.Sql(@"
            IF OBJECT_ID('dbo.Med_PatientAccessGrants', 'U') IS NOT NULL
            BEGIN
                INSERT INTO dbo.Mem_PatientAccessGrants
                ([CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[PatientUserId],[ClinicianUserId],[VisitId],[FacilityId],[IsActive],[GrantedAt],[ExpiresAt],[Reason])
                SELECT [CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[PatientUserId],[ClinicianUserId],[VisitId],[FacilityId],[IsActive],[GrantedAt],[ExpiresAt],[Reason]
                FROM dbo.Med_PatientAccessGrants;
            END
        ");

        Execute.Sql(@"
            IF OBJECT_ID('dbo.Med_PatientAccessAudits', 'U') IS NOT NULL
            BEGIN
                INSERT INTO dbo.Mem_PatientAccessAudits
                ([CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[PatientUserId],[ClinicianUserId],[VisitId],[FacilityId],[AccessType],[AccessReason],[Notes],[AccessedAt])
                SELECT [CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[PatientUserId],[ClinicianUserId],[VisitId],[FacilityId],[AccessType],[AccessReason],[Notes],[AccessedAt]
                FROM dbo.Med_PatientAccessAudits;
            END
        ");
    }

    public override void Down()
    {
        Delete.Table("Mem_PatientAccessAudits").InSchema("dbo");
        Delete.Table("Mem_PatientAccessGrants").InSchema("dbo");
        Delete.Index("IX_Mem_ClinicianFacilityAssignments_ClinicianUserId").OnTable("Mem_ClinicianFacilityAssignments").InSchema("dbo");
        Delete.Table("Mem_ClinicianFacilityAssignments").InSchema("dbo");
    }
}
