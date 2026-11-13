using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LinerNotes.DataAccess.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExpandCompleteDiscoveryCoverage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_DiscoveryBatches_Coverage",
                table: "DiscoveryBatches");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DiscoveryBatches_Coverage",
                table: "DiscoveryBatches",
                sql: "\"CoverageJson\" IS NULL OR octet_length(\"CoverageJson\"::text)<=524288");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
DO $$ BEGIN
 IF EXISTS (SELECT 1 FROM public."DiscoveryBatches" WHERE octet_length("CoverageJson"::text) > 262144) THEN
  RAISE EXCEPTION 'discovery_coverage_downgrade_requires_reviewed_recovery';
 END IF;
END $$;
""");
            migrationBuilder.DropCheckConstraint(
                name: "CK_DiscoveryBatches_Coverage",
                table: "DiscoveryBatches");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DiscoveryBatches_Coverage",
                table: "DiscoveryBatches",
                sql: "\"CoverageJson\" IS NULL OR octet_length(\"CoverageJson\"::text)<=262144");
        }
    }
}
