using FluentMigrator;
using Shesha.FluentMigrator;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Domain.Migrations
{
    [Migration(20260409092000)]
    public class M20260409092000 : OneWayMigration
    {
        /// <summary>
        /// Code to execute when executing the migrations
        /// </summary>
        public override void Up()
        {
            Alter.Table("Core_Persons").InSchema("dbo")
                .AddColumn("Mem_MembershipNumber").AsString(500).Nullable()
                .AddColumn("Mem_MembershipStartDate").AsDateTime().Nullable()
                .AddColumn("Mem_MembershipEndDate").AsDateTime().Nullable()
                .AddColumn("Mem_MembershipStatusLkp").AsInt64().Nullable()
                .AddColumn("Mem_IdDocumentId").AsGuid().Nullable();

            Create.Index("IX_Persons_Mem_IdDocumentId")
               .OnTable("Core_Persons").InSchema("dbo")
               .OnColumn("Mem_IdDocumentId").Ascending();

            Create.ForeignKey("FK_Persons_Frwk_StoredFiles_Mem_IdDocumentId")
                .FromTable("Core_Persons").InSchema("dbo").ForeignColumn("Mem_IdDocumentId")
                .ToTable("stored_Files").InSchema("frwk").PrimaryColumn("id");
            // DO NOT ADD AN FK LIKE THIS : Alter.Table("Core_Persons").AddForeignKeyColumn("seeSpec_IdDocumentId", "Frwk_StoredFiles").Nullable();

        }
    }
}
