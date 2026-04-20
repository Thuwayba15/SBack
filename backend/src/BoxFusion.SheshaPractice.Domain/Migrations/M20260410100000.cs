using FluentMigrator;
using Shesha.FluentMigrator;

namespace BoxFusion.SheshaPractice.Domain.Migrations;

[Migration(20260410100000)]
public class M20260410100000 : Migration
{
    public override void Up()
    {
        Create.Table("Med_UserRegistrationProfiles").InSchema("dbo")
            .WithIdAsInt64()
            .WithFullAuditColumns()
            .WithColumn("UserId").AsInt64().NotNullable()
            .WithColumn("AccountType").AsString(32).NotNullable()
            .WithColumn("RequestedRegistrationRole").AsString(32).NotNullable()
            .WithColumn("IsClinicianApprovalPending").AsBoolean().WithDefaultValue(false)
            .WithColumn("ApprovalStatus").AsString(32).NotNullable()
            .WithColumn("ApprovalDecisionReason").AsString(512).Nullable()
            .WithColumn("ProfessionType").AsString(32).Nullable()
            .WithColumn("RegulatoryBody").AsString(32).Nullable()
            .WithColumn("RegistrationNumber").AsString(64).Nullable()
            .WithColumn("IdNumber").AsString(32).Nullable()
            .WithColumn("DateOfBirth").AsDateTime().Nullable()
            .WithColumn("RequestedFacilityId").AsInt32().Nullable()
            .WithColumn("RequestedFacilityName").AsString(128).Nullable()
            .WithColumn("ClinicianFacilityId").AsInt32().Nullable()
            .WithColumn("ClinicianSubmittedAt").AsDateTime().Nullable()
            .WithColumn("ClinicianApprovedAt").AsDateTime().Nullable()
            .WithColumn("ClinicianApprovedByUserId").AsInt64().Nullable()
            .WithColumn("ClinicianDeclinedAt").AsDateTime().Nullable()
            .WithColumn("ClinicianDeclinedByUserId").AsInt64().Nullable();
    }

    public override void Down()
    {
        Delete.Table("Med_UserRegistrationProfiles").InSchema("dbo");
    }
}
