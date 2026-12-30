import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { Link, useNavigate } from 'react-router-dom';
import { getBookings } from '../../api/bookingsApi';
import { getErrorMessage } from '../../api/errors';
import { ErrorBanner } from '../../components/ErrorBanner';
import { Pagination } from '../../components/Pagination';
import { BookingsFiltersForm } from './BookingsFiltersForm';
import { BookingsTable } from './BookingsTable';
import { BookingsToolbar } from './BookingsToolbar';
import { useBookingsListParams } from './useBookingsListParams';

export const BookingsListPage = () => {
  const navigate = useNavigate();
  const {
    resourceIdParam,
    fromParam,
    toParam,
    page,
    pageSize,
    sort,
    hasFilters,
    queryParams,
    applyFilters,
    clearFilters,
    changeSort,
    changePageSize,
    changePage,
  } = useBookingsListParams();

  const { data, isLoading, isError, error, refetch } = useQuery({
    queryKey: ['bookings', queryParams],
    queryFn: () => getBookings(queryParams),
    placeholderData: keepPreviousData,
  });

  const items = data?.items ?? [];
  const totalCount = data?.totalCount ?? 0;

  return (
    <section className="page-section">
      <div className="page-header">
        <h1>Reservas</h1>
        <Link to="/bookings/new" className="btn btn--primary">
          Nueva reserva
        </Link>
      </div>

      <BookingsFiltersForm
        key={`${resourceIdParam}|${fromParam}|${toParam}`}
        initialResourceId={resourceIdParam}
        initialFrom={fromParam}
        initialTo={toParam}
        hasActiveFilters={hasFilters}
        onApply={applyFilters}
        onClear={clearFilters}
      />

      <BookingsToolbar totalCount={totalCount} sort={sort} onSortChange={changeSort} />

      {isError && (
        <ErrorBanner message={getErrorMessage(error, 'Error al cargar las reservas.')} onRetry={() => void refetch()} />
      )}

      <BookingsTable
        items={items}
        loading={isLoading}
        onRowClick={(booking) => navigate(`/bookings/${booking.id}`)}
      />

      <Pagination
        page={page}
        pageSize={pageSize}
        totalCount={totalCount}
        onPageChange={changePage}
        onPageSizeChange={changePageSize}
      />
    </section>
  );
};
