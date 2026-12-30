import type { BookingStatus } from '../api/types';

const STATUS_LABELS: Record<BookingStatus, string> = {
  Pending: 'Pendiente',
  Confirmed: 'Confirmada',
  Cancelled: 'Cancelada',
};

const STATUS_CLASSES: Record<BookingStatus, string> = {
  Pending: 'status-badge--pending',
  Confirmed: 'status-badge--confirmed',
  Cancelled: 'status-badge--cancelled',
};

export type StatusBadgeProps = {
  status: BookingStatus;
};

export const StatusBadge = ({ status }: StatusBadgeProps) => {
  return (
    <span className={`status-badge ${STATUS_CLASSES[status]}`}>
      {STATUS_LABELS[status]}
    </span>
  );
};
