import type { InputHTMLAttributes } from "react";
import { Icon } from "../Icon";

type SearchFieldProps = Omit<InputHTMLAttributes<HTMLInputElement>, "onChange" | "type" | "value"> & {
  label: string;
  onChange: (value: string) => void;
  value: string;
};

export function SearchField({
  className = "",
  label,
  onChange,
  placeholder,
  value,
  ...props
}: SearchFieldProps) {
  return (
    <label className={`saas-search-field ${className}`.trim()}>
      <span className="sr-only">{label}</span>
      <Icon name="search" size={17} />
      <input
        {...props}
        aria-label={label}
        onChange={(event) => onChange(event.target.value)}
        placeholder={placeholder}
        type="search"
        value={value}
      />
    </label>
  );
}
