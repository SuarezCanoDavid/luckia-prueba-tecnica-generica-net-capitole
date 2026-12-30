import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { describe, expect, it, vi } from 'vitest';
import { AppRoutes } from './App';

vi.mock('./api/bookingsApi', () => ({
  getBookings: vi.fn().mockResolvedValue({
    items: [],
    page: 1,
    pageSize: 10,
    totalCount: 0,
  }),
}));

describe('AppRoutes', () => {
  it('redirects root path to bookings list', async () => {
    const queryClient = new QueryClient({
      defaultOptions: {
        queries: { retry: false },
      },
    });

    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter initialEntries={['/']}>
          <AppRoutes />
        </MemoryRouter>
      </QueryClientProvider>,
    );

    expect(await screen.findByRole('heading', { name: 'Reservas' })).toBeInTheDocument();
  });
});
