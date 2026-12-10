import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Button } from '../../../shared/components/ui/Button'
import { FormSelect } from '../../../shared/components/ui/Select'
import { formatCurrency } from '../../../shared/i18n/locale'
import {
  editableUnitStatusOptions,
  unitStatusMeta,
  unitValidationRules,
} from '../domain/propertyMeta'
import { toUpdateUnitInput, type UnitRowFormValues } from '../domain/unitPayloads'
import type { UnitListItem, UpdateUnitInput } from '../types'
import { FieldControl } from './FieldControl'

export interface UnitRowProps {
  unit: UnitListItem
  onSave: (input: UpdateUnitInput) => Promise<boolean>
  onArchive: () => Promise<boolean>
  onReactivate: () => Promise<boolean>
}

export function UnitRow({ unit, onSave, onArchive, onReactivate }: UnitRowProps) {
  const [editing, setEditing] = useState(false)
  const {
    register,
    handleSubmit,
    control,
    reset,
    formState: { isSubmitting, errors },
  } = useForm<UnitRowFormValues>({
    defaultValues: { number: unit.number, monthlyRent: unit.monthlyRent, status: unit.status },
  })

  async function save(values: UnitRowFormValues) {
    const updated = await onSave(toUpdateUnitInput(unit.status, values))
    if (updated) {
      setEditing(false)
      reset(values)
    }
  }

  const statusLabel = unitStatusMeta[unit.status].label

  return (
    <li className="flex flex-col gap-3 py-4 sm:flex-row sm:items-center">
      {editing && unit.status !== 'INACTIVE' ? (
        <form
          className="grid flex-1 gap-3 sm:grid-cols-[1fr_1fr_1fr_auto_auto]"
          onSubmit={handleSubmit(save)}
        >
          <FieldControl
            error={errors.number?.message}
            id={`unit-${unit.id}-number`}
            label="Unidad"
            variant="inline"
            {...register('number', unitValidationRules.editNumber)}
          />
          <FieldControl
            error={errors.monthlyRent?.message}
            id={`unit-${unit.id}-rent`}
            label="Alquiler mensual"
            min="0.01"
            step="0.01"
            type="number"
            variant="inline"
            {...register('monthlyRent', unitValidationRules.monthlyRent)}
          />
          {unit.status === 'OCCUPIED' ? (
            <p className="self-end pb-2 text-xs text-(--text-secondary)">Ocupada por contrato</p>
          ) : (
            <FormSelect
              control={control}
              id={`unit-${unit.id}-status`}
              label="Estado"
              name="status"
            >
              {editableUnitStatusOptions.map((option) => (
                <option
                  key={option.value}
                  value={option.value}
                >
                  {option.label}
                </option>
              ))}
            </FormSelect>
          )}
          <Button
            className="self-end"
            disabled={isSubmitting}
            size="sm"
            type="submit"
          >
            Guardar
          </Button>
          <Button
            className="self-end"
            onClick={() => setEditing(false)}
            size="sm"
            type="button"
            variant="secondary"
          >
            Cancelar
          </Button>
        </form>
      ) : (
        <>
          <span className="min-w-0 flex-1">
            <span className="block text-sm font-semibold text-(--brand-ink)">
              Unidad {unit.number}
            </span>
            <span className="mt-1 block text-xs text-(--text-secondary)">{statusLabel}</span>
          </span>
          <strong className="text-sm text-(--brand-ink)">{formatCurrency(unit.monthlyRent)}</strong>
          {unit.status === 'INACTIVE' ? (
            <Button
              onClick={onReactivate}
              size="sm"
              variant="secondary"
            >
              Reactivar
            </Button>
          ) : (
            <>
              <Button
                onClick={() => setEditing(true)}
                size="sm"
                variant="secondary"
              >
                Editar
              </Button>
              {unit.status !== 'OCCUPIED' && (
                <Button
                  onClick={onArchive}
                  size="sm"
                  variant="ghost"
                >
                  Archivar
                </Button>
              )}
            </>
          )}
        </>
      )}
    </li>
  )
}
