import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { BrowserRouter, NavLink, Navigate, Route, Routes } from 'react-router-dom';
import { BookingDetailsPage } from './pages/BookingDetailsPage/BookingDetailsPage';
import { BookingsListPage } from './pages/BookingsListPage/BookingsListPage';
import { CreateBookingPage } from './pages/CreateBookingPage/CreateBookingPage';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: 1,
      refetchOnWindowFocus: false,
    },
  },
});

export const AppRoutes = () => {
  return (
    <div className="app-shell">
      <header className="app-header">
        <span className="app-brand">Booking MVP</span>
        <nav className="app-nav" aria-label="Navegación principal">
          <NavLink to="/bookings" end>Reservas</NavLink>
          <NavLink to="/bookings/new">Nueva reserva</NavLink>
        </nav>
      </header>

      <main className="app-main">
        <Routes>
          <Route path="/" element={<Navigate to="/bookings" replace />} />
          <Route path="/bookings" element={<BookingsListPage />} />
          <Route path="/bookings/new" element={<CreateBookingPage />} />
          <Route path="/bookings/:id" element={<BookingDetailsPage />} />
        </Routes>
      </main>
    </div>
  );
}

const App = () => {
  return (
    <QueryClientProvider client={queryClient}>
      <BrowserRouter>
        <AppRoutes />
      </BrowserRouter>
    </QueryClientProvider>
  );
};

export default App;
