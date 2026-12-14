import { describe, expect, it } from "vitest";

import { site } from "~/content/site";
import { meta as homeMeta } from "~/routes/home";
import { meta as projectsMeta } from "~/routes/projects";
import { SITE_URL, socialMeta, websiteJsonLd } from "~/seo";

type MetaArgs = Parameters<typeof homeMeta>[0];
const args = (locale: "en" | "tr") => ({ loaderData: { locale, site } }) as unknown as MetaArgs;

describe("socialMeta", () => {
  it("gives link previews the site's name, title, description and address", () => {
    const tags = socialMeta({ title: "T", description: "D", path: "/tr", locale: "tr", siteName: "S" });
    expect(tags).toContainEqual({ property: "og:site_name", content: "S" });
    expect(tags).toContainEqual({ property: "og:title", content: "T" });
    expect(tags).toContainEqual({ property: "og:description", content: "D" });
    expect(tags).toContainEqual({ property: "og:url", content: `${SITE_URL}/tr` });
    expect(tags).toContainEqual({ property: "og:locale", content: "tr_TR" });
    expect(tags).toContainEqual({ name: "twitter:title", content: "T" });
  });
});

describe("page meta", () => {
  it("names the home page after the owner, never the template's placeholder", () => {
    const tags = homeMeta(args("en"));
    expect(tags).toContainEqual({ title: "Leyla Mammadova" });
    expect(tags).toContainEqual({ property: "og:title", content: "Leyla Mammadova" });
    expect(tags).toContainEqual({ property: "og:site_name", content: "Leyla Mammadova" });
    expect(JSON.stringify(tags)).not.toMatch(/your site title/i);
  });

  it("declares the site's name as WebSite structured data on the home page", () => {
    expect(homeMeta(args("en"))).toContainEqual(websiteJsonLd("Leyla Mammadova"));
    expect(websiteJsonLd("Leyla Mammadova")["script:ld+json"]).toMatchObject({
      "@type": "WebSite",
      name: "Leyla Mammadova",
      url: `${SITE_URL}/`,
    });
  });

  it("titles the projects page in each language and shares it with previews", () => {
    const en = projectsMeta(args("en") as never);
    const tr = projectsMeta(args("tr") as never);
    expect(en).toContainEqual({ title: "Projects · Leyla Mammadova" });
    expect(en).toContainEqual({ property: "og:url", content: `${SITE_URL}/projects` });
    expect(tr).toContainEqual({ property: "og:title", content: "Projeler · Leyla Mammadova" });
    expect(tr).toContainEqual({ property: "og:url", content: `${SITE_URL}/tr/projects` });
  });
});
