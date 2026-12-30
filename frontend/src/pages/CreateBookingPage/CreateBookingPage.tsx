import { useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
import { createBooking } from '../../api/bookingsApi';
import { getErrorMessage } from '../../api/errors';
import type { CreateBookingRequest } from '../../api/types';
import { ErrorBanner } from '../../components/ErrorBanner';
import { BookingForm } from './BookingForm';

export const CreateBookingPage = () => {
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [formError, setFormError] = useState<string | null>(null);

  const mutation = useMutation({
    mutationFn: (request: CreateBookingRequest) => createBooking(request),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['bookings'] });
      navigate('/bookings');
    },
  });

  const handleSubmit = async (request: CreateBookingRequest) => {
    setFormError(null);
    await mutation.mutateAsync(request);
  };

  const handleFormError = (error: unknown) => {
    setFormError(getErrorMessage(error, 'Error al crear la reserva.'));
  };

  return (
    <section className="page-section">
      <div className="page-header">
        <h1>Nueva reserva</h1>
      </div>

      {formError && <ErrorBanner message={formError} />}

      <BookingForm onSubmit={handleSubmit} onFormError={handleFormError} />
    </section>
  );
};
