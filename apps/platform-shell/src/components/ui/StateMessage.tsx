import type { ReactNode } from "react";

type StateMessageVariant = "empty" | "error" | "loading" | "success";

type StateMessageProps = {
  action?: ReactNode;
  children?: ReactNode;
  className?: string;
  title?: string;
  variant?: StateMessageVariant;
};

export function StateMessage({
  action,
  children,
  className = "",
  title,
  variant = "empty"
}: StateMessageProps) {
  const role = variant === "error" ? "alert" : variant === "success" ? "status" : undefined;

  return (
    <div
      aria-busy={variant === "loading" ? true : undefined}
      className={`saas-state-message saas-state-${variant} ${className}`.trim()}
      role={role}
    >
      {title ? <strong>{title}</strong> : null}
      {children ? <span>{children}</span> : null}
      {action ? <div className="saas-state-action">{action}</div> : null}
    </div>
  );
}
