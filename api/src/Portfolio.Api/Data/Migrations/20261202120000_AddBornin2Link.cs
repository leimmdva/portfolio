using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Api.Data.Migrations
{
    /// <summary>
    /// Links bornin2 to its public version at bornin2.com and drops the "coming soon" note, on
    /// databases seeded before it went live. Only touches the project while it still has no links,
    /// so a link added in the admin is kept.
    /// </summary>
    [DbContext(typeof(PortfolioDbContext))]
    [Migration("20261202120000_AddBornin2Link")]
    public partial class AddBornin2Link : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE "Projects"
                SET "Details" = jsonb_set("Details" - 'LinksNote', '{Links}', '[{"Label": "Play at bornin2.com", "Url": "https://bornin2.com"}]'::jsonb),
                    "UpdatedAt" = now()
                WHERE "Slug" = 'bornin2' AND "DeletedAt" IS NULL AND "Details" IS NOT NULL
                  AND COALESCE("Details" -> 'Links', '[]'::jsonb) = '[]'::jsonb;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE "Projects"
                SET "Details" = jsonb_set("Details", '{Links}', '[]'::jsonb) || '{"LinksNote": "A public version is coming soon."}'::jsonb,
                    "UpdatedAt" = now()
                WHERE "Slug" = 'bornin2'
                  AND "Details" -> 'Links' = '[{"Label": "Play at bornin2.com", "Url": "https://bornin2.com"}]'::jsonb;
                """);
        }
    }
}
