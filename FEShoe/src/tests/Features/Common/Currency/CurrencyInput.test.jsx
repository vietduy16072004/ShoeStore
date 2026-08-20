import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import CurrencyInput from '../../../../components/form/CurrencyInput';
import { formatCurrency } from '../../../../utils/formatCurrency';

describe('Currency formatting controls', () => {
  it('formats Vietnamese currency values', () => {
    expect(formatCurrency(1000000)).toContain('1.000.000');
    expect(formatCurrency(undefined)).toContain('0');
  });

  it('renders grouped digits and emits only normalized non-negative digits', () => {
    const onChange = vi.fn();
    render(<CurrencyInput aria-label="price" value="1000000" onChange={onChange} />);

    expect(screen.getByLabelText('price')).toHaveValue('1.000.000');
    fireEvent.change(screen.getByLabelText('price'), { target: { value: '-2.500.000 VND' } });
    expect(onChange).toHaveBeenCalledWith('2500000');
  });
});
