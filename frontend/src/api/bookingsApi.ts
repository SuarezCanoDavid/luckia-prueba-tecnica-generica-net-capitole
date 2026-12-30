import { requestJson } from './httpClient';
import type {
  BookingDto,
  CancelBookingRequest,
  CreateBookingRequest,
  GetBookingsParams,
  PagedResult,
} from './types';

const buildQueryString = (params: GetBookingsParams): string => {
  const search = new URLSearchParams();

  if (params.resourceId) {
    search.set('resourceId', params.resourceId);
  }

  if (params.from) {
    search.set('from', params.from);
  }

  if (params.to) {
    search.set('to', params.to);
  }

  if (params.page !== undefined) {
    search.set('page', String(params.page));
  }

  if (params.pageSize !== undefined) {
    search.set('pageSize', String(params.pageSize));
  }

  if (params.sort) {
    search.set('sort', params.sort);
  }

  const query = search.toString();

  return query ? `?${query}` : '';
}

export const getBookings = (params: GetBookingsParams = {}): Promise<PagedResult<BookingDto>> => {
  return requestJson<PagedResult<BookingDto>>(`/api/bookings${buildQueryString(params)}`);
}

export const getBookingById = (id: string): Promise<BookingDto> => {
  return requestJson<BookingDto>(`/api/bookings/${encodeURIComponent(id)}`);
}

export const createBooking = (request: CreateBookingRequest): Promise<BookingDto> => {
  return requestJson<BookingDto>('/api/bookings', {
    method: 'POST',
    body: JSON.stringify(request),
  });
}

export const confirmBooking = (id: string): Promise<BookingDto> => {
  return requestJson<BookingDto>(
    `/api/bookings/${encodeURIComponent(id)}/confirm`,
    {
      method: 'POST',
    },
  );
}

export const cancelBooking = (id: string, request?: CancelBookingRequest): Promise<BookingDto> => {
  const hasBody = request !== undefined;

  return requestJson<BookingDto>(
    `/api/bookings/${encodeURIComponent(id)}/cancel`,
    {
      method: 'POST',
      body: hasBody ? JSON.stringify(request) : undefined,
    },
  );
}
