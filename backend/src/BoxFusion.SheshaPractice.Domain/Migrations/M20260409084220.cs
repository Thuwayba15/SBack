using FluentMigrator;
using Shesha.FluentMigrator;
using System;

namespace BoxFusion.SheshaPractice.Domain.Migrations
{
    [Migration(20260409084220)]
    public class M20260409084220 : OneWayMigration
    {
        /// <summary>
        /// Code to execute when executing the migrations
        /// </summary>
        public override void Up()
        {
            Alter.Table("Core_Persons").InSchema("dbo")
                .AddColumn("practice_MembershipNumber").AsString(500).Nullable()
                .AddColumn("practice_MembershipStartDate").AsDateTime().Nullable()
                .AddColumn("practice_MembershipEndDate").AsDateTime().Nullable()
                .AddColumn("practice_MembershipStatusLkp").AsInt64().Nullable()
                .AddColumn("practice_IdDocumentId").AsGuid().Nullable();

            Create.Index("IX_Persons_practice_IdDocumentId")
               .OnTable("Core_Persons").InSchema("dbo")
               .OnColumn("practice_IdDocumentId").Ascending();

            Create.ForeignKey("FK_Persons_Frwk_StoredFiles_practice_IdDocumentId")
                .FromTable("Core_Persons").InSchema("dbo").ForeignColumn("practice_IdDocumentId")
                .ToTable("stored_Files").InSchema("frwk").PrimaryColumn("id");
            // DO NOT ADD AN FK LIKE THIS : Alter.Table("Core_Persons").AddForeignKeyColumn("seeSpec_IdDocumentId", "Frwk_StoredFiles").Nullable();

        }
    }
}
