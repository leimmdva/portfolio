import type { Locale } from "~/i18n/ui";

export const SITE_URL = "https://leylammdva.com";

const OG_LOCALE: Record<Locale, string> = { en: "en_US", tr: "tr_TR" };

export interface SocialMetaOptions {
  /** The page's own title, as in its <title>. */
  title: string;
  description: string;
  /** Path of the page on the site, such as "/" or "/tr/projects". */
  path: string;
  locale: Locale;
  /** The site's name, shown by link previews next to the title. */
  siteName: string;
}

/**
 * Open Graph and Twitter tags, so link previews and search results show the site's real name
 * and title instead of guessing one (or using an old title the domain had before).
 */
export function socialMeta({ title, description, path, locale, siteName }: SocialMetaOptions) {
  return [
    { property: "og:type", content: "website" },
    { property: "og:site_name", content: siteName },
    { property: "og:title", content: title },
    { property: "og:description", content: description },
    { property: "og:url", content: `${SITE_URL}${path}` },
    { property: "og:locale", content: OG_LOCALE[locale] },
    { name: "twitter:card", content: "summary" },
    { name: "twitter:title", content: title },
    { name: "twitter:description", content: description },
  ];
}

/**
 * schema.org WebSite data. Google reads the site name it shows above search results from here,
 * so it stops falling back to the domain's old "Your Site Title".
 */
export function websiteJsonLd(siteName: string) {
  return {
    "script:ld+json": {
      "@context": "https://schema.org",
      "@type": "WebSite",
      name: siteName,
      url: `${SITE_URL}/`,
    },
  };
}
