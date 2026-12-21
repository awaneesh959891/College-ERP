import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import {
  ContactInquiryStatus,
  ContentWorkflowTransitionRequest,
  PublicCollegeWebsiteDto,
  PublicWebsiteDirectoryItemDto,
  SubmitContactFormRequest,
  UpdateContactSubmissionRequest,
  UpdateWebsiteSiteConfigRequest,
  UpsertWebsiteContentRequest,
  UpsertWebsiteDownloadRequest,
  UpsertWebsiteMediaRequest,
  UpsertWebsiteNavigationRequest,
  UpsertWebsitePageRequest,
  WebsiteCmsOverviewDto,
  WebsiteContactSubmissionDto,
  WebsiteContentItemDto,
  WebsiteContentType,
  WebsiteDownloadItemDto,
  WebsiteMediaItemDto,
  WebsiteMediaType,
  WebsiteNavigationItemDto,
  WebsitePageDto,
  WebsiteSiteConfigDto,
  WebsiteSitemapPreviewDto
} from './website.models';

@Injectable({ providedIn: 'root' })
export class WebsiteApiService {
  private readonly http = inject(HttpClient);
  private readonly cmsBase = `${environment.apiBaseUrl}/website/cms`;
  private readonly publicBase = `${environment.apiBaseUrl}/public/website`;

  // CMS Endpoints
  getOverview(collegeId?: string | null): Observable<WebsiteCmsOverviewDto> {
    return this.http.get<WebsiteCmsOverviewDto>(`${this.cmsBase}/overview`, { params: this.buildParams({ collegeId }) });
  }

  getConfig(collegeId?: string | null): Observable<WebsiteSiteConfigDto> {
    return this.http.get<WebsiteSiteConfigDto>(`${this.cmsBase}/config`, { params: this.buildParams({ collegeId }) });
  }

  updateConfig(payload: UpdateWebsiteSiteConfigRequest): Observable<WebsiteSiteConfigDto> {
    return this.http.put<WebsiteSiteConfigDto>(`${this.cmsBase}/config`, payload);
  }

  setSitePublished(collegeId: string | null | undefined, isPublished: boolean): Observable<WebsiteSiteConfigDto> {
    return this.http.post<WebsiteSiteConfigDto>(`${this.cmsBase}/config/publish`, { collegeId, isPublished });
  }

  getNavigation(collegeId?: string | null): Observable<WebsiteNavigationItemDto[]> {
    return this.http.get<WebsiteNavigationItemDto[]>(`${this.cmsBase}/navigation`, { params: this.buildParams({ collegeId }) });
  }

  createNavigation(payload: UpsertWebsiteNavigationRequest): Observable<WebsiteNavigationItemDto> {
    return this.http.post<WebsiteNavigationItemDto>(`${this.cmsBase}/navigation`, payload);
  }

  updateNavigation(id: string, payload: UpsertWebsiteNavigationRequest): Observable<WebsiteNavigationItemDto> {
    return this.http.put<WebsiteNavigationItemDto>(`${this.cmsBase}/navigation/${id}`, payload);
  }

  deleteNavigation(id: string, collegeId?: string | null): Observable<void> {
    return this.http.delete<void>(`${this.cmsBase}/navigation/${id}`, { params: this.buildParams({ collegeId }) });
  }

  getPages(collegeId?: string | null): Observable<WebsitePageDto[]> {
    return this.http.get<WebsitePageDto[]>(`${this.cmsBase}/pages`, { params: this.buildParams({ collegeId }) });
  }

  createPage(payload: UpsertWebsitePageRequest): Observable<WebsitePageDto> {
    return this.http.post<WebsitePageDto>(`${this.cmsBase}/pages`, payload);
  }

  updatePage(id: string, payload: UpsertWebsitePageRequest): Observable<WebsitePageDto> {
    return this.http.put<WebsitePageDto>(`${this.cmsBase}/pages/${id}`, payload);
  }

  deletePage(id: string, collegeId?: string | null): Observable<void> {
    return this.http.delete<void>(`${this.cmsBase}/pages/${id}`, { params: this.buildParams({ collegeId }) });
  }

  transitionPageWorkflow(id: string, payload: ContentWorkflowTransitionRequest): Observable<WebsitePageDto> {
    return this.http.post<WebsitePageDto>(`${this.cmsBase}/pages/${id}/workflow`, payload);
  }

  getContent(collegeId?: string | null, contentType?: WebsiteContentType | null): Observable<WebsiteContentItemDto[]> {
    return this.http.get<WebsiteContentItemDto[]>(`${this.cmsBase}/content`, {
      params: this.buildParams({ collegeId, contentType })
    });
  }

  createContent(payload: UpsertWebsiteContentRequest): Observable<WebsiteContentItemDto> {
    return this.http.post<WebsiteContentItemDto>(`${this.cmsBase}/content`, payload);
  }

  updateContent(id: string, payload: UpsertWebsiteContentRequest): Observable<WebsiteContentItemDto> {
    return this.http.put<WebsiteContentItemDto>(`${this.cmsBase}/content/${id}`, payload);
  }

  deleteContent(id: string, collegeId?: string | null): Observable<void> {
    return this.http.delete<void>(`${this.cmsBase}/content/${id}`, { params: this.buildParams({ collegeId }) });
  }

  transitionContentWorkflow(id: string, payload: ContentWorkflowTransitionRequest): Observable<WebsiteContentItemDto> {
    return this.http.post<WebsiteContentItemDto>(`${this.cmsBase}/content/${id}/workflow`, payload);
  }

  getMedia(collegeId?: string | null, mediaType?: WebsiteMediaType | null): Observable<WebsiteMediaItemDto[]> {
    return this.http.get<WebsiteMediaItemDto[]>(`${this.cmsBase}/media`, {
      params: this.buildParams({ collegeId, mediaType })
    });
  }

  createMedia(payload: UpsertWebsiteMediaRequest): Observable<WebsiteMediaItemDto> {
    return this.http.post<WebsiteMediaItemDto>(`${this.cmsBase}/media`, payload);
  }

  uploadPhotoMedia(formData: FormData): Observable<WebsiteMediaItemDto> {
    return this.http.post<WebsiteMediaItemDto>(`${this.cmsBase}/media/upload`, formData);
  }

  updateMedia(id: string, payload: UpsertWebsiteMediaRequest): Observable<WebsiteMediaItemDto> {
    return this.http.put<WebsiteMediaItemDto>(`${this.cmsBase}/media/${id}`, payload);
  }

  deleteMedia(id: string, collegeId?: string | null): Observable<void> {
    return this.http.delete<void>(`${this.cmsBase}/media/${id}`, { params: this.buildParams({ collegeId }) });
  }

  getDownloads(collegeId?: string | null): Observable<WebsiteDownloadItemDto[]> {
    return this.http.get<WebsiteDownloadItemDto[]>(`${this.cmsBase}/downloads`, { params: this.buildParams({ collegeId }) });
  }

  createDownload(payload: UpsertWebsiteDownloadRequest): Observable<WebsiteDownloadItemDto> {
    return this.http.post<WebsiteDownloadItemDto>(`${this.cmsBase}/downloads`, payload);
  }

  uploadDownloadFile(formData: FormData): Observable<WebsiteDownloadItemDto> {
    return this.http.post<WebsiteDownloadItemDto>(`${this.cmsBase}/downloads/upload`, formData);
  }

  updateDownload(id: string, payload: UpsertWebsiteDownloadRequest): Observable<WebsiteDownloadItemDto> {
    return this.http.put<WebsiteDownloadItemDto>(`${this.cmsBase}/downloads/${id}`, payload);
  }

  deleteDownload(id: string, collegeId?: string | null): Observable<void> {
    return this.http.delete<void>(`${this.cmsBase}/downloads/${id}`, { params: this.buildParams({ collegeId }) });
  }

  getContacts(collegeId?: string | null, status?: ContactInquiryStatus | null): Observable<WebsiteContactSubmissionDto[]> {
    return this.http.get<WebsiteContactSubmissionDto[]>(`${this.cmsBase}/contacts`, {
      params: this.buildParams({ collegeId, status })
    });
  }

  updateContact(id: string, payload: UpdateContactSubmissionRequest): Observable<WebsiteContactSubmissionDto> {
    return this.http.put<WebsiteContactSubmissionDto>(`${this.cmsBase}/contacts/${id}`, payload);
  }

  getSitemapPreview(collegeId?: string | null): Observable<WebsiteSitemapPreviewDto> {
    return this.http.get<WebsiteSitemapPreviewDto>(`${this.cmsBase}/seo/sitemap-preview`, {
      params: this.buildParams({ collegeId })
    });
  }

  // Public Website Endpoints
  getPublicDirectory(): Observable<PublicWebsiteDirectoryItemDto[]> {
    return this.http.get<PublicWebsiteDirectoryItemDto[]>(`${this.publicBase}/colleges`);
  }

  getPublicWebsite(slug: string): Observable<PublicCollegeWebsiteDto> {
    return this.http.get<PublicCollegeWebsiteDto>(`${this.publicBase}/${encodeURIComponent(slug)}`);
  }

  getPublicPage(slug: string, pageSlug: string): Observable<WebsitePageDto> {
    return this.http.get<WebsitePageDto>(`${this.publicBase}/${encodeURIComponent(slug)}/pages/${encodeURIComponent(pageSlug)}`);
  }

  getPublicContent(slug: string, contentSlug: string): Observable<WebsiteContentItemDto> {
    return this.http.get<WebsiteContentItemDto>(
      `${this.publicBase}/${encodeURIComponent(slug)}/content/${encodeURIComponent(contentSlug)}`
    );
  }

  submitContactForm(slug: string, payload: SubmitContactFormRequest): Observable<WebsiteContactSubmissionDto> {
    return this.http.post<WebsiteContactSubmissionDto>(`${this.publicBase}/${encodeURIComponent(slug)}/contact`, payload);
  }

  getPublicLogoUrl(slug: string): string {
    return `${this.publicBase}/${encodeURIComponent(slug)}/logo`;
  }

  getPublicMediaFileUrl(slug: string, mediaId: string): string {
    return `${this.publicBase}/${encodeURIComponent(slug)}/media/${encodeURIComponent(mediaId)}/file`;
  }

  getPublicDownloadFileUrl(slug: string, downloadId: string): string {
    return `${this.publicBase}/${encodeURIComponent(slug)}/downloads/${encodeURIComponent(downloadId)}/file`;
  }

  getSitemapXmlUrl(slug: string): string {
    return `${this.publicBase}/${encodeURIComponent(slug)}/sitemap.xml`;
  }

  private buildParams(values: Record<string, string | null | undefined>): HttpParams {
    let params = new HttpParams();
    for (const [k, v] of Object.entries(values)) {
      if (v) {
        params = params.set(k, v);
      }
    }
    return params;
  }
}
