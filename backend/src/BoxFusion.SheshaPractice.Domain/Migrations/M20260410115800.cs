using FluentMigrator;

namespace BoxFusion.SheshaPractice.Domain.Migrations;

[Migration(20260410115800)]
public class M20260410115800 : Migration
{
    public override void Up()
    {
        RebuildLongIdTableWithoutIdentity("Mem_ClinicianFacilityAssignments");
        RebuildLongIdTableWithoutIdentity("Mem_PatientAccessGrants");
        RebuildLongIdTableWithoutIdentity("Mem_PatientAccessAudits");
        RebuildLongIdTableWithoutIdentity("Mem_UserRegistrationProfiles");
    }

    public override void Down()
    {
    }

    private void RebuildLongIdTableWithoutIdentity(string tableName)
    {
        Execute.Sql($@"
            IF OBJECT_ID('dbo.{tableName}', 'U') IS NOT NULL
            BEGIN
                SELECT TOP 0 * INTO dbo.{tableName}_Tmp FROM dbo.{tableName};

                DECLARE @dropPkSql NVARCHAR(MAX);
                SELECT @dropPkSql = 'ALTER TABLE dbo.{tableName}_Tmp DROP CONSTRAINT [' + kc.name + ']'
                FROM sys.key_constraints kc
                WHERE kc.parent_object_id = OBJECT_ID('dbo.{tableName}_Tmp')
                  AND kc.type = 'PK';

                IF @dropPkSql IS NOT NULL EXEC(@dropPkSql);

                ALTER TABLE dbo.{tableName}_Tmp DROP COLUMN Id;
                ALTER TABLE dbo.{tableName}_Tmp ADD Id BIGINT NOT NULL;
                ALTER TABLE dbo.{tableName}_Tmp ADD CONSTRAINT PK_{tableName}_Tmp PRIMARY KEY (Id);

                DECLARE @columnList NVARCHAR(MAX);
                SELECT @columnList = STUFF((
                    SELECT ',[' + c.name + ']'
                    FROM sys.columns c
                    WHERE c.object_id = OBJECT_ID('dbo.{tableName}')
                      AND c.name <> 'Id'
                    ORDER BY c.column_id
                    FOR XML PATH(''), TYPE
                ).value('.', 'NVARCHAR(MAX)'), 1, 1, '');

                DECLARE @copySql NVARCHAR(MAX) = '
                    INSERT INTO dbo.{tableName}_Tmp ([Id],' + @columnList + ')
                    SELECT [Id],' + @columnList + '
                    FROM dbo.{tableName};';
                EXEC(@copySql);

                DROP TABLE dbo.{tableName};
                EXEC sp_rename 'dbo.{tableName}_Tmp', '{tableName}';
            END
        ");
    }
}
