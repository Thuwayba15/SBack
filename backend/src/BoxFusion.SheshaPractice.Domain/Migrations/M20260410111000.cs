using FluentMigrator;
using Shesha.FluentMigrator;

namespace BoxFusion.SheshaPractice.Domain.Migrations;

[Migration(20260410111000)]
public class M20260410111000 : Migration
{
    public override void Up()
    {
        Create.Table("Mem_MedFacilities").InSchema("dbo")
            .WithIdAsInt32()
            .WithFullAuditColumns()
            .WithColumn("Name").AsString(128).NotNullable()
            .WithColumn("Code").AsString(32).Nullable()
            .WithColumn("FacilityType").AsString(64).Nullable()
            .WithColumn("Province").AsString(64).Nullable()
            .WithColumn("District").AsString(64).Nullable()
            .WithColumn("Address").AsString(256).Nullable()
            .WithColumn("IsActive").AsBoolean().WithDefaultValue(true);

        Insert.IntoTable("Mem_MedFacilities").InSchema("dbo")
            .Row(new
            {
                CreationTime = System.DateTime.UtcNow,
                IsDeleted = false,
                Name = "Chris Hani Baragwanath Academic Hospital",
                Code = "CHBAH",
                FacilityType = "Hospital",
                Province = "Gauteng",
                District = "Johannesburg",
                Address = "Soweto, Johannesburg",
                IsActive = true
            });

        Insert.IntoTable("Mem_MedFacilities").InSchema("dbo")
            .Row(new
            {
                CreationTime = System.DateTime.UtcNow,
                IsDeleted = false,
                Name = "Charlotte Maxeke Johannesburg Academic Hospital",
                Code = "CMJAH",
                FacilityType = "Hospital",
                Province = "Gauteng",
                District = "Johannesburg",
                Address = "Parktown, Johannesburg",
                IsActive = true
            });

        Insert.IntoTable("Mem_MedFacilities").InSchema("dbo")
            .Row(new
            {
                CreationTime = System.DateTime.UtcNow,
                IsDeleted = false,
                Name = "Helen Joseph Hospital",
                Code = "HJH",
                FacilityType = "Hospital",
                Province = "Gauteng",
                District = "Johannesburg",
                Address = "Auckland Park, Johannesburg",
                IsActive = true
            });
    }

    public override void Down()
    {
        Delete.Table("Mem_MedFacilities").InSchema("dbo");
    }
}
