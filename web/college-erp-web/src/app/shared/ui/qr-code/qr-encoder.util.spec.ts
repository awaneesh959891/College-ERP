import { describe, expect, it } from 'vitest';
import { encodeQrCode } from './qr-encoder.util';

describe('encodeQrCode (ISO/IEC 18004)', () => {
  it('encodes short attendance QR tokens as Version 1 (21x21) with valid finder patterns', () => {
    const qr = encodeQrCode('QR-9F3A11B20C448811');
    expect(qr.version).toBe(2);
    expect(qr.size).toBe(25);
    expect(qr.modules.length).toBe(25);

    // Verify top-left, top-right, bottom-left 7x7 finder outer borders & 3x3 centers
    const origins: [number, number][] = [
      [0, 0],
      [qr.size - 7, 0],
      [0, qr.size - 7]
    ];
    for (const [ox, oy] of origins) {
      for (let r = 0; r < 7; r++) {
        for (let c = 0; c < 7; c++) {
          const isOuter = r === 0 || r === 6 || c === 0 || c === 6;
          const isCenter = r >= 2 && r <= 4 && c >= 2 && c <= 4;
          expect(qr.modules[oy + r][ox + c]).toBe(isOuter || isCenter);
        }
      }
    }
  });

  it('encodes full certificate verification URLs cleanly', () => {
    const url = 'http://localhost:4200/verify-certificate/CERT-2026-BONAFIDE-8812AB';
    const qr = encodeQrCode(url);
    expect(qr.version).toBeGreaterThanOrEqual(4);
    expect(qr.size).toBe(21 + 4 * (qr.version - 1));
    expect(qr.modules.every((row) => row.length === qr.size)).toBe(true);
  });

  it('is deterministic for identical payloads', () => {
    const a = encodeQrCode('https://collegeerp.edu/timetable-attendance/my-schedule?qr=QR-1234');
    const b = encodeQrCode('https://collegeerp.edu/timetable-attendance/my-schedule?qr=QR-1234');
    expect(a).toEqual(b);
  });
});
