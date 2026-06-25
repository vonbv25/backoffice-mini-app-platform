import type { ReactNode } from "react";

type PageHeaderProps = {
  actions?: ReactNode;
  className?: string;
  description?: ReactNode;
  eyebrow?: string;
  title: string;
};

export function PageHeader({
  actions,
  className = "",
  description,
  eyebrow,
  title
}: PageHeaderProps) {
  return (
    <header className={`saas-page-header ${className}`.trim()}>
      <div className="saas-page-title">
        {eyebrow ? <span className="saas-page-eyebrow">{eyebrow}</span> : null}
        <h1>{title}</h1>
        {description ? <p>{description}</p> : null}
      </div>
      {actions ? <div className="saas-page-actions">{actions}</div> : null}
    </header>
  );
}
