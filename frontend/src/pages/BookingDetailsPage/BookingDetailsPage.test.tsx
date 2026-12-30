import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { cancelBooking, confirmBooking, getBookingById } from '../../api/bookingsApi';
import { ApiError } from '../../api/errors';
import type { BookingDto } from '../../api/types';
import { BookingDetailsPage } from './BookingDetailsPage';

vi.mock('../../api/bookingsApi', () => ({
  getBookingById: vi.fn(),
  confirmBooking: vi.fn(),
  cancelBooking: vi.fn(),
}));

const mockedGetBookingById = vi.mocked(getBookingById);
const mockedConfirmBooking = vi.mocked(confirmBooking);
const mockedCancelBooking = vi.mocked(cancelBooking);

const PENDING_BOOKING: BookingDto = {
  id: 'booking-1',
  resourceId: 'Room-A',
  customer: { name: 'Ana García', email: 'ana@example.com' },
  start: '2026-12-31T10:00:00Z',
  end: '2026-12-31T11:00:00Z',
  status: 'Pending',
  createdAt: '2026-12-30T09:00:00Z',
  confirmedAt: null,
  cancelledAt: null,
  cancellationReason: null,
};

const CONFIRMED_BOOKING: BookingDto = {
  ...PENDING_BOOKING,
  status: 'Confirmed',
  confirmedAt: '2026-12-30T09:10:00Z',
};

const CANCELLED_BOOKING: BookingDto = {
  ...PENDING_BOOKING,
  status: 'Cancelled',
  cancelledAt: '2026-12-30T09:20:00Z',
  cancellationReason: 'Cambio de agenda',
};

const renderPage = (initialEntry = '/bookings/booking-1') => {
  const queryClient = new QueryClient({
    defaultOptions: {
      queries: { retry: false },
      mutations: { retry: false },
    },
  });

  return render(
    <QueryClientProvider client={queryClient}>
      <MemoryRouter initialEntries={[initialEntry]}>
        <Routes>
          <Route path="/bookings/:id" element={<BookingDetailsPage />} />
        </Routes>
      </MemoryRouter>
    </QueryClientProvider>,
  );
};

describe('BookingDetailsPage', () => {
  beforeEach(() => {
    mockedGetBookingById.mockReset();
    mockedConfirmBooking.mockReset();
    mockedCancelBooking.mockReset();
  });

  it('renders booking details and shows Confirm and Cancel actions for Pending', async () => {
    mockedGetBookingById.mockResolvedValue(PENDING_BOOKING);

    renderPage();

    expect(await screen.findByRole('heading', { name: 'Room-A' })).toBeInTheDocument();
    expect(screen.getByText('Ana García')).toBeInTheDocument();
    expect(screen.getByText('ana@example.com')).toBeInTheDocument();
    expect(screen.getByText('Pendiente')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Confirmar reserva' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Cancelar reserva' })).toBeInTheDocument();
  });

  it('shows only Cancel action for Confirmed booking', async () => {
    mockedGetBookingById.mockResolvedValue(CONFIRMED_BOOKING);

    renderPage();

    expect(await screen.findByText('Confirmada', { selector: 'span.status-badge' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Confirmar reserva' })).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Cancelar reserva' })).toBeInTheDocument();
  });

  it('hides actions and shows cancellation reason for Cancelled booking', async () => {
    mockedGetBookingById.mockResolvedValue(CANCELLED_BOOKING);

    renderPage();

    expect(await screen.findByText('Cancelada', { selector: 'span.status-badge' })).toBeInTheDocument();
    expect(screen.getByText('Cambio de agenda')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Confirmar reserva' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Cancelar reserva' })).not.toBeInTheDocument();
  });

  it('confirms a Pending booking and updates displayed status', async () => {
    const user = userEvent.setup();

    mockedGetBookingById.mockResolvedValue(PENDING_BOOKING);
    mockedConfirmBooking.mockResolvedValue(CONFIRMED_BOOKING);

    renderPage();

    await user.click(await screen.findByRole('button', { name: 'Confirmar reserva' }));

    await waitFor(() => {
      expect(mockedConfirmBooking).toHaveBeenCalledWith('booking-1');
    });

    expect(await screen.findByText('Confirmada', { selector: 'span.status-badge' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Confirmar reserva' })).not.toBeInTheDocument();
  });

  it('shows overlap error and keeps Pending status when confirm fails with 409', async () => {
    const user = userEvent.setup();

    mockedGetBookingById.mockResolvedValue(PENDING_BOOKING);
    mockedConfirmBooking.mockRejectedValue(
      new ApiError(409, { code: 'booking.overlap' }),
    );

    renderPage();

    await user.click(await screen.findByRole('button', { name: 'Confirmar reserva' }));

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'No se puede confirmar: Room-A ya tiene una reserva confirmada en ese horario.',
    );
    expect(screen.getByText('Pendiente')).toBeInTheDocument();
  });

  it('cancels a booking with an optional reason and updates displayed status', async () => {
    const user = userEvent.setup();

    mockedGetBookingById.mockResolvedValue(CONFIRMED_BOOKING);
    mockedCancelBooking.mockResolvedValue(CANCELLED_BOOKING);

    renderPage();

    await user.click(await screen.findByRole('button', { name: 'Cancelar reserva' }));
    await user.type(screen.getByLabelText('Motivo de cancelación (opcional)'), 'Cambio de agenda');
    await user.click(screen.getByRole('button', { name: 'Confirmar cancelación' }));

    await waitFor(() => {
      expect(mockedCancelBooking).toHaveBeenCalledWith('booking-1', { reason: 'Cambio de agenda' });
    });

    expect(await screen.findByText('Cancelada', { selector: 'span.status-badge' })).toBeInTheDocument();
    expect(screen.getByText('Cambio de agenda')).toBeInTheDocument();
  });

  it('shows error banner when booking is not found', async () => {
    mockedGetBookingById.mockRejectedValue(
      new ApiError(404, { code: 'booking.not_found' }),
    );

    renderPage();

    expect(await screen.findByRole('alert')).toHaveTextContent('Reserva no encontrada.');
  });
});
