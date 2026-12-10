import { useForm } from 'react-hook-form'
import { Button } from '../../../shared/components/ui/Button'
import { Input } from '../../../shared/components/ui/Input'
import { toDateInputValue } from '../domain/paymentFormatting'
import {
  buildUpdatePaymentPayload,
  getEditPaymentDefaultValues,
  type PaymentEditFormValues,
} from '../domain/paymentPayloads'
import type { PaymentView, UpdatePaymentInput } from '../types'

export interface PaymentEditFormProps {
  payment: PaymentView
  onSave: (input: UpdatePaymentInput) => Promise<void>
  onCancel: () => void
}

export function PaymentEditForm({ payment, onSave, onCancel }: PaymentEditFormProps) {
  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<PaymentEditFormValues>({
    defaultValues: getEditPaymentDefaultValues(payment),
  })

  return (
    <form
      className="mt-4 grid gap-4 border border-(--border) bg-(--muted) p-4 sm:grid-cols-2"
      onSubmit={handleSubmit((values) =>
        onSave(buildUpdatePaymentPayload(values, payment.category)),
      )}
    >
      <Input
        error={errors.amount?.message}
        id={`edit-payment-${payment.id}-amount`}
        label="Importe"
        min="0.01"
        step="0.01"
        type="number"
        {...register('amount', { required: 'Ingresa el importe.', min: 0.01 })}
      />

      {payment.category === 'RENT' ? (
        <div>
          <Input
            disabled
            id={`edit-payment-${payment.id}-due`}
            label="Vencimiento"
            type="date"
            value={toDateInputValue(payment.dueAt)}
          />
          <p className="mt-1.5 text-xs text-(--text-secondary)">
            Se fija al día de vencimiento definido en el contrato.
          </p>
        </div>
      ) : (
        <Input
          error={errors.dueAt?.message}
          id={`edit-payment-${payment.id}-due`}
          label="Vencimiento"
          type="date"
          {...register('dueAt', { required: 'Selecciona una fecha.' })}
        />
      )}

      <Input
        id={`edit-payment-${payment.id}-description`}
        label="Detalle"
        {...register('description')}
      />
      <Input
        id={`edit-payment-${payment.id}-reference`}
        label="Referencia"
        {...register('reference')}
      />

      <div className="flex flex-wrap justify-end gap-2 sm:col-span-2">
        <Button
          onClick={onCancel}
          size="sm"
          type="button"
          variant="ghost"
        >
          Cerrar
        </Button>
        <Button
          disabled={isSubmitting}
          size="sm"
          type="submit"
        >
          {isSubmitting ? 'Guardando…' : 'Guardar cambios'}
        </Button>
      </div>
    </form>
  )
}
