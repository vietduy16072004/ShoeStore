const normalizeCurrencyValue = (value) => {
  if (value === undefined || value === null || value === '') return '';

  if (typeof value === 'number') {
    return Number.isFinite(value) ? String(Math.max(0, Math.trunc(value))) : '';
  }

  const digits = String(value).replace(/\D/g, '');
  return digits.replace(/^0+(?=\d)/, '');
};

const formatCurrencyValue = (value) => {
  const digits = normalizeCurrencyValue(value);
  return digits ? digits.replace(/\B(?=(\d{3})+(?!\d))/g, '.') : '';
};

const CurrencyInput = ({ value, onChange, className = '', ...props }) => (
  <input
    {...props}
    type="text"
    inputMode="numeric"
    autoComplete="off"
    value={formatCurrencyValue(value)}
    onChange={(event) => onChange(normalizeCurrencyValue(event.target.value))}
    className={className}
  />
);

export default CurrencyInput;
