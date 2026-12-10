import { useEffect, useRef, useState } from 'react'
import { Building2, Eye, EyeOff, KeyRound, type LucideIcon } from 'lucide-react'
import { type UseFormRegister, useForm, useWatch } from 'react-hook-form'
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom'
import { Button } from '../../../shared/components/ui/Button'
import { IconButton } from '../../../shared/components/ui/IconButton'
import { useAppContext } from '../../../app/context/useAppContext'
import type {
  LoginCredentials,
  UserRole,
} from '../../../shared/infrastructure/auth/sessionStorage'
import { getApiErrorMessage } from '../../../shared/infrastructure/http/getApiErrorMessage'
import { type DemoAccount, DemoAccessBar } from '../components/DemoAccessBar'
import propertyIllustration from '../../../assets/property-hero.svg'

interface LocationState {
  from?: {
    pathname?: string
  }
}

export function LoginPage() {
  const { login, isAuthenticated } = useAppContext()
  const navigate = useNavigate()
  const location = useLocation()
  const [showPassword, setShowPassword] = useState(false)
  const [serverError, setServerError] = useState('')
  const serverErrorRef = useRef<HTMLParagraphElement>(null)
  const {
    register,
    handleSubmit,
    control,
    setValue,
    formState: { errors, isSubmitting },
  } = useForm<LoginCredentials>({ defaultValues: { role: 'OWNER', email: '', password: '' } })
  const selectedRole = useWatch({ control, name: 'role' })

  useEffect(() => {
    if (serverError && serverErrorRef.current) {
      serverErrorRef.current.focus()
    }
  }, [serverError])

  if (isAuthenticated)
    return (
      <Navigate
        replace
        to="/resumen"
      />
    )

  async function onSubmit(values: LoginCredentials) {
    setServerError('')
    try {
      const state = location.state as LocationState | null
      await login(values)
      navigate(state?.from?.pathname ?? '/resumen', { replace: true })
    } catch (error) {
      setServerError(
        getApiErrorMessage(
          error,
          'No pudimos iniciar sesión. Verifica tus datos e intenta nuevamente.',
        ),
      )
    }
  }

  function handleDemoSelect(account: DemoAccount) {
    setServerError('')
    setValue('role', account.role, { shouldValidate: true })
    setValue('email', account.email, { shouldValidate: true })
    setValue('password', account.password, { shouldValidate: true })
  }

  return (
    <section className="grid min-h-svh bg-[var(--canvas)] lg:h-svh lg:grid-cols-[minmax(20rem,0.82fr)_minmax(0,1.18fr)] lg:overflow-hidden">
      <aside className="surface-dark relative hidden overflow-hidden border-r border-white/10 bg-[var(--brand-forest-deep)] px-8 py-8 text-white lg:flex lg:flex-col lg:justify-between xl:px-12">
        <Link
          aria-label="Rentura, inicio"
          className="relative z-10 flex w-fit items-center gap-3"
          to="/"
        >
          <span className="grid size-9 place-items-center rounded-md bg-[var(--surface)] font-display text-lg font-semibold leading-none text-[var(--brand-forest)]">
            R
          </span>
          <span className="font-display text-2xl font-semibold leading-none tracking-[-0.02em]">
            rentura
          </span>
        </Link>

        <div className="relative z-10 max-w-lg">
          <h2 className="font-display text-4xl font-medium leading-[1.05] tracking-[-0.025em] xl:text-5xl">
            De contrato a reparación, un solo historial.
          </h2>
          <p className="mt-6 max-w-md text-sm leading-7 text-[var(--text-on-brand-secondary)]">
            Ingresa a tu cuenta para consultar contratos, registrar cobros y seguir los arreglos de
            tu organización.
          </p>

          <figure className="mt-8 max-w-[25rem] overflow-hidden rounded-xl border border-white/10 bg-white/5 p-2">
            <img
              alt="Ilustración de una vivienda"
              className="aspect-[1.35] w-full rounded-lg object-cover"
              height="420"
              src={propertyIllustration}
              width="570"
            />
          </figure>
        </div>

        <div className="relative z-10 flex items-center justify-between text-xs text-[var(--text-on-brand-secondary)]">
          <span>Rentura</span>
          <span>Administración de alquileres</span>
        </div>
      </aside>

      <section className="flex items-center justify-center px-5 py-5 sm:px-10 sm:py-7 lg:justify-start lg:overflow-y-auto lg:px-[clamp(3rem,7vw,7rem)] lg:py-6">
        <div className="w-full max-w-md">
          <Link
            aria-label="Rentura, inicio"
            className="mb-6 flex w-fit items-center gap-3 lg:hidden"
            to="/"
          >
            <span className="grid size-9 place-items-center rounded-md bg-[var(--brand-forest)] font-display text-lg font-semibold leading-none text-white">
              R
            </span>
            <span className="font-display text-2xl font-semibold leading-none text-[var(--brand-forest)]">
              rentura
            </span>
          </Link>
          <header className="mb-5">
            <h1 className="font-display text-4xl font-medium leading-[1.05] tracking-[-0.025em] text-[var(--brand-ink)] sm:text-[2.75rem]">
              Iniciar sesión
            </h1>
            <p className="mt-2 text-sm leading-6 text-[var(--text-secondary)]">
              Elegí cómo participas en la organización e ingresa los datos de tu cuenta.
            </p>
          </header>

          <form
            className="space-y-4"
            noValidate
            onSubmit={handleSubmit(onSubmit)}
          >
            <fieldset>
              <legend className="mb-3 block text-xs font-semibold text-[var(--text-secondary)]">
                Ingresa como
              </legend>
              <div className="grid grid-cols-2 gap-1 rounded-xl border border-[var(--border)] bg-[var(--muted)] p-1">
                <RoleOption
                  id="owner"
                  icon={Building2}
                  register={register}
                  selected={selectedRole === 'OWNER'}
                  title="Propietario"
                  value="OWNER"
                />
                <RoleOption
                  id="tenant"
                  icon={KeyRound}
                  register={register}
                  selected={selectedRole === 'TENANT'}
                  title="Inquilino"
                  value="TENANT"
                />
              </div>
            </fieldset>

            <div>
              <label
                className="mb-2 block  text-xs font-semibold   text-[var(--text-secondary)]"
                htmlFor="email"
              >
                Correo electrónico
              </label>
              <input
                aria-describedby={errors.email ? 'email-error' : undefined}
                aria-invalid={Boolean(errors.email)}
                autoComplete="email"
                className="w-full rounded-lg border border-[var(--border-strong)] bg-[var(--surface)] px-3.5 py-2.5 text-sm text-[var(--text-primary)] outline-none transition-[border-color,box-shadow] duration-[var(--duration-base)] placeholder:text-[var(--text-tertiary)] hover:border-[var(--brand-green)] focus:border-[var(--brand-forest)] focus:ring-2 focus:ring-[var(--brand-forest)]/15"
                id="email"
                placeholder="nombre@correo.com"
                type="email"
                {...register('email', {
                  required: 'Ingresa tu correo electrónico.',
                  pattern: {
                    value: /^[^\s@]+@[^\s@]+\.[^\s@]+$/,
                    message: 'Ingresa un correo electrónico válido.',
                  },
                })}
              />
              {errors.email && (
                <p
                  className="mt-1.5 text-xs text-[var(--accent-rose)]"
                  id="email-error"
                  role="alert"
                >
                  {errors.email.message}
                </p>
              )}
            </div>

            <div>
              <div className="mb-2 flex items-center justify-between gap-2">
                <label
                  className=" text-xs font-semibold   text-[var(--text-secondary)]"
                  htmlFor="password"
                >
                  Contraseña
                </label>
                <span className="text-right text-xs text-[var(--text-tertiary)]">
                  Solicita asistencia al administrador
                </span>
              </div>
              <div className="relative">
                <input
                  aria-describedby={errors.password ? 'password-error' : undefined}
                  aria-invalid={Boolean(errors.password)}
                  autoComplete="current-password"
                  className="w-full rounded-lg border border-[var(--border-strong)] bg-[var(--surface)] px-3.5 py-2.5 pr-12 text-sm text-[var(--text-primary)] outline-none transition-[border-color,box-shadow] duration-[var(--duration-base)] placeholder:text-[var(--text-tertiary)] hover:border-[var(--brand-green)] focus:border-[var(--brand-forest)] focus:ring-2 focus:ring-[var(--brand-forest)]/15"
                  id="password"
                  placeholder="Ingresa tu contraseña"
                  type={showPassword ? 'text' : 'password'}
                  {...register('password', {
                    required: 'Ingresa tu contraseña.',
                    minLength: {
                      value: 8,
                      message: 'La contraseña debe tener al menos 8 caracteres.',
                    },
                  })}
                />
                <IconButton
                  className="absolute right-1 top-1/2 -translate-y-1/2"
                  label={showPassword ? 'Ocultar contraseña' : 'Mostrar contraseña'}
                  onClick={() => setShowPassword((current) => !current)}
                  type="button"
                >
                  {showPassword ? (
                    <EyeOff
                      aria-hidden="true"
                      size={18}
                    />
                  ) : (
                    <Eye
                      aria-hidden="true"
                      size={18}
                    />
                  )}
                </IconButton>
              </div>
              {errors.password && (
                <p
                  className="mt-1.5 text-xs text-[var(--accent-rose)]"
                  id="password-error"
                  role="alert"
                >
                  {errors.password.message}
                </p>
              )}
            </div>

            {serverError && (
              <p
                className="rounded-lg border border-[var(--accent-rose)]/35 bg-[var(--accent-rose-soft)] px-3.5 py-2.5 text-xs leading-5 text-[var(--accent-rose)]"
                ref={serverErrorRef}
                role="alert"
                tabIndex={-1}
              >
                {serverError}
              </p>
            )}

            <Button
              className="w-full rounded-lg"
              disabled={isSubmitting}
              size="lg"
              type="submit"
            >
              <Building2
                aria-hidden="true"
                size={17}
                strokeWidth={1.8}
              />
              {isSubmitting ? 'Ingresando…' : 'Ingresar a mi espacio'}
            </Button>
          </form>

          <DemoAccessBar
            disabled={isSubmitting}
            onSelect={handleDemoSelect}
          />

          <p className="mt-4 text-center text-xs leading-5 text-[var(--text-secondary)]">
            ¿Necesitas acceso? Solicita una invitación al administrador de tu organización.
          </p>
          <p className="mt-2 text-center text-xs leading-5 text-[var(--text-tertiary)]">
            Al continuar, aceptas nuestros términos de uso y política de privacidad.
          </p>
        </div>
      </section>
    </section>
  )
}

interface RoleOptionProps {
  id: string
  title: string
  selected: boolean
  value: UserRole
  register: UseFormRegister<LoginCredentials>
  icon: LucideIcon
}

function RoleOption({ id, title, selected, value, register, icon: Icon }: RoleOptionProps) {
  return (
    <label
      className={`flex min-h-11 cursor-pointer items-center justify-center gap-2 rounded-lg px-3 py-2.5 text-sm font-semibold transition-[background-color,color] duration-[var(--duration-base)] focus-within:ring-2 focus-within:ring-[var(--brand-green-light)] ${
        selected
          ? 'bg-[var(--brand-forest)] text-white'
          : 'text-[var(--text-secondary)] hover:bg-[var(--surface)] hover:text-[var(--brand-ink)]'
      }`}
      htmlFor={id}
    >
      <input
        className={selected ? 'size-4 accent-white' : 'size-4 accent-[var(--brand-forest)]'}
        id={id}
        type="radio"
        value={value}
        {...register('role', { required: true })}
      />
      <Icon
        aria-hidden="true"
        size={16}
        strokeWidth={1.8}
      />
      <span>{title}</span>
    </label>
  )
}
