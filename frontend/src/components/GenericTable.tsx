import type { KeyboardEvent, ReactNode } from 'react';

export type GenericTableProps<T> = {
  items: T[];
  header: ReactNode;
  renderRow: (item: T) => ReactNode;
  onRowClick?: (item: T) => void;
  getRowKey: (item: T) => string;
  emptyText?: string;
  loading?: boolean;
};

const LoadingRow = () => (
  <tr aria-busy="true">
    <td colSpan={100} className="table-status">
      Cargando...
    </td>
  </tr>
);

const EmptyRow = ({ text }: { text: string }) => (
  <tr>
    <td colSpan={100} className="table-empty">
      {text}
    </td>
  </tr>
);

type DataRowProps<T> = {
  item: T;
  renderRow: (item: T) => ReactNode;
  onRowClick?: (item: T) => void;
};

const DataRow = <T,>({ item, renderRow, onRowClick }: DataRowProps<T>) => {
  const interactive = onRowClick !== undefined;

  const handleKeyDown = (event: KeyboardEvent<HTMLTableRowElement>) => {
    if (!onRowClick || event.key !== 'Enter') {
      return;
    }

    event.preventDefault();
    onRowClick(item);
  };

  return (
    <tr
      className={interactive ? 'table-row--interactive' : undefined}
      tabIndex={interactive ? 0 : undefined}
      onClick={interactive ? () => onRowClick(item) : undefined}
      onKeyDown={interactive ? handleKeyDown : undefined}
    >
      {renderRow(item)}
    </tr>
  );
};

type TableBodyProps<T> = Omit<GenericTableProps<T>, 'header'> & {
  emptyText: string;
  loading: boolean;
};

const TableBody = <T,>({ items, renderRow, onRowClick, getRowKey, emptyText, loading }: TableBodyProps<T>) => {
  if (loading) {
    return <LoadingRow />;
  }

  if (items.length === 0) {
    return <EmptyRow text={emptyText} />;
  }

  return items.map((item) => (
    <DataRow key={getRowKey(item)} item={item} renderRow={renderRow} onRowClick={onRowClick} />
  ));
};

export const GenericTable = <T,>({
  items,
  header,
  renderRow,
  onRowClick,
  getRowKey,
  emptyText = 'Sin datos',
  loading = false,
}: GenericTableProps<T>) => {
  return (
    <div className="table-wrapper">
      <table className="generic-table">
        <thead>{header}</thead>
        <tbody>
          <TableBody
            items={items}
            renderRow={renderRow}
            onRowClick={onRowClick}
            getRowKey={getRowKey}
            emptyText={emptyText}
            loading={loading}
          />
        </tbody>
      </table>
    </div>
  );
};
