import { useEffect, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { useForm } from 'react-hook-form'
import { CheckCircle2, KeyRound, Mail } from 'lucide-react'
import { Button } from '../../../shared/components/ui/Button'
import { Input } from '../../../shared/components/ui/Input'
import { Notice } from '../../../shared/components/ui/Notice'
import { Spinner } from '../../../shared/components/ui/Spinner'
import { useTenantInvitation } from '../hooks/useTenantInvitation'
import type { TenantInvitationVerification } from '../infrastructure/tenantInvitationService'

interface AcceptInvitationFormValues {
  password: string
  confirmPassword: string
}

export function AcceptInvitationPage() {
  const [searchParams] = useSearchParams()
  const token = searchParams.get('token')
  const { verification, loading, error, accept, clearError } = useTenantInvitation(token)
  const [success, setSuccess] = useState('')
  const navigate = useNavigate()

  useEffect(() => {
    if (success) {
      const timeout = window.setTimeout(() => {
        navigate('/login', { replace: true })
      }, 2000)
      return () => window.clearTimeout(timeout)
    }
  }, [success, navigate])

  async function onAccept(values: AcceptInvitationFormValues) {
    clearError()
    const result = await accept(values)
    if (result) setSuccess('¡Listo! Ya puedes iniciar sesión.')
  }

  return (
    <section className="grid min-h-svh bg-[var(--canvas)] lg:grid-cols-[0.9fr_1.1fr]">
      <aside className="surface-dark relative hidden overflow-hidden border-r border-white/10 bg-[var(--brand-forest-deep)] px-10 py-10 text-white lg:flex lg:flex-col lg:justify-between xl:px-16">
        <Brand />
        <div className="relative z-10 max-w-lg">
          <h2 className="font-display text-4xl font-medium leading-[1.05] tracking-[-0.025em] xl:text-5xl">
            Acceso personal para inquilinos.
          </h2>
          <p className="mt-6 max-w-md text-sm leading-7 text-[var(--text-on-brand-secondary)]">
            Al confirmar la invitación vas a poder ver tu contrato vigente, consultar pagos y abrir
            tickets de mantenimiento en tu unidad.
          </p>
          <div className="mt-10 flex items-center gap-2 border-t border-white/15 pt-5 text-xs text-[var(--text-on-brand-secondary)]">
            <Mail
              aria-hidden="true"
              size={14}
              strokeWidth={1.7}
            />
            Enlace personal de un solo uso
          </div>
        </div>
        <div className="relative z-10 flex items-center justify-between text-xs text-[var(--text-on-brand-secondary)]">
          <span>Rentura</span>
          <span>Administración de alquileres</span>
        </div>
      </aside>

      <section className="flex items-center justify-center px-5 py-10 sm:px-10">
        <div className="w-full max-w-md">
          <div className="mb-10 w-fit lg:hidden">
            <Link
              aria-label="Rentura, inicio"
              className="flex w-fit items-center gap-3"
              to="/"
            >
              <span className="grid size-9 place-items-center rounded-md bg-[var(--brand-forest)] font-display text-lg font-semibold leading-none text-white">
                R
              </span>
              <span className="font-display text-2xl font-semibold leading-none text-[var(--brand-forest)]">
                rentura
              </span>
            </Link>
          </div>

          <header className="mb-8">
            <h1 className="font-display text-4xl font-medium leading-[1.05] tracking-[-0.025em] text-[var(--brand-ink)] sm:text-[2.75rem]">
              Aceptar invitación
            </h1>
            <p className="mt-3 text-sm leading-6 text-[var(--text-secondary)]">
              Confirmá tus datos para activar tu acceso en la organización.
            </p>
          </header>

          {loading ? (
            <Spinner label="Verificando invitación…" />
          ) : error && !verification ? (
            <div className="space-y-4">
              <Notice kind="error">{error}</Notice>
              <p className="text-center text-sm text-[var(--text-secondary)]">
                <Link
                  className="text-[var(--brand-green)] hover:underline"
                  to="/login"
                >
                  Ir al inicio de sesión
                </Link>
              </p>
            </div>
          ) : success ? (
            <div className="space-y-4">
              <Notice kind="success">
                <span className="flex items-center gap-2">
                  <CheckCircle2
                    aria-hidden="true"
                    size={18}
                  />
                  {success}
                </span>
              </Notice>
              <p className="text-center text-sm text-[var(--text-secondary)]">
                Redirigiendo al inicio de sesión…
              </p>
            </div>
          ) : (
            <AcceptForm
              error={error}
              verification={verification}
              onSubmit={onAccept}
            />
          )}
        </div>
      </section>
    </section>
  )
}

interface AcceptFormProps {
  verification: TenantInvitationVerification | null
  onSubmit: (values: AcceptInvitationFormValues) => Promise<void>
  error: string
}

function AcceptForm({ verification, onSubmit, error }: AcceptFormProps) {
  const accountExists = verification?.accountExists
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<AcceptInvitationFormValues>({
    defaultValues: { password: '', confirmPassword: '' },
  })

  async function handleAccept(values: AcceptInvitationFormValues) {
    if (!accountExists && values.password !== values.confirmPassword) {
      setError('confirmPassword', {
        message: 'Las contraseñas no coinciden.',
      })
      return
    }
    await onSubmit(values)
  }

  return (
    <form
      className="space-y-5"
      noValidate
      onSubmit={handleSubmit(handleAccept)}
    >
      <div className="border border-[var(--border-strong)] bg-[var(--muted)] p-4">
        <p className="text-xs font-semibold text-[var(--text-tertiary)]">Invitado como</p>
        <p className="mt-1 font-semibold text-[var(--brand-ink)]">{verification?.name}</p>
        <p className="text-sm text-[var(--text-secondary)]">{verification?.email}</p>
      </div>

      {accountExists ? (
        <Notice kind="info">
          Ya existe una cuenta con este correo. No necesitas crear una contraseña: confirma la
          invitación y luego inicia sesión.
        </Notice>
      ) : (
        <>
          <div>
            <Input
              autoComplete="new-password"
              error={errors.password?.message}
              id="password"
              label="Crear contraseña"
              placeholder="Al menos 8 caracteres"
              type="password"
              {...register('password', {
                required: 'Crea una contraseña.',
                minLength: {
                  value: 8,
                  message: 'La contraseña debe tener al menos 8 caracteres.',
                },
              })}
            />
          </div>
          <div>
            <Input
              autoComplete="new-password"
              error={errors.confirmPassword?.message}
              id="confirm-password"
              label="Confirmar contraseña"
              placeholder="Repite la contraseña"
              type="password"
              {...register('confirmPassword', {
                required: 'Confirma la contraseña.',
              })}
            />
          </div>
        </>
      )}

      {error && <Notice kind="error">{error}</Notice>}

      <Button
        className="w-full"
        disabled={isSubmitting}
        size="lg"
        type="submit"
      >
        <KeyRound
          aria-hidden="true"
          size={17}
          strokeWidth={1.8}
        />
        {accountExists
          ? isSubmitting
            ? 'Confirmando…'
            : 'Confirmar invitación'
          : isSubmitting
            ? 'Creando cuenta…'
            : 'Crear cuenta y aceptar'}
      </Button>

      <p className="text-center text-sm text-[var(--text-secondary)]">
        ¿Ya tenés cuenta?{' '}
        <Link
          className="text-[var(--brand-green)] hover:underline"
          to="/login"
        >
          Inicia sesión
        </Link>
      </p>
    </form>
  )
}

function Brand() {
  return (
    <Link
      aria-label="Rentura, inicio"
      className="flex w-fit items-center gap-3"
      to="/"
    >
      <span className="grid size-9 place-items-center rounded-md bg-[var(--surface)] font-display text-lg font-semibold leading-none text-[var(--brand-forest)]">
        R
      </span>
      <span className="font-display text-2xl font-semibold leading-none tracking-[-0.02em]">
        rentura
      </span>
    </Link>
  )
}
