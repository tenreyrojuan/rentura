import { useState } from 'react'
import { Check, Copy, Edit2, Mail, Send, Trash2, UserPlus, Users, X } from 'lucide-react'
import { useForm } from 'react-hook-form'
import { Button } from '../../../shared/components/ui/Button'
import { Card, CardBody, CardHeader } from '../../../shared/components/ui/Card'
import { IconButton } from '../../../shared/components/ui/IconButton'
import { Input } from '../../../shared/components/ui/Input'
import { Notice } from '../../../shared/components/ui/Notice'
import { FormSelect } from '../../../shared/components/ui/Select'
import { SectionHeader } from '../../../shared/components/ui/SectionHeader'
import { StatStrip } from '../../../shared/components/ui/StatStrip'
import { Badge } from '../../../shared/components/ui/Badge'
import { EmptyState } from '../../../shared/components/EmptyState'
import { WorkspaceSkeleton } from '../../../shared/components/ui/WorkspaceSkeleton'
import { useTenants } from '../hooks/useTenants'

const locale = 'es-AR'

function formatDate(value) {
  if (!value) return '—'
  const date = new Date(value)
  if (Number.isNaN(date.getTime())) return '—'
  return new Intl.DateTimeFormat(locale, {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
  }).format(date)
}

function getTenantStatusMeta(status) {
  switch (status) {
    case 'ACTIVE':
      return { label: 'Activo', variant: 'green' }
    case 'INVITED':
      return { label: 'Invitado', variant: 'amber' }
    case 'SUSPENDED':
      return { label: 'Suspendido', variant: 'rose' }
    default:
      return { label: status ?? 'Desconocido', variant: 'slate' }
  }
}

function getInvitationStatusMeta(status) {
  switch (status) {
    case 'PENDING':
      return { label: 'Pendiente', variant: 'amber' }
    case 'ACCEPTED':
      return { label: 'Aceptada', variant: 'green' }
    case 'REVOKED':
      return { label: 'Revocada', variant: 'slate' }
    case 'EXPIRED':
      return { label: 'Expirada', variant: 'rose' }
    default:
      return { label: status ?? 'Desconocido', variant: 'slate' }
  }
}

export function TenantsPage() {
  const {
    tenants,
    invitations,
    loading,
    error,
    inviteTenant,
    resendInvitation,
    cancelInvitation,
    updateTenant,
  } = useTenants()
  const [showInviteForm, setShowInviteForm] = useState(false)
  const [success, setSuccess] = useState('')

  const activeTenants = tenants.filter((tenant) => tenant.status === 'ACTIVE')
  const pendingInvitations = invitations.filter((invitation) => invitation.status === 'PENDING')

  function handleAction(message) {
    setSuccess(message)
    window.setTimeout(() => setSuccess(''), 5000)
  }

  if (loading) {
    return <WorkspaceSkeleton label="Cargando inquilinos…" />
  }

  return (
    <section className="mx-auto max-w-[1440px] space-y-6 px-5 py-8 sm:space-y-8 sm:px-8 lg:px-12">
      <SectionHeader
        as="h1"
        description="Gestiona a tus inquilinos y envía o cancela invitaciones de acceso."
        title="Inquilinos"
      >
        <Button
          onClick={() => setShowInviteForm((current) => !current)}
          variant={showInviteForm ? 'secondary' : 'primary'}
        >
          <UserPlus
            aria-hidden="true"
            size={17}
            strokeWidth={1.8}
          />
          {showInviteForm ? 'Cerrar formulario' : 'Invitar inquilino'}
        </Button>
      </SectionHeader>

      {success && <Notice kind="success">{success}</Notice>}
      {error && <Notice kind="error">{error}</Notice>}

      {showInviteForm && (
        <InvitationForm
          onCancel={() => setShowInviteForm(false)}
          onInvite={async (input) => {
            const result = await inviteTenant(input)
            if (result?.emailSent) {
              setShowInviteForm(false)
              handleAction(`Invitación enviada a ${result.invitation.email}.`)
            }
            return result
          }}
        />
      )}

      <StatStrip
        items={[
          { label: 'Total de inquilinos', value: tenants.length },
          { label: 'Inquilinos activos', value: activeTenants.length },
          { label: 'Invitaciones pendientes', value: pendingInvitations.length },
        ]}
      />

      <TenantsList
        onInvite={() => {
          setShowInviteForm(true)
          document.getElementById('invitar-inquilino')?.scrollIntoView({
            behavior: window.matchMedia('(prefers-reduced-motion: reduce)').matches
              ? 'auto'
              : 'smooth',
            block: 'start',
          })
        }}
        tenants={tenants}
        onUpdate={async (id, input) => {
          const result = await updateTenant(id, input)
          if (result) handleAction('Cambios del inquilino guardados.')
          return result
        }}
      />

      <InvitationsList
        invitations={invitations}
        onInvite={() => {
          setShowInviteForm(true)
          document.getElementById('invitar-inquilino')?.scrollIntoView({
            behavior: window.matchMedia('(prefers-reduced-motion: reduce)').matches
              ? 'auto'
              : 'smooth',
            block: 'start',
          })
        }}
        onCancel={async (id) => {
          const result = await cancelInvitation(id)
          if (result) handleAction('Invitación revocada. El enlace ya no puede utilizarse.')
          return result
        }}
        onResend={async (id) => {
          const result = await resendInvitation(id)
          if (result) handleAction('Invitación reenviada.')
          return result
        }}
      />
    </section>
  )
}

function InvitationForm({ onCancel, onInvite }) {
  const [manualLink, setManualLink] = useState(null)
  const [deliveryFailed, setDeliveryFailed] = useState(false)
  const [copied, setCopied] = useState(false)
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting },
  } = useForm({ defaultValues: { name: '', email: '' } })

  async function submit(values) {
    setManualLink(null)
    setDeliveryFailed(false)
    const result = await onInvite(values)
    if (result) {
      reset()
      if (result.emailSent === false) {
        if (import.meta.env.DEV && result.inviteUrl) {
          setManualLink(result.inviteUrl)
        } else {
          setDeliveryFailed(true)
        }
      }
    }
  }

  async function copyLink() {
    if (!manualLink) return
    try {
      await navigator.clipboard.writeText(manualLink)
      setCopied(true)
      window.setTimeout(() => setCopied(false), 2000)
    } catch {
      setCopied(false)
    }
  }

  return (
    <Card
      aria-label="Invitar a un inquilino"
      className="scroll-mt-20"
      id="invitar-inquilino"
    >
      <CardHeader>
        <div className="flex items-start justify-between gap-4">
          <div>
            <h3 className=" text-xl  text-[var(--brand-ink)]">Invitar a un inquilino</h3>
            <p className="mt-1 text-sm text-[var(--text-secondary)]">
              Enviaremos un correo con un enlace para unirse a tu organización.
            </p>
          </div>
          <IconButton
            label="Cerrar formulario"
            onClick={onCancel}
          >
            <X
              aria-hidden="true"
              size={18}
            />
          </IconButton>
        </div>
      </CardHeader>
      <CardBody>
        <form
          className="grid gap-4 sm:grid-cols-[1fr_1fr_auto] sm:items-end"
          onSubmit={handleSubmit(submit)}
        >
          <Input
            autoComplete="name"
            error={errors.name?.message}
            id="invite-name"
            label="Nombre"
            placeholder="Ej.: María González"
            {...register('name', {
              required: 'Ingresa el nombre del inquilino.',
              maxLength: { value: 120, message: 'Máximo 120 caracteres.' },
            })}
          />
          <Input
            autoComplete="email"
            error={errors.email?.message}
            id="invite-email"
            label="Correo electrónico"
            placeholder="nombre@correo.com"
            type="email"
            {...register('email', {
              required: 'Ingresa un correo electrónico.',
              pattern: {
                value: /^[^\s@]+@[^\s@]+\.[^\s@]+$/,
                message: 'Ingresa un correo electrónico válido.',
              },
            })}
          />
          <Button
            className="h-10"
            disabled={isSubmitting}
            type="submit"
          >
            {isSubmitting ? 'Enviando…' : 'Enviar invitación'}
          </Button>
        </form>

        {manualLink && (
          <div className="mt-4 border border-[var(--border)] bg-[var(--muted)] p-3">
            <p className="text-xs font-semibold text-[var(--brand-forest)]">
              Enlace manual (solo desarrollo)
            </p>
            <p className="mt-1 text-xs text-[var(--text-secondary)]">
              El correo no pudo enviarse. Copia y comparte este enlace:
            </p>
            <div className="mt-2 flex items-center gap-2">
              <code className="block flex-1 truncate border border-[var(--border)] bg-white px-2.5 py-1.5  text-xs text-[var(--brand-ink)]">
                {manualLink}
              </code>
              <Button
                className="h-8 px-2.5"
                onClick={copyLink}
                size="sm"
                variant="secondary"
              >
                {copied ? (
                  <Check
                    aria-hidden="true"
                    size={16}
                  />
                ) : (
                  <Copy
                    aria-hidden="true"
                    size={16}
                  />
                )}
                <span className="sr-only">Copiar enlace</span>
              </Button>
            </div>
          </div>
        )}

        {deliveryFailed && (
          <Notice
            className="mt-4"
            kind="info"
          >
            La invitación quedó creada, pero el correo no pudo enviarse. Solicita asistencia al
            administrador para compartir el enlace.
          </Notice>
        )}
      </CardBody>
    </Card>
  )
}

function TenantsList({ tenants, onUpdate, onInvite }) {
  return (
    <section aria-label="Inquilinos registrados">
      <Card>
        <CardHeader>
          <div className="flex items-center gap-3">
            <span className="grid size-10 place-items-center bg-[var(--muted)] text-[var(--brand-green)]">
              <Users
                aria-hidden="true"
                size={19}
                strokeWidth={1.8}
              />
            </span>
            <div>
              <h3 className=" text-xl  text-[var(--brand-ink)]">Inquilinos registrados</h3>
              <p className="mt-0.5 text-sm text-[var(--text-secondary)]">
                Personas que ya aceptaron una invitación.
              </p>
            </div>
          </div>
        </CardHeader>
        <CardBody>
          {tenants.length ? (
            <ul className="divide-y divide-[var(--border)]">
              {tenants.map((tenant) => (
                <li key={tenant.id}>
                  <TenantRow
                    tenant={tenant}
                    onUpdate={onUpdate}
                  />
                </li>
              ))}
            </ul>
          ) : (
            <EmptyState
              description="Invita a tus inquilinos para que puedan acceder a su espacio."
              title="Aún no hay inquilinos"
            >
              <Button
                onClick={onInvite}
                size="sm"
                type="button"
              >
                Invitar inquilino
              </Button>
            </EmptyState>
          )}
        </CardBody>
      </Card>
    </section>
  )
}

function TenantRow({ tenant, onUpdate }) {
  const [isEditing, setIsEditing] = useState(false)
  const statusMeta = getTenantStatusMeta(tenant.status)
  const {
    register,
    handleSubmit,
    control,
    reset,
    formState: { errors, isSubmitting },
  } = useForm({
    defaultValues: { name: tenant.name, status: tenant.status },
  })

  async function submit(values) {
    const result = await onUpdate(tenant.id, values)
    if (result) setIsEditing(false)
  }

  if (isEditing) {
    return (
      <form
        className="grid gap-3 py-4 sm:grid-cols-[1fr_1fr_auto_auto] sm:items-end"
        onSubmit={handleSubmit(submit)}
      >
        <Input
          error={errors.name?.message}
          id={`tenant-${tenant.id}-name`}
          label="Nombre"
          {...register('name', {
            required: 'Ingresa un nombre.',
            maxLength: { value: 120, message: 'Máximo 120 caracteres.' },
          })}
        />
        <FormSelect
          control={control}
          error={errors.status?.message}
          id={`tenant-${tenant.id}-status`}
          label="Estado"
          name="status"
        >
          <option value="ACTIVE">Activo</option>
          <option value="SUSPENDED">Suspendido</option>
        </FormSelect>
        <Button
          className="h-10"
          disabled={isSubmitting}
          type="submit"
        >
          {isSubmitting ? 'Guardando…' : 'Guardar'}
        </Button>
        <Button
          className="h-10"
          onClick={() => {
            reset({ name: tenant.name, status: tenant.status })
            setIsEditing(false)
          }}
          type="button"
          variant="secondary"
        >
          Cancelar
        </Button>
      </form>
    )
  }

  return (
    <div className="flex flex-col gap-3 py-4 sm:flex-row sm:items-center">
      <span className="grid size-10 shrink-0 place-items-center bg-[var(--muted)] text-[var(--brand-green)]">
        <Mail
          aria-hidden="true"
          size={18}
          strokeWidth={1.8}
        />
      </span>
      <div className="min-w-0 flex-1">
        <div className="flex flex-wrap items-center gap-2">
          <h4 className=" text-lg  text-[var(--brand-ink)]">{tenant.name}</h4>
          <Badge variant={statusMeta.variant}>{statusMeta.label}</Badge>
        </div>
        <p className="mt-0.5 text-sm text-[var(--text-secondary)]">{tenant.email}</p>
      </div>
      <div className="text-sm text-[var(--text-secondary)]">
        <span className="font-medium text-[var(--brand-ink)]">{tenant.activeLeaseCount ?? 0}</span>{' '}
        {tenant.activeLeaseCount === 1 ? 'contrato activo' : 'contratos activos'}
      </div>
      <div className="text-sm text-[var(--text-tertiary)]">Desde {formatDate(tenant.joinedAt)}</div>
      <Button
        className="self-start sm:self-auto"
        onClick={() => setIsEditing(true)}
        size="sm"
        variant="secondary"
      >
        <Edit2
          aria-hidden="true"
          size={15}
        />
        Editar
      </Button>
    </div>
  )
}

function InvitationsList({ invitations, onCancel, onResend, onInvite }) {
  return (
    <section aria-label="Invitaciones enviadas">
      <Card>
        <CardHeader>
          <div className="flex items-center gap-3">
            <span className="grid size-10 place-items-center bg-[var(--muted)] text-[var(--brand-green)]">
              <Send
                aria-hidden="true"
                size={19}
                strokeWidth={1.8}
              />
            </span>
            <div>
              <h3 className=" text-xl  text-[var(--brand-ink)]">Invitaciones enviadas</h3>
              <p className="mt-0.5 text-sm text-[var(--text-secondary)]">
                Estado de los enlaces de invitación pendientes.
              </p>
            </div>
          </div>
        </CardHeader>
        <CardBody>
          {invitations.length ? (
            <ul className="divide-y divide-[var(--border)]">
              {invitations.map((invitation) => (
                <li key={invitation.id}>
                  <InvitationRow
                    invitation={invitation}
                    onCancel={onCancel}
                    onResend={onResend}
                  />
                </li>
              ))}
            </ul>
          ) : (
            <EmptyState
              description="Aquí verás las invitaciones que envíes. El enlace vence a los 7 días y se usa una sola vez."
              title="No hay invitaciones activas"
            >
              <Button
                onClick={onInvite}
                size="sm"
                type="button"
                variant="secondary"
              >
                Enviar una invitación
              </Button>
            </EmptyState>
          )}
        </CardBody>
      </Card>
    </section>
  )
}

function InvitationRow({ invitation, onCancel, onResend }) {
  const [confirmCancel, setConfirmCancel] = useState(false)
  const statusMeta = getInvitationStatusMeta(invitation.status)
  const canManage = invitation.status === 'PENDING'

  return (
    <div className="flex flex-col gap-3 py-4 sm:flex-row sm:items-center">
      <div className="min-w-0 flex-1">
        <div className="flex flex-wrap items-center gap-2">
          <h4 className=" text-lg  text-[var(--brand-ink)]">{invitation.name}</h4>
          <Badge variant={statusMeta.variant}>{statusMeta.label}</Badge>
        </div>
        <p className="mt-0.5 text-sm text-[var(--text-secondary)]">{invitation.email}</p>
      </div>
      <div className="text-sm text-[var(--text-tertiary)]">
        <span className="block">Enviada {formatDate(invitation.createdAt)}</span>
        {invitation.expiresAt && (
          <span className="block">Expira {formatDate(invitation.expiresAt)}</span>
        )}
      </div>
      {canManage && (
        <div className="flex flex-wrap items-center gap-2">
          <Button
            onClick={() => onResend(invitation.id)}
            size="sm"
            variant="secondary"
          >
            <Send
              aria-hidden="true"
              size={14}
            />
            Reenviar
          </Button>
          {confirmCancel ? (
            <span className="inline-flex flex-wrap items-center gap-2 text-xs">
              <span className="text-[var(--text-secondary)]">¿Revocar?</span>
              <Button
                onClick={async () => {
                  await onCancel(invitation.id)
                  setConfirmCancel(false)
                }}
                size="sm"
                variant="danger"
              >
                Sí, revocar
              </Button>
              <Button
                onClick={() => setConfirmCancel(false)}
                size="sm"
                variant="ghost"
              >
                Volver
              </Button>
            </span>
          ) : (
            <Button
              onClick={() => setConfirmCancel(true)}
              size="sm"
              variant="ghost"
            >
              <Trash2
                aria-hidden="true"
                size={14}
              />
              Revocar
            </Button>
          )}
        </div>
      )}
    </div>
  )
}
