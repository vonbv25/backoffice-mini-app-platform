import type { ReactNode } from "react";
import { Icon, type IconName } from "./Icon";

type WidgetCardProps = {
  title: string;
  icon: IconName;
  children: ReactNode;
  className?: string;
  toolbar?: ReactNode;
};

export function WidgetCard({
  title,
  icon,
  children,
  className = "",
  toolbar
}: WidgetCardProps) {
  return (
    <section className={`reference-widget ${className}`}>
      <div className="reference-widget-head">
        <div className="reference-widget-title">
          <Icon name={icon} size={18} />
          <span>{title}</span>
        </div>
        {toolbar ?? (
          <button className="reference-icon-button" type="button" aria-label={`${title} options`}>
            <Icon name="more" size={18} />
          </button>
        )}
      </div>
      <div className="reference-widget-body">{children}</div>
    </section>
  );
}
