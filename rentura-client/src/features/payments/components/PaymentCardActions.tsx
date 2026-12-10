import { useState } from 'react'
import { Button, type ButtonVariant } from '../../../shared/components/ui/Button'
import type { PaymentView } from '../types'

export interface PaymentCardActionsProps {
  paymentId: string
  feedback: string
  onEdit: () => void
  onMarkPaid: (id: string, reference?: string) => Promise<PaymentView | null>
  onCancel: (id: string) => Promise<PaymentView | null>
  onFeedback: (message: string) => void
}

interface InlineConfirmActionProps {
  isConfirming: boolean
  groupLabel: string
  prompt: string
  triggerLabel: string
  triggerVariant?: ButtonVariant
  confirmLabel: string
  confirmVariant?: ButtonVariant
  onStart: () => void
  onConfirm: () => Promise<void>
  onAbort: () => void
}

function InlineConfirmAction({
  isConfirming,
  groupLabel,
  prompt,
  triggerLabel,
  triggerVariant = 'primary',
  confirmLabel,
  confirmVariant = 'primary',
  onStart,
  onConfirm,
  onAbort,
}: InlineConfirmActionProps) {
  if (!isConfirming) {
    return (
      <Button
        onClick={onStart}
        size="sm"
        type="button"
        variant={triggerVariant}
      >
        {triggerLabel}
      </Button>
    )
  }

  return (
    <div
      aria-label={groupLabel}
      className="flex flex-wrap items-center gap-2"
      role="group"
    >
      <span className="text-xs text-(--text-secondary)">{prompt}</span>
      <Button
        onClick={onConfirm}
        size="sm"
        type="button"
        variant={confirmVariant}
      >
        {confirmLabel}
      </Button>
      <Button
        onClick={onAbort}
        size="sm"
        type="button"
        variant="ghost"
      >
        Volver
      </Button>
    </div>
  )
}

export function PaymentCardActions({
  paymentId,
  feedback,
  onEdit,
  onMarkPaid,
  onCancel,
  onFeedback,
}: PaymentCardActionsProps) {
  const [confirmAction, setConfirmAction] = useState<'paid' | 'cancel' | null>(null)

  return (
    <footer className="mt-4 flex flex-wrap items-center gap-2 border-t border-(--border) pt-4">
      <InlineConfirmAction
        confirmLabel="Confirmar recepción"
        groupLabel="Confirmar recepción del pago"
        isConfirming={confirmAction === 'paid'}
        onAbort={() => setConfirmAction(null)}
        onConfirm={async () => {
          const paid = await onMarkPaid(paymentId)
          if (paid) {
            onFeedback('Pago marcado como recibido.')
            setConfirmAction(null)
          }
        }}
        onStart={() => setConfirmAction('paid')}
        prompt="¿Confirmas que recibiste este pago?"
        triggerLabel="Marcar recibido"
      />

      <Button
        onClick={onEdit}
        size="sm"
        type="button"
        variant="secondary"
      >
        Editar cargo
      </Button>

      <InlineConfirmAction
        confirmLabel="Sí, cancelar"
        confirmVariant="danger"
        groupLabel="Cancelar cargo pendiente"
        isConfirming={confirmAction === 'cancel'}
        onAbort={() => setConfirmAction(null)}
        onConfirm={async () => {
          const cancelled = await onCancel(paymentId)
          if (cancelled) {
            onFeedback('Cargo cancelado.')
            setConfirmAction(null)
          }
        }}
        onStart={() => setConfirmAction('cancel')}
        prompt="¿Cancelar este cargo pendiente?"
        triggerLabel="Cancelar cargo"
        triggerVariant="ghost"
      />

      {feedback && (
        <p
          className="self-center text-xs font-medium text-(--brand-green)"
          role="status"
        >
          {feedback}
        </p>
      )}
    </footer>
  )
}
