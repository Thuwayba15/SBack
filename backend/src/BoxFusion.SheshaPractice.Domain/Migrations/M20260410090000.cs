using FluentMigrator;
using Shesha.FluentMigrator;

namespace BoxFusion.SheshaPractice.Domain.Migrations;

[Migration(20260410090000)]
public class M20260410090000 : Migration
{
    public override void Up()
    {
        Create.Table("Med_Facilities").InSchema("dbo")
            .WithColumn("Id").AsInt32().PrimaryKey().Identity()
            .WithFullAuditColumns()
            .WithColumn("Name").AsString(128).NotNullable()
            .WithColumn("Code").AsString(32).Nullable()
            .WithColumn("FacilityType").AsString(64).Nullable()
            .WithColumn("Province").AsString(64).Nullable()
            .WithColumn("District").AsString(64).Nullable()
            .WithColumn("Address").AsString(256).Nullable()
            .WithColumn("IsActive").AsBoolean().WithDefaultValue(true);

        Create.Table("Med_ClinicianFacilityAssignments").InSchema("dbo")
            .WithIdAsInt64()
            .WithFullAuditColumns()
            .WithColumn("ClinicianUserId").AsInt64().NotNullable()
            .WithColumn("FacilityId").AsInt32().NotNullable()
            .WithColumn("IsActive").AsBoolean().WithDefaultValue(true)
            .WithColumn("AssignedAt").AsDateTime().NotNullable()
            .WithColumn("Notes").AsString(512).Nullable();

        Create.Index("IX_Med_ClinicianFacilityAssignments_ClinicianUserId")
            .OnTable("Med_ClinicianFacilityAssignments").InSchema("dbo")
            .OnColumn("ClinicianUserId").Ascending();
    }

    public override void Down()
    {
        Delete.Table("Med_ClinicianFacilityAssignments").InSchema("dbo");
        Delete.Table("Med_Facilities").InSchema("dbo");
    }
}
