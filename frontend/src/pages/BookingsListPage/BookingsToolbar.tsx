const SORT_OPTIONS = [
  { value: 'start', label: 'Inicio (asc.)' },
  { value: '-start', label: 'Inicio (desc.)' },
  { value: 'end', label: 'Fin (asc.)' },
  { value: '-end', label: 'Fin (desc.)' },
  { value: 'createdat', label: 'Creación (asc.)' },
  { value: '-createdat', label: 'Creación (desc.)' },
  { value: 'resourceid', label: 'Recurso (A–Z)' },
  { value: '-resourceid', label: 'Recurso (Z–A)' },
  { value: 'status', label: 'Estado (asc.)' },
  { value: '-status', label: 'Estado (desc.)' },
] as const;

export type BookingsToolbarProps = {
  totalCount: number;
  sort: string;
  onSortChange: (sort: string) => void;
};

export const BookingsToolbar = ({ totalCount, sort, onSortChange }: BookingsToolbarProps) => {
  return (
    <div className="table-toolbar">
      <span className="results-summary">
        {totalCount} {totalCount === 1 ? 'reserva' : 'reservas'}
      </span>

      <label className="inline-field">
        <span>Ordenar por</span>
        <select value={sort} onChange={(event) => onSortChange(event.target.value)}>
          {SORT_OPTIONS.map((option) => (
            <option key={option.value} value={option.value}>
              {option.label}
            </option>
          ))}
        </select>
      </label>
    </div>
  );
};
