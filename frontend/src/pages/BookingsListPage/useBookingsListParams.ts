import { useSearchParams } from 'react-router-dom';
import type { GetBookingsParams } from '../../api/types';
import { toApiDateTimeOffset } from '../../utils/dateTime';
import { parsePositiveInt } from '../../utils/numbers';
import type { BookingsFilters } from './BookingsFiltersForm';

const DEFAULT_PAGE = 1;
const DEFAULT_PAGE_SIZE = 10;
const DEFAULT_SORT = 'start';

export const useBookingsListParams = () => {
  const [searchParams, setSearchParams] = useSearchParams();

  const resourceIdParam = searchParams.get('resourceId') ?? '';
  const fromParam = searchParams.get('from') ?? '';
  const toParam = searchParams.get('to') ?? '';
  const page = parsePositiveInt(searchParams.get('page'), DEFAULT_PAGE);
  const pageSize = parsePositiveInt(searchParams.get('pageSize'), DEFAULT_PAGE_SIZE);
  const sort = searchParams.get('sort') || DEFAULT_SORT;

  const queryParams: GetBookingsParams = {
    resourceId: resourceIdParam.trim() || undefined,
    from: toApiDateTimeOffset(fromParam),
    to: toApiDateTimeOffset(toParam),
    page,
    pageSize,
    sort,
  };

  const hasFilters = resourceIdParam.length > 0 || fromParam.length > 0 || toParam.length > 0;

  const updateParams = (updates: Record<string, string | undefined>) => {
    const next = new URLSearchParams(searchParams);

    Object.entries(updates).forEach(([key, value]) => {
      if (value && value.length > 0) {
        next.set(key, value);
      } else {
        next.delete(key);
      }
    });

    setSearchParams(next);
  };

  const applyFilters = (filters: BookingsFilters) => {
    updateParams({
      resourceId: filters.resourceId,
      from: filters.from,
      to: filters.to,
      page: String(DEFAULT_PAGE),
    });
  };

  const clearFilters = () => {
    setSearchParams(new URLSearchParams());
  };

  const changeSort = (nextSort: string) => {
    updateParams({
      sort: nextSort === DEFAULT_SORT ? undefined : nextSort,
      page: String(DEFAULT_PAGE),
    });
  };

  const changePageSize = (nextPageSize: number) => {
    updateParams({
      pageSize: nextPageSize === DEFAULT_PAGE_SIZE ? undefined : String(nextPageSize),
      page: String(DEFAULT_PAGE),
    });
  };

  const changePage = (nextPage: number) => {
    updateParams({
      page: String(nextPage),
    });
  };

  return {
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
  };
};
