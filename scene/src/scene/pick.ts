export const TOUCH_MIN_RADIUS_PX = 24;

// Viewport coordinates and radius in CSS pixels.
export interface ScreenTarget {
  id: string;
  x: number;
  y: number;
  radius: number;
}

export function screenRadius(worldRadius: number, distance: number, verticalFovDegrees: number, viewportHeight: number): number {
  if (distance <= 0) return 0;
  const radius = worldRadius / (distance * Math.tan(verticalFovDegrees * Math.PI / 360)) * (viewportHeight / 2);
  return Number.isFinite(radius) ? radius : 0;
}

export function pickNearestTarget(targets: readonly ScreenTarget[], x: number, y: number, minRadius: number): string | null {
  let nearest: string | null = null;
  let nearestDistance = Infinity;
  for (const target of targets) {
    if (!Number.isFinite(target.x) || !Number.isFinite(target.y) || !Number.isFinite(target.radius)) continue;
    const distance = Math.hypot(target.x - x, target.y - y);
    if (distance <= Math.max(target.radius, minRadius) && distance < nearestDistance) {
      nearest = target.id;
      nearestDistance = distance;
    }
  }
  return nearest;
}
