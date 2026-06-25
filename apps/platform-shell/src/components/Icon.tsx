export type IconName =
  | "bars"
  | "bell"
  | "box"
  | "briefcase"
  | "building"
  | "bulb"
  | "cart"
  | "chart"
  | "check"
  | "checkBox"
  | "chevron"
  | "clock"
  | "doc"
  | "dollar"
  | "edit"
  | "eye"
  | "flag"
  | "grid"
  | "help"
  | "menu"
  | "more"
  | "plus"
  | "refresh"
  | "save"
  | "search"
  | "task"
  | "user"
  | "users"
  | "wave"
  | "x";

type IconProps = {
  name: IconName;
  size?: number;
  className?: string;
};

export function Icon({ name, size = 18, className = "" }: IconProps) {
  return (
    <svg
      aria-hidden="true"
      className={className}
      fill="none"
      height={size}
      stroke="currentColor"
      strokeLinecap="round"
      strokeLinejoin="round"
      strokeWidth="2"
      viewBox="0 0 24 24"
      width={size}
    >
      {renderPath(name)}
    </svg>
  );
}

function renderPath(name: IconName) {
  switch (name) {
    case "bars":
      return (
        <>
          <path d="M4 19V5" />
          <path d="M4 19h16" />
          <rect height="5" width="2" x="7" y="12" />
          <rect height="8" width="2" x="12" y="9" />
          <rect height="11" width="2" x="17" y="6" />
        </>
      );
    case "bell":
      return (
        <>
          <path d="M18 8a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9" />
          <path d="M10 21h4" />
        </>
      );
    case "box":
      return (
        <>
          <path d="M21 8a2 2 0 0 0-1-1.73l-7-4a2 2 0 0 0-2 0l-7 4A2 2 0 0 0 3 8v8a2 2 0 0 0 1 1.73l7 4a2 2 0 0 0 2 0l7-4A2 2 0 0 0 21 16Z" />
          <path d="M3.3 7 12 12l8.7-5" />
          <path d="M12 22V12" />
        </>
      );
    case "briefcase":
      return (
        <>
          <rect height="13" rx="2" width="18" x="3" y="7" />
          <path d="M8 7V5a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2" />
          <path d="M3 13h18" />
        </>
      );
    case "building":
      return (
        <>
          <path d="M4 21V5a2 2 0 0 1 2-2h8v18" />
          <path d="M14 8h4a2 2 0 0 1 2 2v11" />
          <path d="M8 7h2" />
          <path d="M8 11h2" />
          <path d="M8 15h2" />
          <path d="M17 12h1" />
          <path d="M17 16h1" />
        </>
      );
    case "bulb":
      return (
        <>
          <path d="M9 18h6" />
          <path d="M10 22h4" />
          <path d="M8.5 14a6 6 0 1 1 7 0c-.8.7-1.5 1.5-1.5 3h-4c0-1.5-.7-2.3-1.5-3Z" />
        </>
      );
    case "cart":
      return (
        <>
          <path d="M6 6h15l-2 8H8L6 3H3" />
          <circle cx="9" cy="20" r="1" />
          <circle cx="18" cy="20" r="1" />
        </>
      );
    case "chart":
      return (
        <>
          <path d="M3 3v18h18" />
          <rect height="5" width="3" x="7" y="12" />
          <rect height="9" width="3" x="12" y="8" />
          <rect height="12" width="3" x="17" y="5" />
        </>
      );
    case "check":
      return (
        <>
          <circle cx="12" cy="12" r="9" />
          <path d="m8 12 2.5 2.5L16 9" />
        </>
      );
    case "checkBox":
      return (
        <>
          <path d="M5 5h14v14H5z" />
          <path d="m8 12 2.5 2.5L16 9" />
        </>
      );
    case "chevron":
      return <path d="m6 9 6 6 6-6" />;
    case "clock":
      return (
        <>
          <circle cx="12" cy="12" r="9" />
          <path d="M12 7v5l3 2" />
        </>
      );
    case "doc":
      return (
        <>
          <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8Z" />
          <path d="M14 2v6h6" />
          <path d="M8 13h8" />
          <path d="M8 17h5" />
        </>
      );
    case "dollar":
      return (
        <>
          <circle cx="12" cy="12" r="9" />
          <path d="M12 6v12" />
          <path d="M15 9.5c-.7-.7-1.7-1-3-1-1.7 0-3 .8-3 2 0 3 6 1.3 6 4 0 1.2-1.3 2-3 2-1.3 0-2.3-.3-3-1" />
        </>
      );
    case "edit":
      return (
        <>
          <path d="M12 20h9" />
          <path d="M16.5 3.5a2.1 2.1 0 0 1 3 3L7 19l-4 1 1-4Z" />
        </>
      );
    case "eye":
      return (
        <>
          <path d="M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12Z" />
          <circle cx="12" cy="12" r="3" />
        </>
      );
    case "flag":
      return (
        <>
          <path d="M5 21V4" />
          <path d="M5 4c5-2 8 2 14 0v10c-6 2-9-2-14 0" />
        </>
      );
    case "grid":
      return (
        <>
          <rect height="7" rx="1" width="7" x="3" y="3" />
          <rect height="7" rx="1" width="7" x="14" y="3" />
          <rect height="7" rx="1" width="7" x="3" y="14" />
          <rect height="7" rx="1" width="7" x="14" y="14" />
        </>
      );
    case "help":
      return (
        <>
          <circle cx="12" cy="12" r="9" />
          <path d="M9.5 9a2.5 2.5 0 0 1 4.4 1.6c0 1.8-1.9 2.1-1.9 3.4" />
          <path d="M12 17h.01" />
        </>
      );
    case "menu":
      return (
        <>
          <path d="M4 6h16" />
          <path d="M4 12h16" />
          <path d="M4 18h16" />
        </>
      );
    case "more":
      return (
        <>
          <circle cx="5" cy="12" r="1" />
          <circle cx="12" cy="12" r="1" />
          <circle cx="19" cy="12" r="1" />
        </>
      );
    case "plus":
      return (
        <>
          <path d="M12 5v14" />
          <path d="M5 12h14" />
        </>
      );
    case "refresh":
      return (
        <>
          <path d="M21 12a9 9 0 1 1-2.64-6.36" />
          <path d="M21 3v6h-6" />
        </>
      );
    case "save":
      return (
        <>
          <path d="M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2Z" />
          <path d="M17 21v-8H7v8" />
          <path d="M7 3v5h8" />
        </>
      );
    case "search":
      return (
        <>
          <circle cx="11" cy="11" r="7" />
          <path d="m20 20-3.5-3.5" />
        </>
      );
    case "task":
      return (
        <>
          <rect height="16" rx="2" width="16" x="4" y="5" />
          <path d="m8 12 2 2 5-5" />
          <path d="M8 17h8" />
        </>
      );
    case "user":
      return (
        <>
          <circle cx="12" cy="8" r="4" />
          <path d="M4 21a8 8 0 0 1 16 0" />
        </>
      );
    case "users":
      return (
        <>
          <path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2" />
          <circle cx="9" cy="7" r="4" />
          <path d="M22 21v-2a4 4 0 0 0-3-3.87" />
          <path d="M16 3.13a4 4 0 0 1 0 7.75" />
        </>
      );
    case "wave":
      return (
        <>
          <path d="M3 12h4l2-6 4 12 2-6h6" />
        </>
      );
    case "x":
      return (
        <>
          <path d="M18 6 6 18" />
          <path d="m6 6 12 12" />
        </>
      );
  }
}
