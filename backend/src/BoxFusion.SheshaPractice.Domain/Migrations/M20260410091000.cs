using FluentMigrator;
using Shesha.FluentMigrator;

namespace BoxFusion.SheshaPractice.Domain.Migrations;

[Migration(20260410091000)]
public class M20260410091000 : Migration
{
    public override void Up()
    {
        Create.Table("Med_PatientAccessGrants").InSchema("dbo")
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

        Create.Table("Med_PatientAccessAudits").InSchema("dbo")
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
    }

    public override void Down()
    {
        Delete.Table("Med_PatientAccessAudits").InSchema("dbo");
        Delete.Table("Med_PatientAccessGrants").InSchema("dbo");
    }
}
