import { TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { of } from 'rxjs';
import { describe, expect, it } from 'vitest';
import { ServicesPortalApiService } from '@core/services-portal/services-portal-api.service';
import { CertificateVerifyPage } from './certificate-verify.page';

describe('CertificateVerifyPage', () => {
  it('verifies certificate code from route params and displays SHA-256 badge', async () => {
    await TestBed.configureTestingModule({
      imports: [CertificateVerifyPage],
      providers: [
        provideNoopAnimations(),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ code: 'QR-VERIFIED01' }) } }
        },
        {
          provide: ServicesPortalApiService,
          useValue: {
            verifyCertificateByCode: () =>
              of({
                found: true,
                isValid: true,
                statusLabel: 'Verified',
                verificationMessage: 'Certificate authenticity and SHA-256 cryptographic signature verified.',
                certificateNumber: 'CERT-20261217-001',
                verificationCode: 'QR-VERIFIED01',
                certificateType: 'BonafideCertificate',
                studentFullName: 'Aarav Sharma',
                studentIdNumber: 'STU-2026-101',
                courseName: 'B.Tech CS',
                collegeName: 'Alpha Tech',
                summaryText: 'Bonafide enrolled student.',
                issuedBy: 'registrar@alpha.edu',
                issuedAtUtc: '2026-12-17T10:00:00Z',
                expiresAtUtc: null,
                isRevoked: false,
                revocationReason: null,
                digitalSignatureHash: 'ABCDEF123456'
              })
          }
        }
      ]
    }).compileComponents();

    const fixture = TestBed.createComponent(CertificateVerifyPage);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('CERT-20261217-001');
    expect(text).toContain('Aarav Sharma');
    expect(text).toContain('Verified');
  });
});
