import type { ReactNode } from "react";

type StatusBadgeTone = "neutral" | "info" | "success" | "warning" | "danger";

type StatusBadgeProps = {
  children: ReactNode;
  className?: string;
  tone?: StatusBadgeTone;
};

export function StatusBadge({
  children,
  className = "",
  tone = "neutral"
}: StatusBadgeProps) {
  return <span className={`saas-status-badge saas-status-${tone} ${className}`.trim()}>{children}</span>;
}
