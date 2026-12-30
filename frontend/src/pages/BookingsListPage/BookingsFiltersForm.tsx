import { useState, type FormEvent } from 'react';

export type BookingsFilters = {
  resourceId?: string;
  from?: string;
  to?: string;
};

export type BookingsFiltersFormProps = {
  initialResourceId: string;
  initialFrom: string;
  initialTo: string;
  hasActiveFilters: boolean;
  onApply: (filters: BookingsFilters) => void;
  onClear: () => void;
};

export const BookingsFiltersForm = ({
  initialResourceId,
  initialFrom,
  initialTo,
  hasActiveFilters,
  onApply,
  onClear,
}: BookingsFiltersFormProps) => {
  const [resourceIdInput, setResourceIdInput] = useState(initialResourceId);
  const [fromInput, setFromInput] = useState(initialFrom);
  const [toInput, setToInput] = useState(initialTo);

  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    onApply({
      resourceId: resourceIdInput.trim() || undefined,
      from: fromInput.trim() || undefined,
      to: toInput.trim() || undefined,
    });
  };

  return (
    <form className="filters-bar" onSubmit={handleSubmit} aria-label="Filtros de reservas">
      <label className="field">
        <span>Recurso</span>
        <input
          type="text"
          value={resourceIdInput}
          onChange={(event) => setResourceIdInput(event.target.value)}
          placeholder="Ej. Room-A"
        />
      </label>

      <label className="field">
        <span>Desde</span>
        <input
          type="datetime-local"
          value={fromInput}
          onChange={(event) => setFromInput(event.target.value)}
        />
      </label>

      <label className="field">
        <span>Hasta</span>
        <input
          type="datetime-local"
          value={toInput}
          onChange={(event) => setToInput(event.target.value)}
        />
      </label>

      <div className="filters-actions">
        <button type="submit" className="btn btn--primary">
          Aplicar filtros
        </button>
        <button
          type="button"
          className="btn btn--secondary"
          onClick={onClear}
          disabled={!hasActiveFilters && !resourceIdInput && !fromInput && !toInput}
        >
          Limpiar
        </button>
      </div>
    </form>
  );
};
