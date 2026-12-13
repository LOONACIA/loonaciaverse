import { describe, expect, it } from "vitest";
import { pickNearestTarget, screenRadius, TOUCH_MIN_RADIUS_PX } from "./pick";

describe("screenRadius", () => {
  it("uses the vertical field of view and viewport height", () => {
    expect(screenRadius(2, 10, 90, 800)).toBeCloseTo(80);
  });

  it.each([0, -1, NaN, Infinity])("returns zero for distance %s", (distance) => {
    expect(screenRadius(2, distance, 45, 800)).toBe(0);
  });

  it("rejects non-finite projections", () => {
    expect(screenRadius(2, 10, 0, 800)).toBe(0);
    expect(screenRadius(Infinity, 10, 45, 800)).toBe(0);
  });
});

describe("pickNearestTarget", () => {
  const small = { id: "small", x: 10, y: 20, radius: 8 };
  const large = { id: "large", x: 30, y: 20, radius: 40 };

  it("extends small targets to an inclusive 24px radius", () => {
    expect(pickNearestTarget([small], 10, 44, TOUCH_MIN_RADIUS_PX)).toBe("small");
    expect(pickNearestTarget([small], 30, 40, TOUCH_MIN_RADIUS_PX)).toBeNull();
  });

  it("preserves a larger visible radius", () => {
    expect(pickNearestTarget([large], 70, 20, 24)).toBe("large");
    expect(pickNearestTarget([large], 71, 20, 24)).toBeNull();
  });

  it("chooses the nearest center and keeps the first target on ties", () => {
    expect(pickNearestTarget([small, large], 21, 20, 24)).toBe("large");
    expect(pickNearestTarget([small, large], 20, 20, 24)).toBe("small");
  });

  it("skips non-finite targets", () => {
    const invalid = [{ ...small, x: NaN }, { ...small, y: Infinity }, { ...small, radius: Infinity }];
    expect(pickNearestTarget([...invalid, large], 10, 20, 24)).toBe("large");
  });

  it("returns null without targets", () => {
    expect(pickNearestTarget([], 0, 0, 24)).toBeNull();
  });
});
