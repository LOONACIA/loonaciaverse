import { afterEach, describe, expect, it, vi } from "vitest";
import { revealHeading, scrollToHeading } from "./toc";

afterEach(() => {
  document.head.innerHTML = "";
  document.body.innerHTML = "";
  vi.restoreAllMocks();
  history.replaceState(null, "", "/");
});

describe("scrollToHeading", () => {
  it.each([false, true])("scrolls to a Korean heading with reduced motion set to %s", (reducedMotion) => {
    history.replaceState({ userState: "kept", _index: 3 }, "", "/blog/example?ref=feed");
    const state = history.state;
    document.head.innerHTML = '<base href="/">';
    const heading = document.createElement("h2");
    heading.id = "나만의-우주를-시작하며";
    heading.scrollIntoView = vi.fn();
    document.body.append(heading);
    vi.spyOn(window, "matchMedia").mockReturnValue({ matches: reducedMotion } as MediaQueryList);
    const pushState = vi.spyOn(window.history, "pushState");
    const replaceState = vi.spyOn(window.history, "replaceState");

    scrollToHeading(heading.id);

    expect(window.matchMedia).toHaveBeenCalledWith("(prefers-reduced-motion: reduce)");
    expect(heading.scrollIntoView).toHaveBeenCalledExactlyOnceWith({ block: "start", behavior: reducedMotion ? "instant" : "smooth" });
    const hash = "#" + encodeURIComponent(heading.id);
    expect(replaceState).toHaveBeenCalledExactlyOnceWith(state, "", "/blog/example?ref=feed" + hash);
    expect(replaceState.mock.calls[0][0]).toBe(state);
    expect(pushState).not.toHaveBeenCalled();
    expect(location.pathname).toBe("/blog/example");
    expect(location.search).toBe("?ref=feed");
    expect(location.hash).toBe(hash);
    expect(history.state).toEqual(state);
  });

  it("ignores a missing heading without throwing", () => {
    const matchMedia = vi.spyOn(window, "matchMedia");
    const pushState = vi.spyOn(history, "pushState");
    const replaceState = vi.spyOn(history, "replaceState");

    expect(() => scrollToHeading("없는-제목")).not.toThrow();
    expect(matchMedia).not.toHaveBeenCalled();
    expect(pushState).not.toHaveBeenCalled();
    expect(replaceState).not.toHaveBeenCalled();
  });
});

describe("revealHeading", () => {
  it("scrolls instantly and leaves history alone", () => {
    const heading = document.createElement("h2");
    heading.id = "나만의-우주";
    heading.scrollIntoView = vi.fn();
    document.body.append(heading);
    const pushState = vi.spyOn(history, "pushState");
    const replaceState = vi.spyOn(history, "replaceState");

    revealHeading(heading.id);

    expect(heading.scrollIntoView).toHaveBeenCalledExactlyOnceWith({ block: "start", behavior: "instant" });
    expect(pushState).not.toHaveBeenCalled();
    expect(replaceState).not.toHaveBeenCalled();
  });

  it("ignores a missing heading without throwing", () => {
    expect(() => revealHeading("없는-제목")).not.toThrow();
  });
});
