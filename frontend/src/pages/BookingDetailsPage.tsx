import { useParams } from 'react-router-dom';

export const BookingDetailsPage = () => {
  const { id } = useParams<{ id: string }>();

  return (
    <section>
      <h1>Detalle de reserva</h1>
      <p>ID: {id}</p>
    </section>
  );
}
