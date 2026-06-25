import type { AvailableApp } from "../lib/platformApi";
import { Icon, type IconName } from "./Icon";

export type AppVisualTone = "blue" | "green" | "orange" | "purple" | "teal" | "yellow";

type AppVisual = {
  icon: IconName;
  tone: AppVisualTone;
};

export function getAppVisual(app: Pick<AvailableApp, "appKey" | "category">): AppVisual {
  if (app.appKey === "procurement") {
    return { icon: "cart", tone: "blue" };
  }

  if (app.appKey === "document-tracking") {
    return { icon: "doc", tone: "teal" };
  }

  const normalizedCategory = app.category.toLowerCase();
  if (normalizedCategory.includes("finance")) {
    return { icon: "dollar", tone: "green" };
  }

  if (normalizedCategory.includes("people") || normalizedCategory.includes("hr")) {
    return { icon: "users", tone: "purple" };
  }

  if (normalizedCategory.includes("inventory")) {
    return { icon: "box", tone: "orange" };
  }

  if (normalizedCategory.includes("report")) {
    return { icon: "bars", tone: "teal" };
  }

  return { icon: "briefcase", tone: "blue" };
}

type AppGlyphProps = {
  app: Pick<AvailableApp, "appKey" | "category" | "iconUrl" | "name">;
  size?: number;
  className?: string;
};

export function AppGlyph({ app, size = 28, className = "" }: AppGlyphProps) {
  const visual = getAppVisual(app);

  return (
    <span className={`app-glyph app-glyph-${visual.tone} ${className}`} aria-hidden="true">
      {app.iconUrl ? <img src={app.iconUrl} alt="" /> : <Icon name={visual.icon} size={size} />}
    </span>
  );
}
