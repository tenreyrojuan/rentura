import type { ChangeEventHandler } from 'react'
import { Search } from 'lucide-react'

export interface SearchFieldProps {
  id: string
  label: string
  onChange: ChangeEventHandler<HTMLInputElement>
  placeholder?: string
  value: string
  className?: string
}

export function SearchField({
  id,
  label,
  onChange,
  placeholder,
  value,
  className = '',
}: SearchFieldProps) {
  return (
    <label
      className={`relative block min-w-0 ${className}`}
      htmlFor={id}
    >
      <span className="sr-only">{label}</span>
      <Search
        aria-hidden="true"
        className="pointer-events-none absolute left-3.5 top-1/2 -translate-y-1/2 text-(--brand-green)"
        size={17}
        strokeWidth={1.8}
      />
      <input
        autoComplete="off"
        className="min-h-11 w-full rounded-lg border border-(--border-strong) bg-(--surface) py-2.5 pl-11 pr-4 text-sm text-(--text-primary) outline-none transition-[border-color,box-shadow] duration-(--duration-base) placeholder:text-(--text-tertiary) focus:border-(--brand-forest) focus:ring-2 focus:ring-(--brand-forest)/15"
        id={id}
        onChange={onChange}
        placeholder={placeholder}
        type="search"
        value={value}
      />
    </label>
  )
}
