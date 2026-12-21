import { Injectable, OnDestroy, inject, signal } from '@angular/core';
import { catchError, firstValueFrom, of } from 'rxjs';
import { environment } from '@env/environment';
import { NotificationService } from '@core/services/notification.service';
import { NotificationCenterApiService } from './notification-center-api.service';
import { NotificationMessageDto } from './notification-center.models';

@Injectable({ providedIn: 'root' })
export class NotificationCenterService implements OnDestroy {
  private readonly api = inject(NotificationCenterApiService);
  private readonly toast = inject(NotificationService);

  private eventSource: EventSource | null = null;
  private started = false;

  readonly unreadCount = signal(0);
  readonly recentInbox = signal<NotificationMessageDto[]>([]);
  readonly connected = signal(false);

  async startLiveFeed(): Promise<void> {
    if (this.started) return;
    this.started = true;
    await this.refresh();

    if (typeof window !== 'undefined' && typeof EventSource !== 'undefined') {
      try {
        this.eventSource = new EventSource(`${environment.apiBaseUrl}/notifications/stream`, {
          withCredentials: true
        });
        this.eventSource.addEventListener('connected', () => this.connected.set(true));
        this.eventSource.addEventListener('notification', (ev: MessageEvent<string>) => {
          try {
            const parsed = JSON.parse(ev.data) as { message: NotificationMessageDto; unreadCount: number };
            if (parsed?.message) {
              this.recentInbox.update((list) => [parsed.message, ...list.filter((m) => m.id !== parsed.message.id)].slice(0, 15));
              this.unreadCount.set(parsed.unreadCount ?? this.unreadCount() + 1);
              this.toast.info(parsed.message.subject, parsed.message.body);
            }
          } catch {
            // ignore malformed event payload
          }
        });
        this.eventSource.onerror = () => this.connected.set(false);
      } catch {
        this.connected.set(false);
      }
    }
  }

  async refresh(): Promise<void> {
    const [count, inbox] = await Promise.all([
      firstValueFrom(this.api.getUnreadCount(null, true).pipe(catchError(() => of(0)))),
      firstValueFrom(this.api.getInbox(null, 15, true).pipe(catchError(() => of([] as NotificationMessageDto[]))))
    ]);
    this.unreadCount.set(count);
    this.recentInbox.set(inbox);
  }

  async markAsRead(messageId: string): Promise<void> {
    const updated = await firstValueFrom(this.api.markAsRead(messageId));
    this.recentInbox.update((list) => list.map((m) => (m.id === updated.id ? updated : m)));
    this.unreadCount.update((c) => Math.max(0, c - 1));
  }

  async markAllAsRead(): Promise<void> {
    await firstValueFrom(this.api.markAllAsRead());
    const now = new Date().toISOString();
    this.recentInbox.update((list) => list.map((m) => ({ ...m, readAtUtc: m.readAtUtc ?? now })));
    this.unreadCount.set(0);
  }

  ngOnDestroy(): void {
    this.eventSource?.close();
    this.eventSource = null;
  }
}
