import { zodResolver } from '@hookform/resolvers/zod';
import { useForm } from 'react-hook-form';
import { Link } from 'react-router-dom';
import { ApiError } from '../../api/errors';
import type { CreateBookingRequest } from '../../api/types';
import { FormField } from '../../components/FormField';
import { toApiDateTimeOffset } from '../../utils/dateTime';
import { applyServerFieldErrors, bookingFormSchema, type BookingFormValues } from './bookingFormSchema';

export type BookingFormProps = {
  onSubmit: (request: CreateBookingRequest) => Promise<void>;
  onFormError?: (error: unknown) => void;
};

export const BookingForm = ({ onSubmit, onFormError }: BookingFormProps) => {
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<BookingFormValues>({
    resolver: zodResolver(bookingFormSchema),
    defaultValues: {
      resourceId: '',
      customer: {
        name: '',
        email: '',
      },
      start: '',
      end: '',
    },
  });

  const handleValidSubmit = async (values: BookingFormValues) => {
    const startIso = toApiDateTimeOffset(values.start);
    const endIso = toApiDateTimeOffset(values.end);

    if (!startIso || !endIso) {
      return;
    }

    const request: CreateBookingRequest = {
      resourceId: values.resourceId,
      customer: {
        name: values.customer.name,
        email: values.customer.email,
      },
      start: startIso,
      end: endIso,
    };

    try {
      await onSubmit(request);
    } catch (error) {
      if (error instanceof ApiError) {
        const mappedAny = applyServerFieldErrors(error.fieldErrors, setError);

        if (!mappedAny) {
          onFormError?.(error);
        }

        return;
      }

      onFormError?.(error);
    }
  };

  return (
    <form className="form-card" onSubmit={handleSubmit(handleValidSubmit)} noValidate>
      <div className="form-grid">
        <FormField
          label="Recurso"
          type="text"
          placeholder="Ej. Room-A"
          errorId="resourceId-error"
          error={errors.resourceId?.message}
          {...register('resourceId')}
        />

        <FormField
          label="Nombre del cliente"
          type="text"
          placeholder="Ej. Ana García"
          errorId="customer-name-error"
          error={errors.customer?.name?.message}
          {...register('customer.name')}
        />

        <FormField
          label="Email del cliente"
          type="email"
          placeholder="Ej. ana@example.com"
          errorId="customer-email-error"
          error={errors.customer?.email?.message}
          {...register('customer.email')}
        />

        <div className="form-row">
          <FormField
            label="Inicio"
            type="datetime-local"
            errorId="start-error"
            error={errors.start?.message}
            {...register('start')}
          />

          <FormField
            label="Fin"
            type="datetime-local"
            errorId="end-error"
            error={errors.end?.message}
            {...register('end')}
          />
        </div>
      </div>

      <div className="form-actions">
        <Link to="/bookings" className="btn btn--secondary">
          Cancelar
        </Link>
        <button type="submit" className="btn btn--primary" disabled={isSubmitting}>
          {isSubmitting ? 'Creando...' : 'Crear reserva'}
        </button>
      </div>
    </form>
  );
};
