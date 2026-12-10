import { useForm } from 'react-hook-form'
import { Button } from '../../../shared/components/ui/Button'
import { unitValidationRules } from '../domain/propertyMeta'
import { toCreateUnitInput, type UnitCreateFormValues } from '../domain/unitPayloads'
import type { CreateUnitInput } from '../types'
import { FieldControl } from './FieldControl'

export interface UnitCreateFormProps {
  onCreate: (input: CreateUnitInput) => Promise<boolean>
  disabled: boolean
}

export function UnitCreateForm({ onCreate, disabled }: UnitCreateFormProps) {
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<UnitCreateFormValues>({
    defaultValues: { number: '', monthlyRent: '' },
  })

  if (disabled) {
    return (
      <p className="border-l-2 border-(--border-strong) bg-(--muted) p-3 text-sm text-(--text-secondary)">
        Reactiva la propiedad para agregar unidades nuevas.
      </p>
    )
  }

  return (
    <form
      className="grid gap-3 bg-(--canvas) p-4 sm:grid-cols-[1fr_1fr_auto] sm:items-end"
      onSubmit={handleSubmit(async (values) => {
        const created = await onCreate(toCreateUnitInput(values))
        if (created) reset()
      })}
    >
      <FieldControl
        error={errors.number?.message}
        id="new-unit-number"
        label="Número o identificador"
        placeholder="Ej.: 2A"
        variant="form"
        {...register('number', unitValidationRules.createNumber)}
      />
      <FieldControl
        error={errors.monthlyRent?.message}
        id="new-unit-rent"
        label="Alquiler mensual (ARS)"
        min="0.01"
        placeholder="0"
        step="0.01"
        type="number"
        variant="form"
        {...register('monthlyRent', unitValidationRules.monthlyRent)}
      />
      <Button
        className="h-10"
        disabled={isSubmitting}
        type="submit"
      >
        {isSubmitting ? 'Agregando…' : 'Agregar unidad'}
      </Button>
    </form>
  )
}
