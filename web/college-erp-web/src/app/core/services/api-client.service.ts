import { HttpClient, HttpContext, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import { PagedRequest, PagedResponse } from '@core/models/pagination.model';

export interface ApiRequestOptions {
  params?: HttpParams | Record<string, string | number | boolean | undefined | null>;
  context?: HttpContext;
}

@Injectable({ providedIn: 'root' })
export class ApiClientService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  get<T>(endpoint: string, options?: ApiRequestOptions): Observable<T> {
    return this.http.get<T>(this.resolveUrl(endpoint), {
      params: this.toHttpParams(options?.params),
      context: options?.context
    });
  }

  getPaged<T>(endpoint: string, request: PagedRequest, options?: ApiRequestOptions): Observable<PagedResponse<T>> {
    let params = this.toHttpParams(options?.params)
      .set('pageNumber', request.pageNumber)
      .set('pageSize', request.pageSize);

    if (request.searchTerm?.trim()) {
      params = params.set('searchTerm', request.searchTerm.trim());
    }
    if (request.sortBy) {
      params = params.set('sortBy', request.sortBy);
    }
    if (request.sortDirection) {
      params = params.set('sortDirection', request.sortDirection);
    }

    return this.http.get<PagedResponse<T>>(this.resolveUrl(endpoint), {
      params,
      context: options?.context
    });
  }

  post<TResponse, TBody = unknown>(
    endpoint: string,
    body: TBody,
    options?: ApiRequestOptions
  ): Observable<TResponse> {
    return this.http.post<TResponse>(this.resolveUrl(endpoint), body, {
      params: this.toHttpParams(options?.params),
      context: options?.context
    });
  }

  put<TResponse, TBody = unknown>(
    endpoint: string,
    body: TBody,
    options?: ApiRequestOptions
  ): Observable<TResponse> {
    return this.http.put<TResponse>(this.resolveUrl(endpoint), body, {
      params: this.toHttpParams(options?.params),
      context: options?.context
    });
  }

  delete<TResponse>(endpoint: string, options?: ApiRequestOptions): Observable<TResponse> {
    return this.http.delete<TResponse>(this.resolveUrl(endpoint), {
      params: this.toHttpParams(options?.params),
      context: options?.context
    });
  }

  private resolveUrl(endpoint: string): string {
    if (endpoint.startsWith('http://') || endpoint.startsWith('https://')) {
      return endpoint;
    }

    const normalized = endpoint.startsWith('/') ? endpoint : `/${endpoint}`;
    return `${this.baseUrl}${normalized}`;
  }

  private toHttpParams(
    input?: HttpParams | Record<string, string | number | boolean | undefined | null>
  ): HttpParams {
    if (!input) {
      return new HttpParams();
    }
    if (input instanceof HttpParams) {
      return input;
    }

    let params = new HttpParams();
    for (const [key, value] of Object.entries(input)) {
      if (value !== undefined && value !== null) {
        params = params.set(key, String(value));
      }
    }
    return params;
  }
}
