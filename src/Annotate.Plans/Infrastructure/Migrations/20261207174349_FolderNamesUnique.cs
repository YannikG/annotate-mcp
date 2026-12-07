using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Annotate.Plans.Infrastructure.Migrations
{
    /// <inheritdoc />
    partial class FolderNamesUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Siblings that already differ only in case keep the first name; the others get their id appended,
            // so the index below can be created. The index is an expression index, which the EF model cannot hold.
            migrationBuilder.Sql(
                """
                UPDATE folders
                SET name = substr(name, 1, 63) || ' ' || id
                WHERE EXISTS (
                    SELECT 1
                    FROM folders AS other
                    WHERE other.project_id = folders.project_id
                      AND ifnull(other.parent_id, '') = ifnull(folders.parent_id, '')
                      AND other.name = folders.name COLLATE NOCASE
                      AND other.rowid < folders.rowid);
                """);
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX IX_folders_sibling_name ON folders (project_id, ifnull(parent_id, ''), name COLLATE NOCASE);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IX_folders_sibling_name;");
        }
    }
}
