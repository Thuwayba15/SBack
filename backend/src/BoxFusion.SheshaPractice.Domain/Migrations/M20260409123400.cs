using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FluentMigrator;
using Shesha.FluentMigrator;

namespace BoxFusion.SheshaPractice.Domain.Migrations
{
    [Migration(20260409123400)]
    public class M20260409123400 : Migration
    {
        /// <summary>
        /// Code to execute when executing the migrations
        /// </summary>
        public override void Up()
        {
            Create.Table("Mem_MembershipPayments").InSchema("dbo")
                .WithIdAsGuid()
                .WithFullAuditColumns()
                .WithColumn("MemberId").AsGuid().Nullable()
                .WithColumn("Amount").AsDouble().Nullable()
                .WithColumn("PaymentDate").AsDateTime().Nullable();

            Create.Index("IX_Mem_MembershipPayments_MemberId")
                .OnTable("Mem_MembershipPayments").InSchema("dbo")
                .OnColumn("MemberId").Ascending();

            Create.ForeignKey("FK_Mem_MembershipPayments_Core_Persons_MemberId")
                .FromTable("Mem_MembershipPayments").InSchema("dbo").ForeignColumn("MemberId")
                .ToTable("Core_Persons").InSchema("dbo").PrimaryColumn("Id");
        }
        /// <summary>
        /// Code to execute when rolling back the migration
        /// </summary>
        public override void Down()
        {
            throw new NotImplementedException();
        }
    }
}
