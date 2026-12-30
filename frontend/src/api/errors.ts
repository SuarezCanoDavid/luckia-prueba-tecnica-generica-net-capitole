import type { ProblemDetails } from './types';

const ERROR_MESSAGES_BY_CODE: Record<string, string> = {
  'booking.overlap': 'No se puede confirmar: existe otra reserva confirmada que se solapa en ese recurso.',
  'booking.invalid_transition': 'La transición de estado solicitada no está permitida.',
  'booking.not_found': 'Reserva no encontrada.',
  'booking.validation_error': 'Revisa los campos marcados en el formulario.',
  'booking.start_in_past': 'La fecha de inicio debe estar en el futuro.',
  'booking.invalid_date_range': 'La fecha de inicio debe ser anterior a la fecha de fin.',
  'booking.invalid_pagination': 'Los parámetros de paginación no son válidos.',
  'booking.invalid_sort': 'El criterio de ordenación no es válido.',
  'booking.unexpected_error': 'Ha ocurrido un error inesperado en el servidor.',
};

export const getFriendlyErrorMessage = (problem: ProblemDetails): string => {
  if (problem.code && ERROR_MESSAGES_BY_CODE[problem.code]) {
    return ERROR_MESSAGES_BY_CODE[problem.code];
  }

  return (
    problem.detail ??
    problem.title ??
    'Error inesperado al comunicarse con el servidor.'
  );
}

export const getErrorMessage = (error: unknown, fallback = 'Ha ocurrido un error inesperado.'): string => {
  if (error instanceof Error && error.message) {
    return error.message;
  }

  return fallback;
};

export class ApiError extends Error {
  public readonly status: number;
  public readonly code?: string;
  public readonly fieldErrors: Record<string, string[]>;
  public readonly problem: ProblemDetails;

  constructor(status: number, problem: ProblemDetails) {
    super(getFriendlyErrorMessage(problem));
    this.name = 'ApiError';
    this.status = status;
    this.code = problem.code;
    this.fieldErrors = problem.errors ?? {};
    this.problem = problem;
  }
}
