import {
  Children,
  type ComponentPropsWithoutRef,
  type FocusEvent,
  type KeyboardEvent,
  type ReactElement,
  type ReactNode,
  type Ref,
  isValidElement,
  useCallback,
  useEffect,
  useId,
  useMemo,
  useRef,
  useState,
} from 'react'
import {
  type Control,
  Controller,
  type FieldPath,
  type FieldPathValue,
  type FieldValues,
  type RegisterOptions,
} from 'react-hook-form'
import { Check, ChevronDown } from 'lucide-react'

interface ParsedOption {
  value: string
  label: ReactNode
  disabled: boolean
}

type OptionElementProps = ComponentPropsWithoutRef<'option'>

function isOptionElement(child: ReactNode): child is ReactElement<OptionElementProps> {
  return isValidElement(child) && child.type === 'option'
}

type NativeButtonProps = Omit<
  ComponentPropsWithoutRef<'button'>,
  'children' | 'defaultValue' | 'onBlur' | 'onChange' | 'value'
>

export interface SelectProps<TValue extends string = string> extends NativeButtonProps {
  children?: ReactNode
  defaultValue?: TValue
  error?: string
  label?: ReactNode
  onBlur?: () => void
  onChange?: (value: TValue) => void
  placeholder?: string
  required?: boolean
  value?: TValue
  ref?: Ref<HTMLButtonElement>
}

export function Select<TValue extends string = string>({
  className = '',
  children,
  defaultValue,
  disabled = false,
  error,
  id,
  label,
  name,
  onBlur,
  onChange,
  placeholder,
  required = false,
  value,
  ref,
  ...buttonProps
}: SelectProps<TValue>) {
  const generatedId = useId()
  const controlId = id ?? generatedId
  const labelId = `${controlId}-label`
  const valueId = `${controlId}-value`
  const listboxId = `${controlId}-options`
  const rootRef = useRef<HTMLDivElement | null>(null)
  const buttonRef = useRef<HTMLButtonElement | null>(null)
  const optionRefs = useRef<Array<HTMLLIElement | null>>([])
  const typeaheadRef = useRef('')
  const typeaheadTimerRef = useRef<number | null>(null)
  const isControlled = value !== undefined
  const [uncontrolledValue, setUncontrolledValue] = useState(String(defaultValue ?? ''))
  const [open, setOpen] = useState(false)
  const [activeIndex, setActiveIndex] = useState(-1)
  const [placement, setPlacement] = useState<'bottom' | 'top'>('bottom')
  const [menuMaxHeight, setMenuMaxHeight] = useState(256)

  const options = useMemo<ParsedOption[]>(
    () =>
      Children.toArray(children)
        .filter(isOptionElement)
        .map((child) => ({
          value: String(child.props.value ?? child.props.children ?? ''),
          label: child.props.children,
          disabled: Boolean(child.props.disabled),
        })),
    [children],
  )

  const currentValue = isControlled ? String(value ?? '') : String(uncontrolledValue ?? '')
  const selectedIndex = options.findIndex((option) => option.value === currentValue)
  const selectedOption = selectedIndex >= 0 ? options[selectedIndex] : null
  const displayValue = selectedOption?.label ?? placeholder ?? 'Seleccionar'
  const enabledIndices = options.flatMap((option, index) => (option.disabled ? [] : [index]))

  const setButtonNode = useCallback(
    (node: HTMLButtonElement | null) => {
      buttonRef.current = node
      if (typeof ref === 'function') {
        ref(node)
      } else if (ref && 'current' in ref) {
        ref.current = node
      }
    },
    [ref],
  )

  const positionMenu = useCallback(() => {
    const bounds = buttonRef.current?.getBoundingClientRect()
    if (!bounds) return

    const gap = 12
    const desiredHeight = Math.min(options.length * 48 + 16, 320)
    const spaceBelow = window.innerHeight - bounds.bottom - gap
    const spaceAbove = bounds.top - gap
    const opensAbove = spaceBelow < desiredHeight && spaceAbove > spaceBelow
    const availableSpace = opensAbove ? spaceAbove : spaceBelow

    setPlacement(opensAbove ? 'top' : 'bottom')
    setMenuMaxHeight(Math.max(96, Math.min(320, Math.floor(availableSpace))))
  }, [options.length])

  useEffect(() => {
    if (!open) return undefined

    function closeOnOutsidePointer(event: PointerEvent) {
      const target = event.target
      if (target instanceof Node && !rootRef.current?.contains(target)) {
        setOpen(false)
      }
    }

    document.addEventListener('pointerdown', closeOnOutsidePointer)
    return () => document.removeEventListener('pointerdown', closeOnOutsidePointer)
  }, [open])

  useEffect(() => {
    if (!open) return undefined

    positionMenu()
    window.addEventListener('resize', positionMenu)
    window.addEventListener('scroll', positionMenu, true)
    return () => {
      window.removeEventListener('resize', positionMenu)
      window.removeEventListener('scroll', positionMenu, true)
    }
  }, [open, positionMenu])

  useEffect(
    () => () => {
      if (typeaheadTimerRef.current !== null) {
        window.clearTimeout(typeaheadTimerRef.current)
      }
    },
    [],
  )

  useEffect(() => {
    if (open && activeIndex >= 0) {
      optionRefs.current[activeIndex]?.scrollIntoView({ block: 'nearest' })
    }
  }, [activeIndex, open])

  function openAt(index = selectedIndex) {
    positionMenu()
    const firstEnabled = enabledIndices[0] ?? -1
    const nextIndex = index >= 0 && !options[index]?.disabled ? index : firstEnabled
    setActiveIndex(nextIndex)
    setOpen(true)
  }

  function moveActive(direction: 1 | -1) {
    if (!enabledIndices.length) return
    const currentPosition = enabledIndices.indexOf(activeIndex)
    const nextPosition =
      currentPosition < 0
        ? direction > 0
          ? 0
          : enabledIndices.length - 1
        : (currentPosition + direction + enabledIndices.length) % enabledIndices.length
    setActiveIndex(enabledIndices[nextPosition])
  }

  function commitOption(index: number) {
    const option = options[index]
    if (!option || option.disabled) return

    if (!isControlled) setUncontrolledValue(option.value)
    onChange?.(option.value as TValue)
    onBlur?.()
    setOpen(false)
    buttonRef.current?.focus()
  }

  function handleKeyDown(event: KeyboardEvent<HTMLButtonElement>) {
    if (disabled) return

    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault()
      const direction = event.key === 'ArrowDown' ? 1 : -1
      if (open) moveActive(direction)
      else
        openAt(
          direction > 0
            ? selectedIndex
            : selectedIndex >= 0
              ? selectedIndex
              : enabledIndices.length - 1,
        )
      return
    }

    if (event.key === 'Home' || event.key === 'End') {
      event.preventDefault()
      if (!open) setOpen(true)
      setActiveIndex(
        event.key === 'Home' ? (enabledIndices[0] ?? -1) : (enabledIndices.at(-1) ?? -1),
      )
      return
    }

    if (event.key === 'Escape' && open) {
      event.preventDefault()
      setOpen(false)
      return
    }

    if (event.key === 'Enter' || event.key === ' ') {
      event.preventDefault()
      if (open) commitOption(activeIndex >= 0 ? activeIndex : selectedIndex)
      else openAt()
      return
    }

    if (event.key.length === 1 && !event.altKey && !event.ctrlKey && !event.metaKey) {
      const query = `${typeaheadRef.current}${event.key}`.toLocaleLowerCase()
      typeaheadRef.current = query
      if (typeaheadTimerRef.current !== null) window.clearTimeout(typeaheadTimerRef.current)
      typeaheadTimerRef.current = window.setTimeout(() => {
        typeaheadRef.current = ''
      }, 650)

      const match = enabledIndices.find((index) =>
        String(options[index].label).toLocaleLowerCase().startsWith(query),
      )
      if (match !== undefined) {
        event.preventDefault()
        setActiveIndex(match)
        setOpen(true)
      }
    }
  }

  function handleBlur(event: FocusEvent<HTMLButtonElement>) {
    const related = event.relatedTarget
    if (related instanceof Node && rootRef.current?.contains(related)) return
    setOpen(false)
    onBlur?.()
  }

  return (
    <div
      className="relative min-w-0"
      ref={rootRef}
    >
      {label && (
        <label
          className="block text-xs font-semibold text-[var(--text-secondary)]"
          htmlFor={controlId}
          id={labelId}
        >
          {label}
        </label>
      )}
      <button
        {...buttonProps}
        aria-activedescendant={open && activeIndex >= 0 ? `${listboxId}-${activeIndex}` : undefined}
        aria-autocomplete="none"
        aria-controls={open ? listboxId : undefined}
        aria-describedby={error ? `${controlId}-error` : undefined}
        aria-disabled={disabled || undefined}
        aria-expanded={open}
        aria-haspopup="listbox"
        aria-invalid={Boolean(error)}
        aria-labelledby={label ? `${labelId} ${valueId}` : valueId}
        aria-required={required || undefined}
        className={`group relative mt-2 flex min-h-12 w-full items-center justify-between gap-3 rounded-xl border bg-[var(--surface)] px-4 py-2.5 pr-14 text-left font-sans text-sm font-medium text-[var(--brand-ink)] transition-[border-color,box-shadow] duration-[var(--duration-base)] focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[var(--brand-forest)]/15 disabled:cursor-not-allowed disabled:opacity-55 ${
          error
            ? 'border-[var(--accent-rose)]'
            : open
              ? 'border-[var(--brand-forest)] bg-[var(--muted)]'
              : 'border-[var(--border-strong)] hover:border-[var(--brand-green)] focus-visible:border-[var(--brand-forest)]'
        } ${className}`}
        disabled={disabled}
        id={controlId}
        name={name}
        onBlur={handleBlur}
        onClick={() => (open ? setOpen(false) : openAt())}
        onKeyDown={handleKeyDown}
        ref={setButtonNode}
        role="combobox"
        type="button"
        value={currentValue}
      >
        <span
          className={`min-w-0 flex-1 truncate ${currentValue ? '' : 'text-[var(--text-tertiary)]'}`}
          id={valueId}
        >
          {displayValue}
        </span>
        <span
          aria-hidden="true"
          className={`pointer-events-none absolute right-1.5 top-1/2 grid size-9 -translate-y-1/2 place-items-center rounded-lg transition-colors duration-[var(--duration-base)] ${
            error
              ? 'bg-[var(--accent-rose)] text-white'
              : open
                ? 'bg-[var(--brand-forest-deep)] text-white'
                : 'bg-[var(--brand-forest)] text-white group-hover:bg-[var(--brand-forest-deep)] group-focus-visible:bg-[var(--brand-forest-deep)]'
          }`}
        >
          <ChevronDown
            aria-hidden="true"
            className={
              open
                ? 'rotate-180 transition-transform duration-[var(--duration-base)]'
                : 'transition-transform duration-[var(--duration-base)]'
            }
            size={16}
            strokeWidth={2}
          />
        </span>
      </button>

      {open && (
        <ul
          aria-labelledby={label ? labelId : valueId}
          className={`absolute left-0 right-0 z-50 max-h-80 space-y-1 overflow-y-auto rounded-2xl border border-white/10 bg-[var(--brand-forest-deep)] p-2 shadow-[0_16px_32px_rgba(16,35,27,0.24)] ${
            placement === 'top' ? 'bottom-full mb-2' : 'top-full mt-2'
          }`}
          id={listboxId}
          role="listbox"
          style={{ maxHeight: `${menuMaxHeight}px` }}
        >
          {options.map((option, index) => {
            const isSelected = option.value === currentValue
            const isActive = index === activeIndex
            return (
              <li
                aria-disabled={option.disabled || undefined}
                aria-selected={isSelected}
                className={`flex min-h-11 cursor-pointer items-center justify-between gap-3 rounded-lg px-3 py-2 text-sm transition-colors duration-[var(--duration-fast)] ${
                  option.disabled
                    ? 'cursor-not-allowed text-[var(--text-tertiary)] opacity-55'
                    : isSelected
                      ? 'bg-[var(--brand-green)] font-semibold text-white'
                      : isActive
                        ? 'bg-white/10 text-white'
                        : 'text-[var(--text-on-brand-secondary)] hover:bg-white/10 hover:text-white'
                }`}
                id={`${listboxId}-${index}`}
                key={`${option.value}-${index}`}
                onClick={() => commitOption(index)}
                onMouseDown={(event) => event.preventDefault()}
                onMouseEnter={() => !option.disabled && setActiveIndex(index)}
                ref={(node) => {
                  optionRefs.current[index] = node
                }}
                role="option"
              >
                <span className="min-w-0 flex-1">{option.label}</span>
                {isSelected && (
                  <Check
                    aria-hidden="true"
                    className="shrink-0"
                    size={16}
                    strokeWidth={2.2}
                  />
                )}
              </li>
            )
          })}
        </ul>
      )}

      {error && (
        <span
          className="mt-1.5 block font-sans text-xs font-normal text-[var(--accent-rose)]"
          id={`${controlId}-error`}
          role="alert"
        >
          {error}
        </span>
      )}
    </div>
  )
}

export interface FormSelectProps<
  TFieldValues extends FieldValues = FieldValues,
  TName extends FieldPath<TFieldValues> = FieldPath<TFieldValues>,
> extends Omit<SelectProps<string>, 'defaultValue' | 'name' | 'onBlur' | 'onChange' | 'ref' | 'value'> {
  control: Control<TFieldValues>
  defaultValue?: FieldPathValue<TFieldValues, TName>
  name: TName
  rules?: RegisterOptions<TFieldValues, TName>
}

export function FormSelect<
  TFieldValues extends FieldValues = FieldValues,
  TName extends FieldPath<TFieldValues> = FieldPath<TFieldValues>,
>({ control, defaultValue, name, rules, ...props }: FormSelectProps<TFieldValues, TName>) {
  return (
    <Controller
      control={control}
      defaultValue={defaultValue}
      name={name}
      render={({ field, fieldState }) => (
        <Select
          {...props}
          disabled={props.disabled ?? field.disabled}
          error={fieldState.error?.message ?? props.error}
          name={field.name}
          onBlur={field.onBlur}
          onChange={field.onChange}
          ref={field.ref}
          required={Boolean(rules?.required) || props.required}
          value={field.value === undefined || field.value === null ? '' : String(field.value)}
        />
      )}
      rules={rules}
    />
  )
}
