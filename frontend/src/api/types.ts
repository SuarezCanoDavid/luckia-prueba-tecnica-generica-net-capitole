export type BookingStatus = 'Pending' | 'Confirmed' | 'Cancelled';

export interface CustomerDto {
  name: string;
  email: string;
}

export interface BookingDto {
  id: string;
  resourceId: string;
  customer: CustomerDto;
  start: string;
  end: string;
  status: BookingStatus;
  createdAt: string;
  confirmedAt: string | null;
  cancelledAt: string | null;
  cancellationReason: string | null;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface CreateBookingRequest {
  resourceId: string;
  customer: CustomerDto;
  start: string;
  end: string;
}

export interface CancelBookingRequest {
  reason?: string | null;
}

export interface GetBookingsParams {
  resourceId?: string;
  from?: string;
  to?: string;
  page?: number;
  pageSize?: number;
  sort?: string;
}

export interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  code?: string;
  errors?: Record<string, string[]>;
}
