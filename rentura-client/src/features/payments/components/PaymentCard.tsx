import { useState } from 'react'
import { ReceiptText } from 'lucide-react'
import { Badge } from '../../../shared/components/ui/Badge'
import { Card } from '../../../shared/components/ui/Card'
import { formatCurrency } from '../../../shared/i18n/locale'
import { formatPaymentDueDate } from '../domain/paymentFormatting'
import { getPaymentCategoryTitle, getPaymentStatusMeta } from '../domain/paymentMetadata'
import type { PaymentView, UpdatePaymentInput } from '../types'
import { PaymentCardActions } from './PaymentCardActions'
import { PaymentEditForm } from './PaymentEditForm'

export interface PaymentCardProps {
  payment: PaymentView
  isOwner: boolean
  locale: string
  onMarkPaid: (id: string, reference?: string) => Promise<PaymentView | null>
  onCancel: (id: string) => Promise<PaymentView | null>
  onUpdate: (id: string, input: UpdatePaymentInput) => Promise<PaymentView | null>
}

export function PaymentCard({
  payment,
  isOwner,
  locale,
  onMarkPaid,
  onCancel,
  onUpdate,
}: PaymentCardProps) {
  const [editing, setEditing] = useState(false)
  const [feedback, setFeedback] = useState('')
  const categoryName = getPaymentCategoryTitle(payment)
  const statusMeta = getPaymentStatusMeta(payment)
  const dueDate = formatPaymentDueDate(payment.dueAt, locale)

  return (
    <Card className="border-0 border-t border-(--border) bg-transparent p-5 sm:p-6">
      <header className="flex flex-col justify-between gap-3 sm:flex-row sm:items-start">
        <div className="flex gap-3">
          <span className="grid size-10 shrink-0 place-items-center bg-(--muted) text-(--brand-green)">
            <ReceiptText
              aria-hidden="true"
              size={18}
              strokeWidth={1.8}
            />
          </span>
          <div>
            <div className="flex flex-wrap items-center gap-2">
              <h4 className=" text-lg  text-(--brand-ink)">{categoryName}</h4>
              <Badge
                size="sm"
                variant={statusMeta.variant}
              >
                {statusMeta.label}
              </Badge>
            </div>
            <p className="mt-1 text-sm text-(--text-secondary)">
              {payment.propertyName} · Unidad {payment.unitNumber} · {payment.periodLabel}
            </p>
            {isOwner && (
              <p className="mt-1 text-xs text-(--text-tertiary)">{payment.tenant.name}</p>
            )}
            {payment.description && (
              <p className="mt-2 text-sm leading-relaxed text-(--text-secondary)">
                {payment.description}
              </p>
            )}
          </div>
        </div>
        <div className="sm:text-right">
          <p className=" text-2xl leading-none  text-(--brand-ink)">
            {formatCurrency(payment.amount, locale)}
          </p>
          <p
            className={`mt-1 text-xs font-medium ${
              payment.isOverdue ? 'text-(--accent-rose)' : 'text-(--text-secondary)'
            }`}
          >
            Vence {dueDate}
          </p>
        </div>
      </header>

      {editing && (
        <PaymentEditForm
          onCancel={() => setEditing(false)}
          onSave={async (input) => {
            const saved = await onUpdate(payment.id, input)
            if (saved) {
              setEditing(false)
              setFeedback('Cargo actualizado.')
            }
          }}
          payment={payment}
        />
      )}

      {isOwner && payment.status === 'PENDING' && !editing && (
        <PaymentCardActions
          feedback={feedback}
          onCancel={onCancel}
          onEdit={() => setEditing(true)}
          onFeedback={setFeedback}
          onMarkPaid={onMarkPaid}
          paymentId={payment.id}
        />
      )}

      {!isOwner && payment.reference && (
        <p className="mt-3 text-xs text-(--text-secondary)">Referencia: {payment.reference}</p>
      )}
    </Card>
  )
}
