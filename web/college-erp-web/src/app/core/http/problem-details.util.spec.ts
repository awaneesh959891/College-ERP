import { HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { parseApiError } from './problem-details.util';

describe('parseApiError', () => {
  it('should parse RFC 7807 ProblemDetails payload with validation errors', () => {
    const response = new HttpErrorResponse({
      status: 400,
      statusText: 'Bad Request',
      headers: new HttpHeaders({ 'X-Correlation-Id': 'hdr-corr-1' }),
      error: {
        title: 'Validation Failed',
        status: 400,
        detail: 'One or more validation failures occurred.',
        errorCode: 'validation_error',
        correlationId: 'body-corr-1',
        errors: {
          sampleEmail: ['Sample email must be a valid email address.']
        }
      }
    });

    const parsed = parseApiError(response);

    expect(parsed.status).toBe(400);
    expect(parsed.title).toBe('Validation Failed');
    expect(parsed.detail).toContain('sampleEmail: Sample email must be a valid email address.');
    expect(parsed.errorCode).toBe('validation_error');
    expect(parsed.correlationId).toBe('body-corr-1');
    expect(parsed.validationErrors['sampleEmail']).toEqual([
      'Sample email must be a valid email address.'
    ]);
  });

  it('should map status 0 to API Unreachable', () => {
    const response = new HttpErrorResponse({ status: 0, statusText: 'Unknown Error' });

    const parsed = parseApiError(response);

    expect(parsed.status).toBe(0);
    expect(parsed.title).toBe('API Unreachable');
    expect(parsed.errorCode).toBe('network_unreachable');
  });

  it('should be idempotent when called on an already-parsed ApiError', () => {
    const response = new HttpErrorResponse({
      status: 429,
      statusText: 'Too Many Requests',
      error: {
        title: 'Too Many Requests',
        status: 429,
        detail: 'Rate limit exceeded. Please wait briefly before retrying.',
        correlationId: 'corr-429'
      }
    });

    const first = parseApiError(response);
    const second = parseApiError(first);

    expect(second.status).toBe(429);
    expect(second.title).toBe('Too Many Requests');
    expect(second.detail).toBe('Rate limit exceeded. Please wait briefly before retrying.');
    expect(second.correlationId).toBe('corr-429');
    expect(second.validationErrors).toEqual({});
  });
});
