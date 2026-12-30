import { useState, type ReactNode } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link, useParams } from 'react-router-dom';
import { cancelBooking, confirmBooking, getBookingById } from '../../api/bookingsApi';
import { ApiError, getErrorMessage } from '../../api/errors';
import { ErrorBanner } from '../../components/ErrorBanner';
import { BookingActions } from './BookingActions';
import { BookingDetails } from './BookingDetails';

const BackLink = () => (
  <Link to="/bookings" className="back-link">
    ← Volver a reservas
  </Link>
);

export const BookingDetailsPage = () => {
  const { id } = useParams<{ id: string }>();
  const queryClient = useQueryClient();
  const [actionError, setActionError] = useState<ReactNode>(null);

  const bookingId = id ?? '';

  const { data: booking, isLoading, isError, error, refetch } = useQuery({
    queryKey: ['booking', bookingId],
    queryFn: () => getBookingById(bookingId),
    enabled: bookingId.length > 0,
  });

  const confirmMutation = useMutation({
    mutationFn: () => confirmBooking(bookingId),
    onSuccess: async (updated) => {
      setActionError(null);
      queryClient.setQueryData(['booking', bookingId], updated);
      await queryClient.invalidateQueries({ queryKey: ['bookings'] });
    },
    onError: (mutationError) => {
      if (mutationError instanceof ApiError && mutationError.code === 'booking.overlap' && booking) {
        setActionError(
          <>
            No se puede confirmar: <strong>{booking.resourceId}</strong> ya tiene una reserva confirmada en ese horario.
          </>,
        );

        return;
      }

      setActionError(getErrorMessage(mutationError, 'Error al confirmar la reserva.'));
    },
  });

  const cancelMutation = useMutation({
    mutationFn: (reason?: string) => cancelBooking(bookingId, reason ? { reason } : undefined),
    onSuccess: async (updated) => {
      setActionError(null);
      queryClient.setQueryData(['booking', bookingId], updated);
      await queryClient.invalidateQueries({ queryKey: ['bookings'] });
    },
    onError: (mutationError) => {
      setActionError(getErrorMessage(mutationError, 'Error al cancelar la reserva.'));
    },
  });

  const handleConfirm = () => {
    setActionError(null);
    confirmMutation.mutate();
  };

  const handleCancel = (reason?: string) => {
    setActionError(null);
    cancelMutation.mutate(reason);
  };

  if (bookingId.length === 0) {
    return (
      <section className="page-section">
        <BackLink />
        <h1>Detalle de reserva</h1>
        <ErrorBanner message="ID de reserva no válido." />
      </section>
    );
  }

  if (isLoading) {
    return (
      <section className="page-section">
        <BackLink />
        <h1>Detalle de reserva</h1>
        <p className="table-status">Cargando...</p>
      </section>
    );
  }

  if (isError || !booking) {
    return (
      <section className="page-section">
        <BackLink />
        <h1>Detalle de reserva</h1>
        <ErrorBanner
          message={getErrorMessage(error, 'No se pudo cargar la reserva.')}
          onRetry={() => void refetch()}
        />
      </section>
    );
  }

  return (
    <section className="page-section">
      <BackLink />

      <div className="page-header">
        <h1>Detalle de reserva</h1>
      </div>

      {actionError && <ErrorBanner message={actionError} />}

      <BookingDetails booking={booking}>
        <BookingActions
          key={booking.status}
          status={booking.status}
          isConfirming={confirmMutation.isPending}
          isCancelling={cancelMutation.isPending}
          onConfirm={handleConfirm}
          onCancel={handleCancel}
        />
      </BookingDetails>
    </section>
  );
};
