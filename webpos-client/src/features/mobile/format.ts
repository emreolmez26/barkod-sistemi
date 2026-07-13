export const currency = (value: number) => new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' }).format(value);
export const quantity = (value: number) => new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 3 }).format(value);
