import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { MessageService } from 'primeng/api';
import { encodeQrCode } from './qr-encoder.util';

@Component({
  selector: 'app-qr-code-svg',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div
      class="inline-flex flex-col items-center gap-3 p-4 rounded-2xl border border-[var(--border-subtle)] bg-white text-slate-900 shadow-sm max-w-full"
      [attr.aria-label]="(label() || 'QR code') + ' ' + (displayValue() || value())"
    >
      @if (label()) {
        <span class="text-[11px] font-semibold uppercase tracking-wider text-slate-500">
          {{ label() }}
        </span>
      }

      <svg
        [attr.width]="size()"
        [attr.height]="size()"
        [attr.viewBox]="'0 0 ' + viewBoxSize() + ' ' + viewBoxSize()"
        shape-rendering="crispEdges"
        class="block rounded-lg"
      >
        <rect x="0" y="0" [attr.width]="viewBoxSize()" [attr.height]="viewBoxSize()" fill="#ffffff" />
        @for (cell of cells(); track $index) {
          <rect [attr.x]="cell.x + 4" [attr.y]="cell.y + 4" width="1" height="1" fill="#0f172a" />
        }
      </svg>

      <code class="text-xs font-mono font-semibold tracking-wider text-slate-900 select-all break-all text-center max-w-[260px]">
        {{ displayValue() || value() }}
      </code>

      @if (showActions()) {
        <div class="flex flex-wrap items-center justify-center gap-2 pt-1">
          <button
            type="button"
            (click)="copyCode()"
            class="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-lg text-[11px] font-semibold border border-slate-200 bg-slate-50 hover:bg-slate-100 text-slate-700 cursor-pointer transition-colors"
          >
            <i [class]="copied() ? 'pi pi-check text-emerald-600' : 'pi pi-copy'" class="text-[11px]"></i>
            <span>{{ copied() ? 'Copied' : 'Copy' }}</span>
          </button>
          <button
            type="button"
            (click)="downloadSvg()"
            class="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-lg text-[11px] font-semibold border border-slate-200 bg-slate-50 hover:bg-slate-100 text-slate-700 cursor-pointer transition-colors"
          >
            <i class="pi pi-download text-[11px]"></i>
            <span>Save SVG</span>
          </button>
        </div>
      }
    </div>
  `
})
export class QrCodeSvgComponent {
  private readonly messages = inject(MessageService, { optional: true });

  readonly value = input.required<string>();
  readonly displayValue = input<string | null>(null);
  readonly label = input<string | null>(null);
  readonly size = input<number>(188);
  readonly showActions = input<boolean>(true);

  protected readonly copied = signal(false);

  private readonly matrix = computed(() => encodeQrCode(this.value() || 'CollegeERP'));
  protected readonly viewBoxSize = computed(() => this.matrix().size + 8);

  protected readonly cells = computed(() => {
    const m = this.matrix();
    const active: { x: number; y: number }[] = [];
    for (let y = 0; y < m.size; y++) {
      for (let x = 0; x < m.size; x++) {
        if (m.modules[y][x]) {
          active.push({ x, y });
        }
      }
    }
    return active;
  });

  protected async copyCode(): Promise<void> {
    const text = this.displayValue() || this.value();
    if (!text) return;
    try {
      if (typeof navigator !== 'undefined' && navigator.clipboard) {
        await navigator.clipboard.writeText(text);
        this.copied.set(true);
        setTimeout(() => this.copied.set(false), 1800);
        this.messages?.add({ severity: 'success', summary: 'Copied', detail: `${text} copied to clipboard.` });
      }
    } catch {
      this.messages?.add({ severity: 'info', summary: 'Copy Token', detail: text });
    }
  }

  protected downloadSvg(): void {
    const vb = this.viewBoxSize();
    const rects = this.cells()
      .map((c) => `<rect x="${c.x + 4}" y="${c.y + 4}" width="1" height="1" fill="#0f172a"/>`)
      .join('');
    const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="512" height="512" viewBox="0 0 ${vb} ${vb}" shape-rendering="crispEdges"><rect x="0" y="0" width="${vb}" height="${vb}" fill="#ffffff"/>${rects}</svg>`;
    const blob = new Blob([svg], { type: 'image/svg+xml;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = `qr-${(this.displayValue() || 'code').replace(/[^a-zA-Z0-9_-]/g, '_')}.svg`;
    link.click();
    URL.revokeObjectURL(url);
  }
}
