import { useState } from 'react'
import { CircleDollarSign } from 'lucide-react'
import { useForm, useWatch } from 'react-hook-form'
import { Button } from '../../../shared/components/ui/Button'
import { Card, CardBody, CardHeader } from '../../../shared/components/ui/Card'
import { Input } from '../../../shared/components/ui/Input'
import { Notice } from '../../../shared/components/ui/Notice'
import { FormSelect } from '../../../shared/components/ui/Select'
import type { LeaseAgreement } from '../../contracts/hooks/useLeaseAgreements'
import { buildPeriodOptions } from '../domain/paymentFormatting'
import { categoryLabels, providerLabels } from '../domain/paymentMetadata'
import {
  buildCreatePaymentPayload,
  type CreatePaymentFormValues,
  getCreatePaymentDefaultValues,
} from '../domain/paymentPayloads'
import type { CreatePaymentInput, PaymentView } from '../types'

export interface PaymentCreateFormProps {
  activeLeases: LeaseAgreement[]
  locale: string
  onCreate: (input: CreatePaymentInput) => Promise<PaymentView | null>
}

export function PaymentCreateForm({ activeLeases, locale, onCreate }: PaymentCreateFormProps) {
  const [success, setSuccess] = useState('')
  const {
    register,
    handleSubmit,
    control,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<CreatePaymentFormValues>({
    defaultValues: getCreatePaymentDefaultValues(),
  })
  const category = useWatch({ control, name: 'category' })
  const selectedLeaseId = useWatch({ control, name: 'leaseId' })

  const selectedLease = activeLeases.find((lease) => lease.id === selectedLeaseId)
  const submit = async (values: CreatePaymentFormValues) => {
    setSuccess('')
    const result = await onCreate(buildCreatePaymentPayload(values))
    if (result) {
      reset(getCreatePaymentDefaultValues())
      setSuccess('Cargo registrado correctamente.')
    }
  }

  return (
    <Card
      aria-label="Registrar un cargo"
      className="scroll-mt-20"
      id="registrar-cargo"
    >
      <CardHeader>
        <div className="flex items-center gap-3">
          <span className="grid size-10 place-items-center bg-(--muted) text-(--brand-green)">
            <CircleDollarSign
              aria-hidden="true"
              size={19}
              strokeWidth={1.8}
            />
          </span>
          <div>
            <h3 className=" text-xl  text-(--brand-ink)">Registrar un cargo</h3>
            <p className="mt-0.5 text-sm text-(--text-secondary)">
              Los cargos de alquiler vencen el día de vencimiento definido en el contrato.
            </p>
          </div>
        </div>
      </CardHeader>
      <CardBody className="space-y-4">
        {success && <Notice kind="success">{success}</Notice>}

        {activeLeases.length ? (
          <form
            className="grid gap-4 md:grid-cols-2 xl:grid-cols-3"
            onSubmit={handleSubmit(submit)}
          >
            <FormSelect
              control={control}
              error={errors.leaseId?.message}
              id="payment-lease"
              label="Contrato"
              name="leaseId"
              rules={{ required: 'Selecciona un contrato vigente.' }}
            >
              <option value="">Selecciona un contrato</option>
              {activeLeases.map((lease) => (
                <option
                  key={lease.id}
                  value={lease.id}
                >
                  {lease.unit.propertyName} · Unidad {lease.unit.number} · {lease.tenant.name}
                </option>
              ))}
            </FormSelect>

            <FormSelect
              control={control}
              id="payment-category"
              label="Tipo de cargo"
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

            <FormSelect
              control={control}
              error={errors.periodLabel?.message}
              id="payment-period"
              label="Período"
              name="periodLabel"
              rules={{ required: 'Selecciona el período.' }}
            >
              {buildPeriodOptions(locale).map((period) => (
                <option
                  key={period.value}
                  value={period.value}
                >
                  {period.label}
                </option>
              ))}
            </FormSelect>

            {category === 'UTILITY' && (
              <FormSelect
                control={control}
                error={errors.provider?.message}
                id="payment-provider"
                label="Servicio"
                name="provider"
                rules={{ required: 'Selecciona el servicio.' }}
              >
                <option value="">Selecciona un servicio</option>
                {Object.entries(providerLabels).map(([value, label]) => (
                  <option
                    key={value}
                    value={value}
                  >
                    {label}
                  </option>
                ))}
              </FormSelect>
            )}

            {category !== 'RENT' && (
              <Input
                error={errors.dueAt?.message}
                id="payment-due-at"
                label="Fecha de vencimiento"
                type="date"
                {...register('dueAt', { required: 'Selecciona la fecha de vencimiento.' })}
              />
            )}

            <Input
              error={errors.amount?.message}
              id="payment-amount"
              label={`Importe (${selectedLease?.currency ?? 'ARS'})`}
              min="0.01"
              placeholder={selectedLease ? String(selectedLease.monthlyRent) : '0'}
              step="0.01"
              type="number"
              {...register('amount', {
                validate: (value) =>
                  category === 'RENT' && !value
                    ? true
                    : Number(value) > 0 || 'Ingresa un importe mayor a cero.',
              })}
            />

            <Input
              id="payment-description"
              label={category === 'UTILITY' ? 'Detalle (opcional)' : 'Descripción (opcional)'}
              placeholder="Nota para el cargo"
              {...register('description')}
            />

            <div className="flex items-end justify-end md:col-span-2 xl:col-span-3">
              <Button
                disabled={isSubmitting}
                type="submit"
              >
                {isSubmitting ? 'Guardando…' : 'Registrar cargo'}
              </Button>
            </div>
          </form>
        ) : (
          <p className="bg-(--muted) p-4 text-sm text-(--text-secondary)">
            Necesitas un contrato vigente antes de registrar cargos.
          </p>
        )}
      </CardBody>
    </Card>
  )
}
