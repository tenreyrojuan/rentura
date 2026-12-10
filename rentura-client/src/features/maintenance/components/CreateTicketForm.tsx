import { useState } from 'react'
import { CirclePlus } from 'lucide-react'
import { useForm, useWatch } from 'react-hook-form'
import { Button } from '../../../shared/components/ui/Button'
import { Card, CardBody, CardHeader } from '../../../shared/components/ui/Card'
import { Input } from '../../../shared/components/ui/Input'
import { Notice } from '../../../shared/components/ui/Notice'
import { FormSelect } from '../../../shared/components/ui/Select'
import { Spinner } from '../../../shared/components/ui/Spinner'
import { Textarea } from '../../../shared/components/ui/Textarea'
import { categoryLabels, priorityLabels } from '../domain/ticketMetadata'
import type {
  CreateTicketInput,
  MaintenanceCategory,
  MaintenanceUnitView,
  TicketPriority,
} from '../types'

export interface CreateTicketFormProps {
  requestableUnits: MaintenanceUnitView[]
  loading: boolean
  onCreate: (input: CreateTicketInput) => Promise<boolean>
}

interface CreateTicketFormValues {
  unitId: string
  title: string
  category: MaintenanceCategory
  priority: TicketPriority
  description: string
}

export function CreateTicketForm({ requestableUnits, loading, onCreate }: CreateTicketFormProps) {
  const [success, setSuccess] = useState('')
  const {
    register,
    handleSubmit,
    control,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<CreateTicketFormValues>({
    defaultValues: { category: 'OTHER', priority: 'NORMAL' },
  })
  const selectedPriority = useWatch({ control, name: 'priority' })

  const submit = async (values: CreateTicketFormValues) => {
    setSuccess('')
    const created = await onCreate(values)
    if (created) {
      reset()
      setSuccess('Solicitud creada. Puedes seguir su estado en esta página.')
    }
  }

  return (
    <Card>
      <CardHeader>
        <div className="flex items-center gap-3">
          <span className="grid size-10 place-items-center bg-(--muted) text-(--brand-green)">
            <CirclePlus
              aria-hidden="true"
              size={19}
              strokeWidth={1.8}
            />
          </span>
          <div>
            <h3 className=" text-xl  text-(--brand-ink)">Crear solicitud</h3>
            <p className="mt-0.5 text-sm text-(--text-secondary)">
              Describe el problema para que el propietario pueda revisarlo.
            </p>
          </div>
        </div>
      </CardHeader>
      <CardBody>
        {loading ? (
          <Spinner label="Cargando unidades disponibles…" />
        ) : requestableUnits.length ? (
          <form
            className="grid gap-4 md:grid-cols-2"
            onSubmit={handleSubmit(submit)}
          >
            <FormSelect
              control={control}
              error={errors.unitId?.message}
              id="ticket-unit"
              label="Unidad"
              name="unitId"
              rules={{ required: 'Selecciona la unidad.' }}
            >
              <option value="">Selecciona una unidad</option>
              {requestableUnits.map((unit) => (
                <option
                  key={unit.id}
                  value={unit.id}
                >
                  {unit.propertyName} · Unidad {unit.number}
                </option>
              ))}
            </FormSelect>

            <Input
              error={errors.title?.message}
              id="ticket-title"
              label="¿Qué necesita atención?"
              placeholder="Ej.: pérdida debajo de la pileta"
              {...register('title', {
                required: 'Escribe un título.',
                maxLength: { value: 120, message: 'Máximo 120 caracteres.' },
              })}
            />

            <FormSelect
              control={control}
              id="ticket-category"
              label="Categoría"
              name="category"
              rules={{ required: true }}
            >
              {Object.entries(categoryLabels).map(([value, label]) => (
                <option
                  key={value}
                  value={value}
                >
                  {label}
                </option>
              ))}
            </FormSelect>

            <div>
              <FormSelect
                control={control}
                id="ticket-priority"
                label="Prioridad"
                name="priority"
                rules={{ required: true }}
              >
                {Object.entries(priorityLabels).map(([value, label]) => (
                  <option
                    key={value}
                    value={value}
                  >
                    {label}
                  </option>
                ))}
              </FormSelect>
              {selectedPriority === 'EMERGENCY' ? (
                <p
                  className="mt-1.5 text-xs font-medium text-(--accent-rose)"
                  role="note"
                >
                  Si hay peligro inmediato para personas, contacta a los servicios de emergencia;
                  Rentura no es un canal de emergencia.
                </p>
              ) : (
                <p className="mt-1.5 text-xs text-(--text-tertiary)">
                  Reserva “Emergencia” para riesgos inmediatos para personas o propiedad.
                </p>
              )}
            </div>

            <div className="md:col-span-2">
              <Textarea
                error={errors.description?.message}
                id="ticket-description"
                label="Descripción"
                placeholder="Cuéntanos cuándo comenzó y qué observaste."
                {...register('description', {
                  required: 'Agrega una descripción.',
                  maxLength: { value: 2000, message: 'Máximo 2.000 caracteres.' },
                })}
              />
            </div>

            <div className="flex flex-wrap items-center justify-between gap-3 md:col-span-2">
              {success ? <Notice kind="success">{success}</Notice> : <span />}
              <Button
                disabled={isSubmitting}
                type="submit"
              >
                {isSubmitting ? 'Enviando…' : 'Enviar solicitud'}
              </Button>
            </div>
          </form>
        ) : (
          <p className="bg-(--muted) p-4 text-sm text-(--text-secondary)">
            No encontramos una unidad con contrato activo asociada a tu cuenta. Contacta al
            propietario para que vincule tu acceso.
          </p>
        )}
      </CardBody>
    </Card>
  )
}
