export function scrollToHeading(id: string): void {
  const heading = document.getElementById(id);
  if (!heading) {
    return;
  }

  const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  heading.scrollIntoView({ block: "start", behavior: reducedMotion ? "instant" : "smooth" });
  history.replaceState(history.state, "", location.pathname + location.search + "#" + encodeURIComponent(id));
}

export function revealHeading(id: string): void {
  document.getElementById(id)?.scrollIntoView({ block: "start", behavior: "instant" });
}
