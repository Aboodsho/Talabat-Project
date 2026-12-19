const money = new Intl.NumberFormat('ar-EG', { numberingSystem: 'latn', maximumFractionDigits: 2 });
const date = new Intl.DateTimeFormat('ar-EG', { year: 'numeric', month: 'long', day: 'numeric' });

export function formatEgp(value: number | string | null | undefined): string {
  const amount = Number(value ?? 0);
  return `${money.format(Number.isFinite(amount) ? amount : 0)} ج.م`;
}

export function formatArabicDate(value: string | number | Date): string {
  const parsed = value instanceof Date ? value : new Date(value);
  return Number.isNaN(parsed.getTime()) ? '' : date.format(parsed);
}
