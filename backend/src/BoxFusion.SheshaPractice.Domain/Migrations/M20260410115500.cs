using FluentMigrator;
using Shesha.FluentMigrator;

namespace BoxFusion.SheshaPractice.Domain.Migrations;

[Migration(20260410115500)]
public class M20260410115500 : Migration
{
    public override void Up()
    {
        Create.Table("Mem_UserRegistrationProfiles").InSchema("dbo")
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

        Create.Index("IX_Mem_UserRegistrationProfiles_UserId")
            .OnTable("Mem_UserRegistrationProfiles").InSchema("dbo")
            .OnColumn("UserId").Ascending();

        Create.Index("IX_Mem_UserRegistrationProfiles_ApprovalStatus")
            .OnTable("Mem_UserRegistrationProfiles").InSchema("dbo")
            .OnColumn("ApprovalStatus").Ascending();

        Create.Index("IX_Mem_UserRegistrationProfiles_AccountType")
            .OnTable("Mem_UserRegistrationProfiles").InSchema("dbo")
            .OnColumn("AccountType").Ascending();

        Create.Index("IX_Mem_UserRegistrationProfiles_RegistrationNumber")
            .OnTable("Mem_UserRegistrationProfiles").InSchema("dbo")
            .OnColumn("RegistrationNumber").Ascending();

        Create.Index("IX_Mem_UserRegistrationProfiles_IdNumber")
            .OnTable("Mem_UserRegistrationProfiles").InSchema("dbo")
            .OnColumn("IdNumber").Ascending();

        Execute.Sql(@"
            IF OBJECT_ID('dbo.Med_UserRegistrationProfiles', 'U') IS NOT NULL
            BEGIN
                INSERT INTO dbo.Mem_UserRegistrationProfiles
                ([CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[UserId],[AccountType],[RequestedRegistrationRole],[IsClinicianApprovalPending],[ApprovalStatus],[ApprovalDecisionReason],[ProfessionType],[RegulatoryBody],[RegistrationNumber],[IdNumber],[DateOfBirth],[RequestedFacilityId],[RequestedFacilityName],[ClinicianFacilityId],[ClinicianSubmittedAt],[ClinicianApprovedAt],[ClinicianApprovedByUserId],[ClinicianDeclinedAt],[ClinicianDeclinedByUserId])
                SELECT [CreationTime],[CreatorUserId],[LastModificationTime],[LastModifierUserId],[IsDeleted],[DeleterUserId],[DeletionTime],[UserId],[AccountType],[RequestedRegistrationRole],[IsClinicianApprovalPending],[ApprovalStatus],[ApprovalDecisionReason],[ProfessionType],[RegulatoryBody],[RegistrationNumber],[IdNumber],[DateOfBirth],[RequestedFacilityId],[RequestedFacilityName],[ClinicianFacilityId],[ClinicianSubmittedAt],[ClinicianApprovedAt],[ClinicianApprovedByUserId],[ClinicianDeclinedAt],[ClinicianDeclinedByUserId]
                FROM dbo.Med_UserRegistrationProfiles;
            END
        ");
    }

    public override void Down()
    {
        Delete.Index("IX_Mem_UserRegistrationProfiles_IdNumber").OnTable("Mem_UserRegistrationProfiles").InSchema("dbo");
        Delete.Index("IX_Mem_UserRegistrationProfiles_RegistrationNumber").OnTable("Mem_UserRegistrationProfiles").InSchema("dbo");
        Delete.Index("IX_Mem_UserRegistrationProfiles_AccountType").OnTable("Mem_UserRegistrationProfiles").InSchema("dbo");
        Delete.Index("IX_Mem_UserRegistrationProfiles_ApprovalStatus").OnTable("Mem_UserRegistrationProfiles").InSchema("dbo");
        Delete.Index("IX_Mem_UserRegistrationProfiles_UserId").OnTable("Mem_UserRegistrationProfiles").InSchema("dbo");
        Delete.Table("Mem_UserRegistrationProfiles").InSchema("dbo");
    }
}
