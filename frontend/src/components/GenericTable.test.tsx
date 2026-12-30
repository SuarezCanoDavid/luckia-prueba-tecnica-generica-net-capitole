import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { GenericTable } from './GenericTable';

type SampleItem = {
  id: string;
  name: string;
  category: string;
};

const SAMPLE_ITEMS: SampleItem[] = [
  { id: '1', name: 'Alpha', category: 'Group A' },
  { id: '2', name: 'Beta', category: 'Group B' },
];

const renderHeader = () => (
  <tr>
    <th>Name</th>
    <th>Category</th>
  </tr>
);

const renderRow = (item: SampleItem) => (
  <>
    <td>{item.name}</td>
    <td>{item.category}</td>
  </>
);

describe('GenericTable', () => {
  it('renders header and rows', () => {
    render(
      <GenericTable<SampleItem>
        items={SAMPLE_ITEMS}
        header={renderHeader()}
        renderRow={renderRow}
        getRowKey={(item) => item.id}
      />,
    );

    expect(screen.getByRole('columnheader', { name: 'Name' })).toBeInTheDocument();
    expect(screen.getByRole('columnheader', { name: 'Category' })).toBeInTheDocument();
    expect(screen.getByText('Alpha')).toBeInTheDocument();
    expect(screen.getByText('Group A')).toBeInTheDocument();
    expect(screen.getByText('Beta')).toBeInTheDocument();
    expect(screen.getByText('Group B')).toBeInTheDocument();
  });

  it('renders default emptyText when items is empty', () => {
    render(
      <GenericTable<SampleItem>
        items={[]}
        header={renderHeader()}
        renderRow={renderRow}
        getRowKey={(item) => item.id}
      />,
    );

    expect(screen.getByText('Sin datos')).toBeInTheDocument();
  });

  it('renders custom emptyText when provided', () => {
    render(
      <GenericTable<SampleItem>
        items={[]}
        header={renderHeader()}
        renderRow={renderRow}
        getRowKey={(item) => item.id}
        emptyText="No records found."
      />,
    );

    expect(screen.getByText('No records found.')).toBeInTheDocument();
  });

  it('renders loading state when loading is true', () => {
    render(
      <GenericTable<SampleItem>
        items={SAMPLE_ITEMS}
        header={renderHeader()}
        renderRow={renderRow}
        getRowKey={(item) => item.id}
        loading
      />,
    );

    expect(screen.getByText('Cargando...')).toBeInTheDocument();
    expect(screen.queryByText('Alpha')).not.toBeInTheDocument();
  });

  it('emits item when a row is clicked', async () => {
    const user = userEvent.setup();
    const onRowClick = vi.fn();

    render(
      <GenericTable<SampleItem>
        items={SAMPLE_ITEMS}
        header={renderHeader()}
        renderRow={renderRow}
        getRowKey={(item) => item.id}
        onRowClick={onRowClick}
      />,
    );

    await user.click(screen.getByText('Beta'));

    expect(onRowClick).toHaveBeenCalledTimes(1);
    expect(onRowClick).toHaveBeenCalledWith(SAMPLE_ITEMS[1]);
  });

  it('emits item when Enter is pressed on a focused row', async () => {
    const user = userEvent.setup();
    const onRowClick = vi.fn();

    render(
      <GenericTable<SampleItem>
        items={SAMPLE_ITEMS}
        header={renderHeader()}
        renderRow={renderRow}
        getRowKey={(item) => item.id}
        onRowClick={onRowClick}
      />,
    );

    const row = screen.getByText('Alpha').closest('tr');

    expect(row).not.toBeNull();
    row?.focus();

    await user.keyboard('{Enter}');

    expect(onRowClick).toHaveBeenCalledTimes(1);
    expect(onRowClick).toHaveBeenCalledWith(SAMPLE_ITEMS[0]);
  });
});
