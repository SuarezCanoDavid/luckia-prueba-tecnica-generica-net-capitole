import type { FieldPath, UseFormSetError } from 'react-hook-form';
import { z } from 'zod';

export const CUSTOMER_NAME_MAX_LENGTH = 100;
export const RESOURCE_ID_MAX_LENGTH = 100;

const isValidDateTime = (value: string): boolean => {
  return !Number.isNaN(new Date(value).getTime());
};

export const bookingFormSchema = z
  .object({
    resourceId: z
      .string()
      .trim()
      .min(1, 'El recurso es obligatorio.')
      .max(RESOURCE_ID_MAX_LENGTH, `El recurso no puede superar los ${RESOURCE_ID_MAX_LENGTH} caracteres.`),
    customer: z.object({
      name: z
        .string()
        .trim()
        .min(1, 'El nombre del cliente es obligatorio.')
        .max(CUSTOMER_NAME_MAX_LENGTH, `El nombre no puede superar los ${CUSTOMER_NAME_MAX_LENGTH} caracteres.`),
      email: z
        .string()
        .trim()
        .min(1, 'El email es obligatorio.')
        .pipe(z.email('Introduce un email válido.')),
    }),
    start: z
      .string()
      .trim()
      .min(1, 'La fecha de inicio es obligatoria.')
      .refine(isValidDateTime, 'La fecha de inicio no es válida.')
      .refine((value) => new Date(value).getTime() > Date.now(), 'La fecha de inicio debe estar en el futuro.'),
    end: z
      .string()
      .trim()
      .min(1, 'La fecha de fin es obligatoria.')
      .refine(isValidDateTime, 'La fecha de fin no es válida.'),
  })
  .superRefine((values, ctx) => {
    if (!isValidDateTime(values.start) || !isValidDateTime(values.end)) {
      return;
    }

    if (new Date(values.end).getTime() <= new Date(values.start).getTime()) {
      ctx.addIssue({
        code: 'custom',
        path: ['end'],
        message: 'La fecha de fin debe ser posterior a la fecha de inicio.',
      });
    }
  });

export type BookingFormValues = z.infer<typeof bookingFormSchema>;

const SERVER_FIELD_NAMES: ReadonlySet<string> = new Set([
  'resourceId',
  'customer.name',
  'customer.email',
  'start',
  'end',
]);

export const applyServerFieldErrors = (
  fieldErrors: Record<string, string[]>,
  setError: UseFormSetError<BookingFormValues>,
): boolean => {
  let mappedAny = false;

  Object.entries(fieldErrors).forEach(([field, messages]) => {
    if (!SERVER_FIELD_NAMES.has(field) || messages.length === 0) {
      return;
    }

    setError(field as FieldPath<BookingFormValues>, {
      type: 'server',
      message: messages[0],
    });

    mappedAny = true;
  });

  return mappedAny;
};
