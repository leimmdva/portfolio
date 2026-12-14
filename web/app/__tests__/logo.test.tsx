import { existsSync } from "node:fs";
import { resolve } from "node:path";
import { cleanup, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";

import { SiteHeader } from "~/components/home/SiteHeader";
import { links } from "~/root";

afterEach(cleanup);

const publicFile = (href: string) => resolve(__dirname, "../../public", href.replace(/^\//, ""));

describe("logo", () => {
  it("shows the logo in the header without changing the home link's name", () => {
    const { container } = render(<SiteHeader name="Leyla Mammadova" cvUrl="/cv.pdf" />);
    const home = screen.getByRole("link", { name: "Leyla Mammadova" });
    expect(home.getAttribute("href")).toBe("#top");
    const img = container.querySelector("img");
    expect(img?.getAttribute("src")).toBe("/brand/logo-light-header.webp");
    expect(img?.getAttribute("alt")).toBe("");
    expect(existsSync(publicFile(img!.getAttribute("src")!))).toBe(true);
  });

  it("sets a light and a dark favicon and an apple touch icon that all exist", () => {
    const tags = links() as { rel: string; href: string; media?: string }[];
    const icons = tags.filter((t) => t.rel === "icon");
    expect(icons.map((t) => t.media)).toEqual([undefined, "(prefers-color-scheme: dark)"]);
    expect(tags.some((t) => t.rel === "apple-touch-icon")).toBe(true);
    for (const t of tags) expect(existsSync(publicFile(t.href))).toBe(true);
  });
});
