import { useState } from 'react'
import { UserPlus } from 'lucide-react'
import { Button } from '../../../shared/components/ui/Button'
import { Notice } from '../../../shared/components/ui/Notice'
import { SectionHeader } from '../../../shared/components/ui/SectionHeader'
import { StatStrip } from '../../../shared/components/ui/StatStrip'
import { WorkspaceSkeleton } from '../../../shared/components/ui/WorkspaceSkeleton'
import { InvitationFormCard } from '../components/InvitationFormCard'
import { InvitationsList } from '../components/InvitationsList'
import { TenantsList } from '../components/TenantsList'
import { buildTenantStats } from '../domain/tenantStats'
import { useTenants } from '../hooks/useTenants'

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

  function handleAction(message: string) {
    setSuccess(message)
    window.setTimeout(() => setSuccess(''), 5000)
  }

  function openInviteForm() {
    setShowInviteForm(true)
    document.getElementById('invitar-inquilino')?.scrollIntoView({
      behavior: window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth',
      block: 'start',
    })
  }

  if (loading) {
    return <WorkspaceSkeleton label="Cargando inquilinos…" />
  }

  const stats = buildTenantStats(tenants, invitations)

  return (
    <section className="mx-auto max-w-360 space-y-6 px-5 py-8 sm:space-y-8 sm:px-8 lg:px-12">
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
        <InvitationFormCard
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

      <StatStrip items={stats} />

      <TenantsList
        onInvite={openInviteForm}
        tenants={tenants}
        onUpdate={async (id, input) => {
          const result = await updateTenant(id, input)
          if (result) handleAction('Cambios del inquilino guardados.')
          return result
        }}
      />

      <InvitationsList
        invitations={invitations}
        onInvite={openInviteForm}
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
