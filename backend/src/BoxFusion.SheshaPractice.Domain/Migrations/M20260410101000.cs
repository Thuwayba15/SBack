using FluentMigrator;

namespace BoxFusion.SheshaPractice.Domain.Migrations;

[Migration(20260410101000)]
public class M20260410101000 : Migration
{
    public override void Up()
    {
        Create.Index("IX_Med_UserRegistrationProfiles_UserId")
            .OnTable("Med_UserRegistrationProfiles").InSchema("dbo")
            .OnColumn("UserId").Ascending()
            .WithOptions().Unique();

        Create.Index("IX_Med_UserRegistrationProfiles_ApprovalStatus")
            .OnTable("Med_UserRegistrationProfiles").InSchema("dbo")
            .OnColumn("ApprovalStatus").Ascending();

        Create.Index("IX_Med_UserRegistrationProfiles_AccountType")
            .OnTable("Med_UserRegistrationProfiles").InSchema("dbo")
            .OnColumn("AccountType").Ascending();

        Create.Index("IX_Med_UserRegistrationProfiles_RegistrationNumber")
            .OnTable("Med_UserRegistrationProfiles").InSchema("dbo")
            .OnColumn("RegistrationNumber").Ascending();

        Create.Index("IX_Med_UserRegistrationProfiles_IdNumber")
            .OnTable("Med_UserRegistrationProfiles").InSchema("dbo")
            .OnColumn("IdNumber").Ascending();
    }

    public override void Down()
    {
        Delete.Index("IX_Med_UserRegistrationProfiles_IdNumber").OnTable("Med_UserRegistrationProfiles").InSchema("dbo");
        Delete.Index("IX_Med_UserRegistrationProfiles_RegistrationNumber").OnTable("Med_UserRegistrationProfiles").InSchema("dbo");
        Delete.Index("IX_Med_UserRegistrationProfiles_AccountType").OnTable("Med_UserRegistrationProfiles").InSchema("dbo");
        Delete.Index("IX_Med_UserRegistrationProfiles_ApprovalStatus").OnTable("Med_UserRegistrationProfiles").InSchema("dbo");
        Delete.Index("IX_Med_UserRegistrationProfiles_UserId").OnTable("Med_UserRegistrationProfiles").InSchema("dbo");
    }
}
