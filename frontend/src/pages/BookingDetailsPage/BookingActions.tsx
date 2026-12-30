import { useState, type FormEvent } from 'react';
import type { BookingStatus } from '../../api/types';
import { FormField } from '../../components/FormField';

const CANCEL_REASON_MAX_LENGTH = 500;

export type BookingActionsProps = {
  status: BookingStatus;
  isConfirming: boolean;
  isCancelling: boolean;
  onConfirm: () => void;
  onCancel: (reason?: string) => void;
};

export const BookingActions = ({
  status,
  isConfirming,
  isCancelling,
  onConfirm,
  onCancel,
}: BookingActionsProps) => {
  const [showCancelForm, setShowCancelForm] = useState(false);
  const [reason, setReason] = useState('');

  if (status === 'Cancelled') {
    return null;
  }

  const isBusy = isConfirming || isCancelling;

  const handleCancelSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    const trimmed = reason.trim();

    onCancel(trimmed.length > 0 ? trimmed : undefined);
  };

  const handleCloseCancelForm = () => {
    setShowCancelForm(false);
    setReason('');
  };

  if (showCancelForm) {
    return (
      <form className="cancel-form" onSubmit={handleCancelSubmit}>
        <FormField
          label="Motivo de cancelación (opcional)"
          type="text"
          maxLength={CANCEL_REASON_MAX_LENGTH}
          placeholder="Ej. Cambio de agenda"
          errorId="cancel-reason-error"
          value={reason}
          onChange={(event) => setReason(event.target.value)}
          disabled={isBusy}
        />

        <div className="form-actions">
          <button type="button" className="btn btn--secondary" onClick={handleCloseCancelForm} disabled={isBusy}>
            Volver
          </button>
          <button type="submit" className="btn btn--danger" disabled={isBusy}>
            {isCancelling ? 'Cancelando...' : 'Confirmar cancelación'}
          </button>
        </div>
      </form>
    );
  }

  return (
    <div className="actions-panel">
      {status === 'Pending' && (
        <button type="button" className="btn btn--primary" onClick={onConfirm} disabled={isBusy}>
          {isConfirming ? 'Confirmando...' : 'Confirmar reserva'}
        </button>
      )}

      <button type="button" className="btn btn--danger" onClick={() => setShowCancelForm(true)} disabled={isBusy}>
        Cancelar reserva
      </button>
    </div>
  );
};
