import { useState } from 'react'
import { Check, Copy, X } from 'lucide-react'
import { useForm } from 'react-hook-form'
import { Button } from '../../../shared/components/ui/Button'
import { Card, CardBody, CardHeader } from '../../../shared/components/ui/Card'
import { IconButton } from '../../../shared/components/ui/IconButton'
import { Input } from '../../../shared/components/ui/Input'
import { Notice } from '../../../shared/components/ui/Notice'
import type { InviteTenantInput, InviteTenantResponse } from '../infrastructure/tenantService'

export interface InvitationFormCardProps {
  onCancel: () => void
  onInvite: (input: InviteTenantInput) => Promise<InviteTenantResponse | null>
}

export function InvitationFormCard({ onCancel, onInvite }: InvitationFormCardProps) {
  const [manualLink, setManualLink] = useState<string | null>(null)
  const [deliveryFailed, setDeliveryFailed] = useState(false)
  const [copied, setCopied] = useState(false)
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<InviteTenantInput>({ defaultValues: { name: '', email: '' } })

  async function submit(values: InviteTenantInput) {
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
            <h3 className=" text-xl  text-(--brand-ink)">Invitar a un inquilino</h3>
            <p className="mt-1 text-sm text-(--text-secondary)">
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
          <div className="mt-4 border border-(--border) bg-(--muted) p-3">
            <p className="text-xs font-semibold text-(--brand-forest)">
              Enlace manual (solo desarrollo)
            </p>
            <p className="mt-1 text-xs text-(--text-secondary)">
              El correo no pudo enviarse. Copia y comparte este enlace:
            </p>
            <div className="mt-2 flex items-center gap-2">
              <code className="block flex-1 truncate border border-(--border) bg-white px-2.5 py-1.5  text-xs text-(--brand-ink)">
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
