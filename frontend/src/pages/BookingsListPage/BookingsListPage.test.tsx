import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes, useLocation, useParams } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { getBookings } from '../../api/bookingsApi';
import { ApiError } from '../../api/errors';
import type { BookingDto, PagedResult } from '../../api/types';
import { BookingsListPage } from './BookingsListPage';

vi.mock('../../api/bookingsApi', () => ({
  getBookings: vi.fn(),
}));

const mockedGetBookings = vi.mocked(getBookings);

const SAMPLE_BOOKINGS: BookingDto[] = [
  {
    id: 'booking-1',
    resourceId: 'Room-A',
    customer: { name: 'Ana García', email: 'ana@example.com' },
    start: '2026-12-31T10:00:00Z',
    end: '2026-12-31T11:00:00Z',
    status: 'Confirmed',
    createdAt: '2026-12-30T09:00:00Z',
    confirmedAt: '2026-12-30T09:05:00Z',
    cancelledAt: null,
    cancellationReason: null,
  },
];

const SAMPLE_PAGE: PagedResult<BookingDto> = {
  items: SAMPLE_BOOKINGS,
  page: 1,
  pageSize: 10,
  totalCount: 1,
};

const LocationProbe = () => {
  const location = useLocation();

  return <div data-testid="location-search">{location.search}</div>;
};

const DetailsProbe = () => {
  const { id } = useParams<{ id: string }>();

  return <div>Detail page: {id}</div>;
};

const renderPage = (initialEntry = '/bookings') => {
  const queryClient = new QueryClient({
    defaultOptions: {
      queries: {
        retry: false,
      },
    },
  });

  return render(
    <QueryClientProvider client={queryClient}>
      <MemoryRouter initialEntries={[initialEntry]}>
        <Routes>
          <Route
            path="/bookings"
            element={
              <>
                <BookingsListPage />
                <LocationProbe />
              </>
            }
          />
          <Route path="/bookings/:id" element={<DetailsProbe />} />
        </Routes>
      </MemoryRouter>
    </QueryClientProvider>,
  );
};

describe('BookingsListPage', () => {
  beforeEach(() => {
    mockedGetBookings.mockReset();
  });

  it('reads initial filters, page, and sort from URL and calls getBookings', async () => {
    mockedGetBookings.mockResolvedValue(SAMPLE_PAGE);

    renderPage('/bookings?resourceId=Room-A&from=2026-12-31T08:00&to=2026-12-31T18:00&page=2&sort=-start');

    await waitFor(() => {
      expect(mockedGetBookings).toHaveBeenCalledWith(
        expect.objectContaining({
          resourceId: 'Room-A',
          from: new Date('2026-12-31T08:00').toISOString(),
          to: new Date('2026-12-31T18:00').toISOString(),
          page: 2,
          pageSize: 10,
          sort: '-start',
        }),
      );
    });

    expect(await screen.findByText('Room-A')).toBeInTheDocument();
    expect(screen.getByText('Ana García')).toBeInTheDocument();
    expect(screen.getByText('Confirmada')).toBeInTheDocument();
  });

  it('updates URL query params and refetches when applying a filter', async () => {
    const user = userEvent.setup();

    mockedGetBookings.mockResolvedValue(SAMPLE_PAGE);

    renderPage('/bookings');

    await screen.findByText('Room-A');

    await user.type(screen.getByLabelText('Recurso'), 'Room-B');
    await user.click(screen.getByRole('button', { name: 'Aplicar filtros' }));

    await waitFor(() => {
      expect(screen.getByTestId('location-search')).toHaveTextContent('resourceId=Room-B');
    });

    await waitFor(() => {
      expect(mockedGetBookings).toHaveBeenLastCalledWith(
        expect.objectContaining({
          resourceId: 'Room-B',
          page: 1,
          pageSize: 10,
          sort: 'start',
        }),
      );
    });
  });

  it('navigates to booking detail when clicking a row', async () => {
    const user = userEvent.setup();

    mockedGetBookings.mockResolvedValue(SAMPLE_PAGE);

    renderPage('/bookings');

    await user.click(await screen.findByText('Ana García'));

    expect(await screen.findByText('Detail page: booking-1')).toBeInTheDocument();
  });

  it('shows an error banner when getBookings fails', async () => {
    mockedGetBookings.mockRejectedValue(
      new ApiError(400, { code: 'booking.invalid_date_range' }),
    );

    renderPage('/bookings');

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'La fecha de inicio debe ser anterior a la fecha de fin.',
    );
  });
});
