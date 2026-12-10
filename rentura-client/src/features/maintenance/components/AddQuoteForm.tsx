import { useForm } from 'react-hook-form'
import { Button } from '../../../shared/components/ui/Button'
import { Input } from '../../../shared/components/ui/Input'
import { Textarea } from '../../../shared/components/ui/Textarea'

export interface AddQuoteFormValues {
  vendor: string
  amount: string
  notes?: string
}

export interface AddQuoteFormProps {
  onSubmit: (values: AddQuoteFormValues) => Promise<void>
  onCancel: () => void
}

export function AddQuoteForm({ onSubmit, onCancel }: AddQuoteFormProps) {
  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<AddQuoteFormValues>()

  return (
    <form
      className="mt-4 border border-(--border) bg-(--canvas) p-4"
      onSubmit={handleSubmit(onSubmit)}
    >
      <h4 className="mb-3 text-sm font-semibold text-(--brand-ink)">Agregar presupuesto</h4>
      <div className="grid gap-3 sm:grid-cols-2">
        <Input
          error={errors.vendor?.message}
          label="Proveedor"
          placeholder="Nombre del proveedor"
          {...register('vendor', { required: 'Indica quién realizó el presupuesto.' })}
        />
        <Input
          error={errors.amount?.message}
          label="Importe (ARS)"
          min="0.01"
          placeholder="0"
          step="0.01"
          type="number"
          {...register('amount', {
            required: 'Indica el importe.',
            min: { value: 0.01, message: 'El importe debe ser mayor a cero.' },
          })}
        />
      </div>
      <div className="mt-3">
        <Textarea
          label="Detalle (opcional)"
          {...register('notes')}
        />
      </div>
      <div className="mt-3 flex justify-end gap-2">
        <Button
          onClick={onCancel}
          type="button"
          variant="ghost"
        >
          Cancelar
        </Button>
        <Button
          disabled={isSubmitting}
          type="submit"
        >
          Guardar presupuesto
        </Button>
      </div>
    </form>
  )
}
