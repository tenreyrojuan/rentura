import { useState } from 'react'
import { Edit2, Mail } from 'lucide-react'
import { useForm } from 'react-hook-form'
import { Badge } from '../../../shared/components/ui/Badge'
import { Button } from '../../../shared/components/ui/Button'
import { Input } from '../../../shared/components/ui/Input'
import { FormSelect } from '../../../shared/components/ui/Select'
import { formatActiveLeaseLabel, formatTenantDate } from '../domain/tenantFormatters'
import { getEditableTenantStatus, getTenantStatusMeta } from '../domain/tenantStatus'
import type {
  Tenant,
  TenantEditableStatus,
  UpdateTenantInput,
} from '../infrastructure/tenantService'

interface TenantEditFormValues {
  name: string
  status: TenantEditableStatus
}

export interface TenantRowProps {
  tenant: Tenant
  onUpdate: (id: string, input: UpdateTenantInput) => Promise<Tenant | null>
}

export function TenantRow({ tenant, onUpdate }: TenantRowProps) {
  const [isEditing, setIsEditing] = useState(false)
  const statusMeta = getTenantStatusMeta(tenant.status)
  const editableStatus = getEditableTenantStatus(tenant.status)
  const {
    register,
    handleSubmit,
    control,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<TenantEditFormValues>({
    defaultValues: { name: tenant.name, status: editableStatus },
  })

  async function submit(values: TenantEditFormValues) {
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
            reset({ name: tenant.name, status: editableStatus })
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
      <span className="grid size-10 shrink-0 place-items-center bg-(--muted) text-(--brand-green)">
        <Mail
          aria-hidden="true"
          size={18}
          strokeWidth={1.8}
        />
      </span>
      <div className="min-w-0 flex-1">
        <div className="flex flex-wrap items-center gap-2">
          <h4 className=" text-lg  text-(--brand-ink)">{tenant.name}</h4>
          <Badge variant={statusMeta.variant}>{statusMeta.label}</Badge>
        </div>
        <p className="mt-0.5 text-sm text-(--text-secondary)">{tenant.email}</p>
      </div>
      <div className="text-sm text-(--text-secondary)">
        <span className="font-medium text-(--brand-ink)">{tenant.activeLeaseCount ?? 0}</span>{' '}
        {formatActiveLeaseLabel(tenant.activeLeaseCount)}
      </div>
      <div className="text-sm text-(--text-tertiary)">
        Desde {formatTenantDate(tenant.joinedAt)}
      </div>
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
