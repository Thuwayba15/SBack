using FluentMigrator;

namespace BoxFusion.SheshaPractice.Domain.Migrations;

[Migration(20260410110000)]
public class M20260410110000 : Migration
{
    public override void Up()
    {
        Insert.IntoTable("Med_Facilities").InSchema("dbo")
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

        Insert.IntoTable("Med_Facilities").InSchema("dbo")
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

        Insert.IntoTable("Med_Facilities").InSchema("dbo")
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
        Delete.FromTable("Med_Facilities").InSchema("dbo").Row(new { Code = "CHBAH" });
        Delete.FromTable("Med_Facilities").InSchema("dbo").Row(new { Code = "CMJAH" });
        Delete.FromTable("Med_Facilities").InSchema("dbo").Row(new { Code = "HJH" });
    }
}
