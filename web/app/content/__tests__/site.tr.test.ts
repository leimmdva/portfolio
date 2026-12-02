import { describe, expect, it } from "vitest";

import { site } from "../site";
import { localizeSite } from "../site.tr";

describe("localizeSite", () => {
  const tr = localizeSite(site);

  it("translates the text and keeps names, links and contact details", () => {
    expect(tr.contact).toEqual({ before: "Birlikte ", accent: "değerli bir şey üretelim." });
    expect(tr.email).toBe(site.email);
    expect(tr.cvUrl).toBe(site.cvUrl);
    expect(tr.socials).toEqual(site.socials);
    expect(tr.projects.map((p) => p.name)).toEqual(site.projects.map((p) => p.name));
    const matrink = tr.projects.find((p) => p.slug === "matrink")!;
    expect(matrink.details?.links).toEqual([{ label: "Uygulamayı aç", url: "https://matrink.vercel.app" }]);
  });

  it("translates bornin2 and keeps its numbers", () => {
    const bornin2 = tr.projects.find((p) => p.slug === "bornin2")!;
    expect(bornin2.status).toBe("Devam ediyor");
    expect(bornin2.tags).toContain("Dünya Bankası verisi");
    expect(bornin2.details?.results.map((r) => r.value)).toEqual(["69.8 vs 70.3", "3.5% vs 3.8%", "185"]);
    expect(bornin2.details?.results[2].label).toBe("Ülke");
    expect(bornin2.details?.links).toEqual([{ label: "bornin2.com'da oyna", url: "https://bornin2.com" }]);
    expect(bornin2.details?.linksNote).toBeUndefined();
  });

  it("translates image alt texts and keeps the image paths", () => {
    const image = { url: "/projects/bornin2/cover.webp", alt: "Start screen" };
    const screenshots = [
      { url: "/projects/bornin2/1.webp", alt: "Shot one" },
      { url: "/projects/bornin2/2.webp", alt: "Shot two" },
    ];
    const out = localizeSite({
      ...site,
      projects: site.projects.map((p) =>
        p.slug === "bornin2" ? { ...p, image, details: { ...p.details!, screenshots } } : p,
      ),
    });
    const bornin2 = out.projects.find((p) => p.slug === "bornin2")!;
    expect(bornin2.image?.url).toBe(image.url);
    expect(bornin2.details?.screenshots?.map((s) => s.url)).toEqual(screenshots.map((s) => s.url));
  });

  it("has Turkish alt text for every image on the site", () => {
    for (const p of site.projects) {
      const t = tr.projects.find((x) => x.slug === p.slug)!;
      if (p.image) expect(t.image?.alt).not.toBe(p.image.alt);
      p.details?.screenshots?.forEach((s, i) => expect(t.details?.screenshots?.[i].alt).not.toBe(s.alt));
    }
    expect(tr.projects.find((p) => p.slug === "night-shift")?.status).toBe("Devam ediyor · Hackathon 5 Aralık'a kadar");
  });

  it("translates timeline entries by their English title and dates", () => {
    expect(tr.experience[0]).toEqual({
      period: "2025 — günümüz",
      title: "Başkan Yardımcısı · ESOGU MACS Kulübü",
      description: "Daha önce Matematik ve Bilgisayar Bilimleri kulübünün Kurumsal İletişim Koordinatörüydüm.",
    });
  });

  it("keeps content it has no translation for in English", () => {
    const extra = {
      slug: "new-app",
      category: "05 · Web",
      name: "New app",
      summary: "Not translated yet.",
      tags: ["React"],
    };
    const item = { period: "2027", title: "New role", description: "Not translated yet." };
    const out = localizeSite({ ...site, projects: [...site.projects, extra], experience: [...site.experience, item] });
    expect(out.projects.at(-1)).toEqual(extra);
    expect(out.experience.at(-1)).toEqual(item);
  });

  it("translates Lalamebel and keeps its link and numbers", () => {
    const lalamebel = tr.projects.find((p) => p.slug === "lalamebel")!;
    expect(lalamebel.status).toBe("Devam ediyor");
    expect(lalamebel.cover).toEqual({ title: "Lalamebel", caption: "Vitrin · Yönetim uygulaması · API" });
    expect(lalamebel.details?.links).toEqual([{ label: "lalamebel.store'u aç", url: "https://lalamebel.store" }]);
    expect(lalamebel.details?.results.map((r) => r.value)).toEqual(["3", "AZ · RU", "12 + 1"]);
  });

  it("translates Ebruli Butik and keeps its link", () => {
    const ebruli = tr.projects.find((p) => p.slug === "ebruli-butik")!;
    expect(ebruli.status).toBe("Yayında");
    expect(ebruli.details?.links).toEqual([{ label: "Siteyi aç", url: "https://ebruli-butik.vercel.app" }]);
    expect(ebruli.details?.results.map((r) => r.value)).toEqual(["1", "7", "0"]);
  });
});
