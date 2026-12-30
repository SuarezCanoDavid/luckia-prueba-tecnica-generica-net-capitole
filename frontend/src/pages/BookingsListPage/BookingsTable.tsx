import type { BookingDto } from '../../api/types';
import { GenericTable } from '../../components/GenericTable';
import { StatusBadge } from '../../components/StatusBadge';
import { formatDateTimeLocal } from '../../utils/dateTime';

export type BookingsTableProps = {
  items: BookingDto[];
  loading: boolean;
  onRowClick: (booking: BookingDto) => void;
};

export const BookingsTable = ({ items, loading, onRowClick }: BookingsTableProps) => {
  return (
    <GenericTable<BookingDto>
      items={items}
      loading={loading}
      emptyText="No se encontraron reservas."
      getRowKey={(booking) => booking.id}
      onRowClick={onRowClick}
      header={
        <tr>
          <th>Recurso</th>
          <th>Cliente</th>
          <th>Inicio</th>
          <th>Fin</th>
          <th>Estado</th>
        </tr>
      }
      renderRow={(booking) => (
        <>
          <td>{booking.resourceId}</td>
          <td>
            <div className="customer-cell">
              <span className="customer-name">{booking.customer.name}</span>
              <span className="customer-email">{booking.customer.email}</span>
            </div>
          </td>
          <td>{formatDateTimeLocal(booking.start)}</td>
          <td>{formatDateTimeLocal(booking.end)}</td>
          <td>
            <StatusBadge status={booking.status} />
          </td>
        </>
      )}
    />
  );
};
