using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Portfolio.Api.Endpoints;

namespace Portfolio.Tests;

public class PublicSiteEndpointTests : IAsyncLifetime
{
    private readonly PostgresApiFactory _factory = new();

    public Task InitializeAsync() => _factory.InitializeAsync();

    public Task DisposeAsync() => ((IAsyncLifetime)_factory).DisposeAsync();

    [Fact]
    public async Task Returns_the_seeded_site_in_order()
    {
        var site = await _factory.CreateClient().GetFromJsonAsync<SiteDto>("/api/public/site");

        Assert.NotNull(site);
        Assert.Equal("Leyla Mammadova", site.Name);
        Assert.Equal(["dayanak", "matrink", "proofpay", "bornin2", "night-shift", "lalamebel", "ebruli-butik"], site.Projects.Select(p => p.Slug));
        Assert.Equal(["LinkedIn", "GitHub", "Instagram"], site.Socials.Select(s => s.Label));
        Assert.Equal(3, site.Projects[0].Details?.Results.Count);
        Assert.Equal("2022 — now", site.Experience[^1].Period);
    }

    [Fact]
    public async Task Leaves_out_empty_optional_fields()
    {
        var json = await _factory.CreateClient().GetFromJsonAsync<JsonObject>("/api/public/site");

        var proofpay = json!["projects"]!.AsArray().Single(p => (string?)p!["slug"] == "proofpay")!.AsObject();
        Assert.False(proofpay.ContainsKey("details"));
        Assert.False(proofpay.ContainsKey("highlight"));
        Assert.Equal("In progress · Results pending", (string?)proofpay["status"]);
    }

    [Fact]
    public async Task Hides_trashed_items()
    {
        await _factory.WithDbAsync(async db =>
        {
            var matrink = await db.Projects.SingleAsync(p => p.Slug == "matrink");
            matrink.DeletedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
        });

        var site = await _factory.CreateClient().GetFromJsonAsync<SiteDto>("/api/public/site");

        Assert.Equal(["dayanak", "proofpay", "bornin2", "night-shift", "lalamebel", "ebruli-butik"], site!.Projects.Select(p => p.Slug));
    }

    [Fact]
    public async Task Seeding_again_keeps_edits()
    {
        await _factory.WithDbAsync(async db =>
        {
            (await db.SiteProfiles.SingleAsync()).Name = "Leyla M.";
            await db.SaveChangesAsync();
            await db.Database.MigrateAsync();
        });

        var site = await _factory.CreateClient().GetFromJsonAsync<SiteDto>("/api/public/site");

        Assert.Equal("Leyla M.", site!.Name);
        Assert.Equal(7, site.Projects.Count);
    }

    [Fact]
    public async Task Migration_skips_bornin2_when_it_is_already_there()
    {
        await _factory.WithDbAsync(async db =>
        {
            // Roll back past the migration and put a project with the same slug in its place.
            await db.GetService<IMigrator>().MigrateAsync("20261029144143_InitialContent");
            await db.Database.ExecuteSqlRawAsync("""INSERT INTO "Projects" ("Slug", "Category", "Name", "Summary", "Tags", "SortOrder", "CreatedAt", "UpdatedAt") VALUES ('bornin2', 'x', 'x', 'x', ARRAY[]::text[], 9, now(), now())""");
            await db.Database.MigrateAsync();
        });

        var site = await _factory.CreateClient().GetFromJsonAsync<SiteDto>("/api/public/site");

        var bornin2 = Assert.Single(site!.Projects, p => p.Slug == "bornin2");
        Assert.Equal("x", bornin2.Name);
    }

    [Fact]
    public async Task Migration_inserts_bornin2_with_its_details()
    {
        await _factory.WithDbAsync(async db =>
        {
            await db.GetService<IMigrator>().MigrateAsync("20261029144143_InitialContent");
            await db.Database.MigrateAsync();
        });

        var site = await _factory.CreateClient().GetFromJsonAsync<SiteDto>("/api/public/site");

        Assert.Equal(["dayanak", "matrink", "proofpay", "bornin2", "night-shift", "lalamebel", "ebruli-butik"], site!.Projects.Select(p => p.Slug));
        var bornin2 = site.Projects.Single(p => p.Slug == "bornin2");
        Assert.Equal("In progress", bornin2.Status);
        Assert.Equal(["69.8 vs 70.3", "3.5% vs 3.8%", "185"], bornin2.Details!.Results.Select(r => r.Value));
        Assert.Equal("https://bornin2.com", Assert.Single(bornin2.Details.Links).Url);
        Assert.Null(bornin2.Details.LinksNote);
    }

    [Fact]
    public async Task Returns_the_card_image_and_screenshots()
    {
        await _factory.WithDbAsync(async db =>
        {
            var matrink = await db.Projects.SingleAsync(p => p.Slug == "matrink");
            matrink.ImageUrl = "/projects/matrink/cover.webp";
            matrink.ImageAlt = "MatrInk home screen";
            matrink.Details!.Screenshots = [new() { Url = "/projects/matrink/1.webp", Alt = "Handwriting report" }];
            await db.SaveChangesAsync();
        });

        var site = await _factory.CreateClient().GetFromJsonAsync<SiteDto>("/api/public/site");

        var matrink = site!.Projects.Single(p => p.Slug == "matrink");
        Assert.Equal(new ImageDto("/projects/matrink/cover.webp", "MatrInk home screen"), matrink.Image);
        Assert.Equal([new ImageDto("/projects/matrink/1.webp", "Handwriting report")], matrink.Details!.Screenshots);
        Assert.Null(site.Projects.Single(p => p.Slug == "proofpay").Image);
    }

    [Fact]
    public async Task Reads_details_saved_before_screenshots_existed()
    {
        // The live rows were written without a "Screenshots" key in their JSON.
        await _factory.WithDbAsync(db => db.Database.ExecuteSqlRawAsync(
            """UPDATE "Projects" SET "Details" = "Details" - 'Screenshots' WHERE "Details" IS NOT NULL"""));

        var site = await _factory.CreateClient().GetFromJsonAsync<SiteDto>("/api/public/site");

        Assert.All(site!.Projects.Where(p => p.Details is not null), p => Assert.Empty(p.Details!.Screenshots));
    }

    [Fact]
    public async Task Migration_adds_screenshots_and_night_shift_to_an_older_database()
    {
        await _factory.WithDbAsync(async db =>
        {
            await db.GetService<IMigrator>().MigrateAsync("20261105161924_ProjectImages");
            Assert.False(await db.Projects.AnyAsync(p => p.Slug == "night-shift" || p.ImageUrl != null));
            await db.Database.MigrateAsync();
        });

        var site = await _factory.CreateClient().GetFromJsonAsync<SiteDto>("/api/public/site");

        Assert.Equal(["dayanak", "matrink", "proofpay", "bornin2", "night-shift", "lalamebel", "ebruli-butik"], site!.Projects.Select(p => p.Slug));
        foreach (var slug in new[] { "dayanak", "matrink", "bornin2", "night-shift" })
        {
            var p = site.Projects.Single(x => x.Slug == slug);
            Assert.Equal($"/projects/{slug}/cover.webp", p.Image?.Url);
            Assert.NotEmpty(p.Image!.Alt);
            Assert.All(p.Details!.Screenshots, s => Assert.StartsWith($"/projects/{slug}/", s.Url));
        }
        Assert.Equal(3, site.Projects.Single(p => p.Slug == "dayanak").Details!.Screenshots.Count);
        Assert.Null(site.Projects.Single(p => p.Slug == "proofpay").Image);
    }

    [Fact]
    public async Task Migration_keeps_an_image_that_was_already_set()
    {
        await _factory.WithDbAsync(async db =>
        {
            await db.GetService<IMigrator>().MigrateAsync("20261105161924_ProjectImages");
            await db.Database.ExecuteSqlRawAsync("""UPDATE "Projects" SET "ImageUrl" = '/projects/matrink/mine.webp' WHERE "Slug" = 'matrink'""");
            await db.Database.MigrateAsync();
        });

        var site = await _factory.CreateClient().GetFromJsonAsync<SiteDto>("/api/public/site");

        Assert.Equal("/projects/matrink/mine.webp", site!.Projects.Single(p => p.Slug == "matrink").Image?.Url);
    }

    [Fact]
    public async Task Returns_404_before_content_is_set_up()
    {
        await _factory.WithDbAsync(db => db.SiteProfiles.ExecuteDeleteAsync());

        var response = await _factory.CreateClient().GetAsync("/api/public/site");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Migration_adds_lalamebel_to_an_older_database()
    {
        await _factory.WithDbAsync(async db =>
        {
            await db.GetService<IMigrator>().MigrateAsync("20261105170000_ProjectScreenshots");
            Assert.False(await db.Projects.AnyAsync(p => p.Slug == "lalamebel"));
            await db.Database.MigrateAsync();
        });

        var site = await _factory.CreateClient().GetFromJsonAsync<SiteDto>("/api/public/site");

        var lalamebel = Assert.Single(site!.Projects, p => p.Slug == "lalamebel");
        Assert.Equal(["lalamebel", "ebruli-butik"], site.Projects.TakeLast(2).Select(p => p.Slug));
        Assert.Equal("In progress", lalamebel.Status);
        Assert.Equal(["3", "AZ · RU", "12 + 1"], lalamebel.Details!.Results.Select(r => r.Value));
        Assert.Equal("https://lalamebel.store", lalamebel.Details.Links[0].Url);
    }

    [Fact]
    public async Task Migration_adds_ebruli_butik_to_an_older_database()
    {
        await _factory.WithDbAsync(async db =>
        {
            await db.GetService<IMigrator>().MigrateAsync("20261117120000_AddLalamebelProject");
            Assert.False(await db.Projects.AnyAsync(p => p.Slug == "ebruli-butik"));
            await db.Database.MigrateAsync();
        });

        var site = await _factory.CreateClient().GetFromJsonAsync<SiteDto>("/api/public/site");

        var ebruli = Assert.Single(site!.Projects, p => p.Slug == "ebruli-butik");
        Assert.Equal("Live", ebruli.Status);
        Assert.Equal("https://ebruli-butik.vercel.app", ebruli.Details!.Links[0].Url);
    }

    [Fact]
    public async Task Migration_links_bornin2_on_an_older_database()
    {
        await _factory.WithDbAsync(async db =>
        {
            await db.GetService<IMigrator>().MigrateAsync("20261117160000_FixLinkedInHandle");
            await db.Database.MigrateAsync();
        });

        var site = await _factory.CreateClient().GetFromJsonAsync<SiteDto>("/api/public/site");

        var bornin2 = Assert.Single(site!.Projects, p => p.Slug == "bornin2");
        var link = Assert.Single(bornin2.Details!.Links);
        Assert.Equal("Play at bornin2.com", link.Label);
        Assert.Equal("https://bornin2.com", link.Url);
        Assert.Null(bornin2.Details.LinksNote);
    }

    [Fact]
    public async Task Migration_keeps_a_bornin2_link_set_by_hand()
    {
        await _factory.WithDbAsync(async db =>
        {
            await db.GetService<IMigrator>().MigrateAsync("20261117160000_FixLinkedInHandle");
            // Braces are doubled because ExecuteSqlRawAsync reads {0}-style parameters.
            await db.Database.ExecuteSqlRawAsync(
                """UPDATE "Projects" SET "Details" = jsonb_set("Details", '{{Links}}', '[{{"Label": "Play", "Url": "https://example.com"}}]'::jsonb) WHERE "Slug" = 'bornin2'""");
            await db.Database.MigrateAsync();
        });

        var site = await _factory.CreateClient().GetFromJsonAsync<SiteDto>("/api/public/site");

        var bornin2 = Assert.Single(site!.Projects, p => p.Slug == "bornin2");
        Assert.Equal("https://example.com", Assert.Single(bornin2.Details!.Links).Url);
    }
}
