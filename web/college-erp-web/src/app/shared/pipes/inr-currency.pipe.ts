import { Pipe, PipeTransform } from '@angular/core';

export function formatInr(value: number | null | undefined, currencyCode = 'INR', maximumFractionDigits = 2): string {
  const numeric = typeof value === 'number' && Number.isFinite(value) ? value : 0;
  const code = (currencyCode || 'INR').trim().toUpperCase() === 'USD' ? 'INR' : (currencyCode || 'INR').trim().toUpperCase();
  const locale = code === 'INR' ? 'en-IN' : 'en-IN';
  try {
    return new Intl.NumberFormat(locale, {
      style: 'currency',
      currency: code,
      minimumFractionDigits: numeric % 1 === 0 ? 0 : Math.min(2, maximumFractionDigits),
      maximumFractionDigits
    }).format(numeric);
  } catch {
    return `₹${numeric.toLocaleString('en-IN', { maximumFractionDigits })}`;
  }
}

@Pipe({
  name: 'inr',
  standalone: true
})
export class InrCurrencyPipe implements PipeTransform {
  transform(value: number | null | undefined, currencyCode = 'INR', maximumFractionDigits = 2): string {
    return formatInr(value, currencyCode, maximumFractionDigits);
  }
}
