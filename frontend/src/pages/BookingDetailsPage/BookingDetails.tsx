import type { ReactNode } from 'react';
import type { BookingDto } from '../../api/types';
import { StatusBadge } from '../../components/StatusBadge';
import { formatDateTimeLocal } from '../../utils/dateTime';

const formatOptionalDate = (value: string | null): string => {
  if (!value) {
    return '—';
  }

  return formatDateTimeLocal(value);
};

export type BookingDetailsProps = {
  booking: BookingDto;
  children?: ReactNode;
};

export const BookingDetails = ({ booking, children }: BookingDetailsProps) => {
  return (
    <div className="details-card">
      <div className="details-header">
        <h2>{booking.resourceId}</h2>
        <StatusBadge status={booking.status} />
      </div>

      <dl className="details-grid">
        <div>
          <dt>Cliente</dt>
          <dd>
            <div className="customer-cell">
              <span className="customer-name">{booking.customer.name}</span>
              <span className="customer-email">{booking.customer.email}</span>
            </div>
          </dd>
        </div>

        <div>
          <dt>Inicio</dt>
          <dd>{formatDateTimeLocal(booking.start)}</dd>
        </div>

        <div>
          <dt>Fin</dt>
          <dd>{formatDateTimeLocal(booking.end)}</dd>
        </div>

        <div>
          <dt>Creada</dt>
          <dd>{formatDateTimeLocal(booking.createdAt)}</dd>
        </div>

        <div>
          <dt>Confirmada</dt>
          <dd>{formatOptionalDate(booking.confirmedAt)}</dd>
        </div>

        <div>
          <dt>Cancelada</dt>
          <dd>{formatOptionalDate(booking.cancelledAt)}</dd>
        </div>

        {booking.status === 'Cancelled' && (
          <div>
            <dt>Motivo de cancelación</dt>
            <dd>{booking.cancellationReason || '—'}</dd>
          </div>
        )}
      </dl>

      {children}
    </div>
  );
};
