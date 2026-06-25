import type { HTMLAttributes, ReactNode } from "react";

type SurfaceProps = HTMLAttributes<HTMLElement> & {
  as?: "article" | "div" | "section";
  children: ReactNode;
};

export function Surface({
  as = "section",
  children,
  className = "",
  ...props
}: SurfaceProps) {
  const classNames = `saas-surface ${className}`.trim();

  if (as === "article") {
    return (
      <article className={classNames} {...props}>
        {children}
      </article>
    );
  }

  if (as === "div") {
    return (
      <div className={classNames} {...props}>
        {children}
      </div>
    );
  }

  return (
    <section className={classNames} {...props}>
      {children}
    </section>
  );
}
