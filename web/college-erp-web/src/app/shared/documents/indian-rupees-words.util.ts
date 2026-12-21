import { encodeQrCode } from '@shared/ui/qr-code/qr-encoder.util';

const ONES = [
  '',
  'One',
  'Two',
  'Three',
  'Four',
  'Five',
  'Six',
  'Seven',
  'Eight',
  'Nine',
  'Ten',
  'Eleven',
  'Twelve',
  'Thirteen',
  'Fourteen',
  'Fifteen',
  'Sixteen',
  'Seventeen',
  'Eighteen',
  'Nineteen'
];

const TENS = ['', '', 'Twenty', 'Thirty', 'Forty', 'Fifty', 'Sixty', 'Seventy', 'Eighty', 'Ninety'];

function twoDigitsToWords(n: number): string {
  if (n < 20) return ONES[n] ?? '';
  const tens = Math.floor(n / 10);
  const ones = n % 10;
  return `${TENS[tens] ?? ''}${ones > 0 ? ' ' + ONES[ones] : ''}`.trim();
}

function integerToIndianWords(num: number): string {
  if (num === 0) return 'Zero';
  const parts: string[] = [];

  const crores = Math.floor(num / 10_000_000);
  const remAfterCrore = num % 10_000_000;
  if (crores > 0) {
    parts.push(`${crores >= 100 ? integerToIndianWords(crores) : twoDigitsToWords(crores)} Crore`);
  }

  const lakhs = Math.floor(remAfterCrore / 100_000);
  const remAfterLakh = remAfterCrore % 100_000;
  if (lakhs > 0) {
    parts.push(`${twoDigitsToWords(lakhs)} Lakh`);
  }

  const thousands = Math.floor(remAfterLakh / 1_000);
  const remAfterThousand = remAfterLakh % 1_000;
  if (thousands > 0) {
    parts.push(`${twoDigitsToWords(thousands)} Thousand`);
  }

  const hundreds = Math.floor(remAfterThousand / 100);
  const lastTwo = remAfterThousand % 100;
  if (hundreds > 0) {
    parts.push(`${ONES[hundreds]} Hundred`);
  }
  if (lastTwo > 0) {
    if (parts.length > 0) {
      parts.push('and');
    }
    parts.push(twoDigitsToWords(lastTwo));
  }

  return parts.join(' ').trim();
}

/**
 * Formats an INR monetary amount using the Indian numbering system (Crore / Lakh / Thousand).
 */
export function amountToIndianRupeesWords(amount: number): string {
  const safe = Number.isFinite(amount) ? Math.max(0, amount) : 0;
  const roundedPaise = Math.round(safe * 100);
  const rupees = Math.floor(roundedPaise / 100);
  const paise = roundedPaise % 100;

  if (rupees === 0 && paise === 0) {
    return 'Rupees Zero Only';
  }

  const rupeeWords = rupees > 0 ? `Rupees ${integerToIndianWords(rupees)}` : '';
  const paiseWords = paise > 0 ? `${rupees > 0 ? ' and ' : ''}${twoDigitsToWords(paise)} Paise` : '';
  return `${rupeeWords}${paiseWords} Only`.trim();
}

/**
 * Strict HTML entity escaping for untrusted strings rendered into printable HTML documents.
 */
export function escapeHtml(value: unknown): string {
  if (value === null || value === undefined) return '';
  return String(value)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

export function formatDocDate(value?: string | null): string {
  if (!value) return '—';
  const parsed = new Date(value);
  if (Number.isNaN(parsed.getTime())) {
    return value;
  }
  return new Intl.DateTimeFormat('en-IN', {
    day: '2-digit',
    month: 'short',
    year: 'numeric'
  }).format(parsed);
}

export function formatDocDateTime(value?: string | null): string {
  if (!value) return '—';
  const parsed = new Date(value);
  if (Number.isNaN(parsed.getTime())) {
    return value;
  }
  return new Intl.DateTimeFormat('en-IN', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit'
  }).format(parsed);
}

/**
 * Renders an ISO/IEC 18004 scannable SVG QR code string with a 4-module white quiet zone.
 */
export function renderQrSvgString(payload: string, sizePx = 92): string {
  const matrix = encodeQrCode(payload || 'COLLEGE-ERP');
  const quiet = 4;
  const total = matrix.size + quiet * 2;
  const rects: string[] = [];

  for (let y = 0; y < matrix.size; y++) {
    for (let x = 0; x < matrix.size; x++) {
      if (matrix.modules[y][x]) {
        rects.push(`<rect x="${x + quiet}" y="${y + quiet}" width="1" height="1" fill="#0f172a" />`);
      }
    }
  }

  return `<svg xmlns="http://www.w3.org/2000/svg" width="${sizePx}" height="${sizePx}" viewBox="0 0 ${total} ${total}" shape-rendering="crispEdges" role="img" aria-label="Verification QR Code"><rect width="${total}" height="${total}" fill="#ffffff" />${rects.join('')}</svg>`;
}
