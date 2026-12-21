import { ChangeDetectionStrategy, Component, ElementRef, ViewChild, computed, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { OfficialDocumentService } from './official-document.service';

@Component({
  selector: 'app-official-document-preview',
  standalone: true,
  imports: [CommonModule, ButtonModule, DialogModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <p-dialog
      appendTo="body"
      [modal]="true"
      [maximizable]="true"
      [dismissableMask]="true"
      [visible]="!!doc()"
      (visibleChange)="onVisibleChange($event)"
      [header]="doc()?.title || 'Official Document Preview'"
      [style]="{ width: '64rem', maxWidth: '96vw' }"
      [contentStyle]="{ padding: '0' }"
    >
      @if (doc(); as current) {
        <div class="flex flex-col h-[78vh]">
          <div class="flex flex-wrap items-center justify-between gap-2 px-4 py-2.5 border-b border-[var(--border-subtle)] bg-[var(--surface-card)]">
            <div class="text-xs text-[var(--text-secondary)] truncate">{{ current.subtitle }}</div>
            <div class="flex flex-wrap items-center gap-2 shrink-0">
              <p-button
                label="Open Full Tab"
                icon="pi pi-external-link"
                severity="secondary"
                [outlined]="true"
                size="small"
                (onClick)="openInNewTab()"
              />
              <p-button
                label="Download HTML"
                icon="pi pi-download"
                severity="secondary"
                [outlined]="true"
                size="small"
                (onClick)="downloadHtml()"
              />
              <p-button
                label="Print / Save as PDF"
                icon="pi pi-print"
                size="small"
                (onClick)="printDocument()"
              />
            </div>
          </div>

          <div class="flex-1 bg-slate-200 dark:bg-slate-900 overflow-hidden">
            <iframe
              #previewFrame
              [srcdoc]="safeHtml()"
              [title]="current.title"
              class="w-full h-full border-0"
            ></iframe>
          </div>
        </div>
      }
    </p-dialog>
  `
})
export class OfficialDocumentPreviewComponent {
  private readonly docService = inject(OfficialDocumentService);
  private readonly sanitizer = inject(DomSanitizer);

  @ViewChild('previewFrame') private previewFrame?: ElementRef<HTMLIFrameElement>;

  protected readonly doc = this.docService.activeDocument;
  protected readonly safeHtml = computed<SafeHtml>(() => {
    const html = this.doc()?.html ?? '';
    return this.sanitizer.bypassSecurityTrustHtml(html);
  });

  protected onVisibleChange(visible: boolean): void {
    if (!visible) {
      this.docService.close();
    }
  }

  protected printDocument(): void {
    const win = this.previewFrame?.nativeElement?.contentWindow;
    if (win) {
      win.focus();
      win.print();
      return;
    }
    this.openInNewTab(true);
  }

  protected openInNewTab(autoPrint = false): void {
    const current = this.doc();
    if (!current || typeof window === 'undefined') return;
    const blob = new Blob([current.html], { type: 'text/html;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const popup = window.open(url, '_blank', 'noopener');
    if (autoPrint && popup) {
      popup.addEventListener('load', () => popup.print(), { once: true });
    }
    setTimeout(() => URL.revokeObjectURL(url), 60_000);
  }

  protected downloadHtml(): void {
    const current = this.doc();
    if (!current || typeof document === 'undefined') return;
    const blob = new Blob([current.html], { type: 'text/html;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = current.fileName || 'official-document.html';
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    setTimeout(() => URL.revokeObjectURL(url), 10_000);
  }
}
