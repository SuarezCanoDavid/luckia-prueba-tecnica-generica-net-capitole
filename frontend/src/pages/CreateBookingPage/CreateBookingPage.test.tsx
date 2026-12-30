import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { createBooking } from '../../api/bookingsApi';
import { ApiError } from '../../api/errors';
import type { BookingDto } from '../../api/types';
import { CreateBookingPage } from './CreateBookingPage';

vi.mock('../../api/bookingsApi', () => ({
  createBooking: vi.fn(),
}));

const mockedCreateBooking = vi.mocked(createBooking);

const BookingsListProbe = () => {
  return <div>Bookings list page</div>;
};

const toDateTimeLocalValue = (date: Date): string => {
  const pad = (value: number) => String(value).padStart(2, '0');

  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
};

const getFutureRange = () => {
  const start = new Date(Date.now() + 2 * 60 * 60 * 1000);
  const end = new Date(start.getTime() + 60 * 60 * 1000);

  return {
    start: toDateTimeLocalValue(start),
    end: toDateTimeLocalValue(end),
  };
};

const renderPage = () => {
  const queryClient = new QueryClient({
    defaultOptions: {
      mutations: {
        retry: false,
      },
    },
  });

  return render(
    <QueryClientProvider client={queryClient}>
      <MemoryRouter initialEntries={['/bookings/new']}>
        <Routes>
          <Route path="/bookings/new" element={<CreateBookingPage />} />
          <Route path="/bookings" element={<BookingsListProbe />} />
        </Routes>
      </MemoryRouter>
    </QueryClientProvider>,
  );
};

describe('CreateBookingPage', () => {
  beforeEach(() => {
    mockedCreateBooking.mockReset();
  });

  it('shows client-side validation errors for empty fields without calling the API', async () => {
    const user = userEvent.setup();

    renderPage();

    await user.click(screen.getByRole('button', { name: 'Crear reserva' }));

    expect(await screen.findByText('El recurso es obligatorio.')).toBeInTheDocument();
    expect(screen.getByText('El nombre del cliente es obligatorio.')).toBeInTheDocument();
    expect(screen.getByText('El email es obligatorio.')).toBeInTheDocument();
    expect(screen.getByText('La fecha de inicio es obligatoria.')).toBeInTheDocument();
    expect(screen.getByText('La fecha de fin es obligatoria.')).toBeInTheDocument();
    expect(mockedCreateBooking).not.toHaveBeenCalled();
  });

  it('shows client-side validation error for invalid email', async () => {
    const user = userEvent.setup();
    const { start, end } = getFutureRange();

    renderPage();

    await user.type(screen.getByLabelText('Recurso'), 'Room-A');
    await user.type(screen.getByLabelText('Nombre del cliente'), 'Ana García');
    await user.type(screen.getByLabelText('Email del cliente'), 'not-an-email');
    await user.type(screen.getByLabelText('Inicio'), start);
    await user.type(screen.getByLabelText('Fin'), end);
    await user.click(screen.getByRole('button', { name: 'Crear reserva' }));

    expect(await screen.findByText('Introduce un email válido.')).toBeInTheDocument();
    expect(mockedCreateBooking).not.toHaveBeenCalled();
  });

  it('shows client-side validation errors when start is in the past and end is before start', async () => {
    const user = userEvent.setup();
    const pastStart = toDateTimeLocalValue(new Date(Date.now() - 2 * 60 * 60 * 1000));
    const earlierEnd = toDateTimeLocalValue(new Date(Date.now() - 3 * 60 * 60 * 1000));

    renderPage();

    await user.type(screen.getByLabelText('Recurso'), 'Room-A');
    await user.type(screen.getByLabelText('Nombre del cliente'), 'Ana García');
    await user.type(screen.getByLabelText('Email del cliente'), 'ana@example.com');
    await user.type(screen.getByLabelText('Inicio'), pastStart);
    await user.type(screen.getByLabelText('Fin'), earlierEnd);
    await user.click(screen.getByRole('button', { name: 'Crear reserva' }));

    expect(await screen.findByText('La fecha de inicio debe estar en el futuro.')).toBeInTheDocument();
    expect(screen.getByText('La fecha de fin debe ser posterior a la fecha de inicio.')).toBeInTheDocument();
    expect(mockedCreateBooking).not.toHaveBeenCalled();
  });

  it('creates a booking and navigates to the bookings list', async () => {
    const user = userEvent.setup();
    const { start, end } = getFutureRange();
    const created: BookingDto = {
      id: 'booking-new-1',
      resourceId: 'Room-A',
      customer: { name: 'Ana García', email: 'ana@example.com' },
      start: new Date(start).toISOString(),
      end: new Date(end).toISOString(),
      status: 'Pending',
      createdAt: new Date().toISOString(),
      confirmedAt: null,
      cancelledAt: null,
      cancellationReason: null,
    };

    mockedCreateBooking.mockResolvedValue(created);

    renderPage();

    await user.type(screen.getByLabelText('Recurso'), 'Room-A');
    await user.type(screen.getByLabelText('Nombre del cliente'), 'Ana García');
    await user.type(screen.getByLabelText('Email del cliente'), 'ana@example.com');
    await user.type(screen.getByLabelText('Inicio'), start);
    await user.type(screen.getByLabelText('Fin'), end);
    await user.click(screen.getByRole('button', { name: 'Crear reserva' }));

    await waitFor(() => {
      expect(mockedCreateBooking).toHaveBeenCalledWith({
        resourceId: 'Room-A',
        customer: { name: 'Ana García', email: 'ana@example.com' },
        start: new Date(start).toISOString(),
        end: new Date(end).toISOString(),
      });
    });

    expect(await screen.findByText('Bookings list page')).toBeInTheDocument();
  });

  it('maps server validation fieldErrors onto the corresponding inputs', async () => {
    const user = userEvent.setup();
    const { start, end } = getFutureRange();

    mockedCreateBooking.mockRejectedValue(
      new ApiError(400, {
        code: 'booking.validation_error',
        errors: {
          'customer.email': ['Server says email is invalid.'],
          start: ['Server says start must be in the future.'],
        },
      }),
    );

    renderPage();

    await user.type(screen.getByLabelText('Recurso'), 'Room-A');
    await user.type(screen.getByLabelText('Nombre del cliente'), 'Ana García');
    await user.type(screen.getByLabelText('Email del cliente'), 'ana@example.com');
    await user.type(screen.getByLabelText('Inicio'), start);
    await user.type(screen.getByLabelText('Fin'), end);
    await user.click(screen.getByRole('button', { name: 'Crear reserva' }));

    expect(await screen.findByText('Server says email is invalid.')).toBeInTheDocument();
    expect(screen.getByText('Server says start must be in the future.')).toBeInTheDocument();
  });

  it('shows ErrorBanner for non-field server errors', async () => {
    const user = userEvent.setup();
    const { start, end } = getFutureRange();

    mockedCreateBooking.mockRejectedValue(
      new ApiError(400, { code: 'booking.start_in_past' }),
    );

    renderPage();

    await user.type(screen.getByLabelText('Recurso'), 'Room-A');
    await user.type(screen.getByLabelText('Nombre del cliente'), 'Ana García');
    await user.type(screen.getByLabelText('Email del cliente'), 'ana@example.com');
    await user.type(screen.getByLabelText('Inicio'), start);
    await user.type(screen.getByLabelText('Fin'), end);
    await user.click(screen.getByRole('button', { name: 'Crear reserva' }));

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'La fecha de inicio debe estar en el futuro.',
    );
  });
});
