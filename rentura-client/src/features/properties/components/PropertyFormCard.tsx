import { X } from 'lucide-react'
import { useForm } from 'react-hook-form'
import { Button } from '../../../shared/components/ui/Button'
import { Card, CardBody, CardHeader } from '../../../shared/components/ui/Card'
import { IconButton } from '../../../shared/components/ui/IconButton'
import { propertyValidationRules } from '../domain/propertyMeta'
import type { CreatePropertyInput, PropertyListItem } from '../types'
import { FieldControl } from './FieldControl'

export interface PropertyFormCardProps {
  initialValues: PropertyListItem | null
  onSubmit: (values: CreatePropertyInput) => Promise<void>
  onCancel: () => void
}

export function PropertyFormCard({ initialValues, onSubmit, onCancel }: PropertyFormCardProps) {
  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<CreatePropertyInput>({
    defaultValues: {
      name: initialValues?.name ?? '',
      address: initialValues?.address ?? '',
      city: initialValues?.city ?? '',
    },
  })

  return (
    <Card aria-label={initialValues ? 'Editar propiedad' : 'Crear propiedad'}>
      <CardHeader>
        <div className="flex items-start justify-between gap-4">
          <div>
            <h3 className=" text-xl  text-(--brand-ink)">
              {initialValues ? 'Editar propiedad' : 'Nueva propiedad'}
            </h3>
            <p className="mt-1 text-sm text-(--text-secondary)">
              Completa los datos básicos del inmueble.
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
          className="grid gap-4 sm:grid-cols-2"
          onSubmit={handleSubmit(onSubmit)}
        >
          <FieldControl
            error={errors.name?.message}
            id="property-name"
            label="Nombre"
            variant="form"
            {...register('name', propertyValidationRules.name)}
          />
          <FieldControl
            error={errors.address?.message}
            id="property-address"
            label="Dirección"
            variant="form"
            {...register('address', propertyValidationRules.address)}
          />
          <FieldControl
            error={errors.city?.message}
            id="property-city"
            label="Ciudad"
            variant="form"
            {...register('city', propertyValidationRules.city)}
          />
          <div className="flex items-end justify-end gap-2 sm:col-span-2">
            <Button
              onClick={onCancel}
              type="button"
              variant="secondary"
            >
              Cancelar
            </Button>
            <Button
              disabled={isSubmitting}
              type="submit"
            >
              {isSubmitting ? 'Guardando…' : initialValues ? 'Guardar cambios' : 'Crear propiedad'}
            </Button>
          </div>
        </form>
      </CardBody>
    </Card>
  )
}
