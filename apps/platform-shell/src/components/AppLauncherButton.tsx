import { Icon } from "./Icon";

type AppLauncherButtonProps = {
  isOpen: boolean;
  onClick: () => void;
};

export function AppLauncherButton({ isOpen, onClick }: AppLauncherButtonProps) {
  return (
    <button
      className={isOpen ? "nav-button nav-button-active" : "nav-button"}
      type="button"
      aria-expanded={isOpen}
      aria-haspopup="dialog"
      onClick={onClick}
    >
      <Icon name="grid" size={17} />
      Shortcuts
    </button>
  );
}
