import { useCallback, useEffect, useMemo, useState, type CSSProperties } from "react";
import { Link, NavLink, Outlet } from "react-router-dom";
import { AppLauncherOverlay } from "./AppLauncherOverlay";
import { Icon } from "./Icon";
import {
  getCurrentUser,
  getTenantShellSettings,
  type CurrentUserContext,
  type TenantShellSettings
} from "../lib/platformApi";

const navigationItems = [
  { label: "Home", to: "/" },
  { label: "Apps", to: "/apps" },
  { label: "Workspaces", to: "/workspaces" },
  { label: "Marketplace", to: "/marketplace" },
  { label: "Admin", to: "/admin" }
];

export function ShellLayout() {
  const [isAppLauncherOpen, setIsAppLauncherOpen] = useState(false);
  const [currentUser, setCurrentUser] = useState<CurrentUserContext>();
  const [tenantSettings, setTenantSettings] = useState<TenantShellSettings>();
  const [isAnnouncementDismissed, setIsAnnouncementDismissed] = useState(false);

  const openAppLauncher = useCallback(() => {
    setIsAppLauncherOpen(true);
  }, []);

  const closeAppLauncher = useCallback(() => {
    setIsAppLauncherOpen(false);
  }, []);

  const refreshTenantSettings = useCallback(async (signal?: AbortSignal) => {
    const settings = await getTenantShellSettings(signal);
    setTenantSettings(settings);
    setIsAnnouncementDismissed(false);

    return settings;
  }, []);

  useEffect(() => {
    const abortController = new AbortController();

    getCurrentUser(abortController.signal)
      .then(setCurrentUser)
      .catch(() => {
        if (!abortController.signal.aborted) {
          setCurrentUser(undefined);
        }
      });

    return () => abortController.abort();
  }, []);

  useEffect(() => {
    const abortController = new AbortController();

    refreshTenantSettings(abortController.signal)
      .catch(() => {
        if (!abortController.signal.aborted) {
          setTenantSettings(undefined);
        }
      });

    return () => abortController.abort();
  }, [refreshTenantSettings]);

  const primaryBusinessUnit = currentUser?.businessUnits[0];
  const branding = tenantSettings?.branding;
  const shellStyle = useMemo(
    () =>
      ({
        "--tenant-background-color": branding?.backgroundColor ?? "#f1f5f9",
        "--tenant-primary-color": branding?.primaryColor ?? "#1d5fd8",
        "--tenant-accent-color": branding?.accentColor ?? "#0f766e",
        "--tenant-surface-color": branding?.surfaceColor ?? "#ffffff",
        "--tenant-background-image": branding?.backgroundImageUrl
          ? `url("${branding.backgroundImageUrl}")`
          : "none"
      }) as CSSProperties,
    [branding]
  );
  const outletContext = useMemo(
    () => ({
      currentUser,
      dismissTenantAnnouncement: () => setIsAnnouncementDismissed(true),
      isAnnouncementDismissed,
      openAppLauncher,
      refreshTenantSettings,
      tenantSettings
    }),
    [currentUser, isAnnouncementDismissed, openAppLauncher, refreshTenantSettings, tenantSettings]
  );

  return (
    <div className="shell tenant-branded-shell" style={shellStyle}>
      <TopAppBar
        branding={branding}
        currentUser={currentUser}
        primaryBusinessUnitName={
          branding?.displayNameOverride ?? primaryBusinessUnit?.name ?? "Corporate Services"
        }
      />

      <AppLauncherOverlay isOpen={isAppLauncherOpen} onClose={closeAppLauncher} />

      <main className="content">
        <Outlet context={outletContext} />
      </main>
    </div>
  );
}

export type ShellOutletContext = {
  currentUser?: CurrentUserContext;
  dismissTenantAnnouncement: () => void;
  isAnnouncementDismissed: boolean;
  openAppLauncher: () => void;
  refreshTenantSettings: () => Promise<TenantShellSettings>;
  tenantSettings?: TenantShellSettings;
};

type TopAppBarProps = {
  branding?: TenantShellSettings["branding"];
  currentUser?: CurrentUserContext;
  primaryBusinessUnitName: string;
};

function TopAppBar({
  branding,
  currentUser,
  primaryBusinessUnitName
}: TopAppBarProps) {
  return (
    <header className="top-command-bar">
      <Link className="brand brand-home-link" to="/" aria-label="Go to platform home">
        <span className={`brand-mark ${branding?.logoUrl ? "brand-mark-logo" : ""}`.trim()} aria-hidden="true">
          {branding?.logoUrl ? <img src={branding.logoUrl} alt="" /> : null}
        </span>
        <span className="brand-copy">
          <span className="brand-title">{branding?.displayNameOverride ?? "FinOps Backoffice"}</span>
          <span className="brand-subtitle">Regulated operations OS</span>
        </span>
      </Link>

      <nav className="top-nav-links" aria-label="Top navigation">
        {navigationItems.map((item) => (
          <NavLink key={item.to} to={item.to} end={item.to === "/"}>
            {item.label}
          </NavLink>
        ))}
      </nav>

      <div className="global-search" aria-label="Global search placeholder">
        <Icon name="search" size={17} />
        <span>Search workflows, documents, cases...</span>
      </div>

      <div className="top-nav-actions">
        <span className="business-unit-pill">
          <Icon name="building" size={16} />
          {primaryBusinessUnitName}
          <Icon name="chevron" size={14} />
        </span>
        <button className="icon-button notification-action" type="button" aria-label="Notifications">
          <Icon name="bell" size={18} />
          <span className="top-action-badge">2</span>
        </button>
        <button className="icon-button help-action" type="button" aria-label="Help">
          <Icon name="help" size={18} />
        </button>
        <button className="profile-button" type="button" aria-label="User profile">
          <span className="profile-avatar">{getInitials(currentUser?.displayName ?? "Local Admin")}</span>
          <span>{currentUser?.displayName ?? "Local Admin"}</span>
          <Icon name="chevron" size={15} />
        </button>
        <button className="icon-button mobile-menu-button" type="button" aria-label="Open mobile menu">
          <Icon name="menu" size={18} />
        </button>
      </div>
    </header>
  );
}

function getInitials(displayName: string) {
  return displayName
    .split(" ")
    .map((part) => part[0])
    .join("")
    .slice(0, 2)
    .toUpperCase();
}
