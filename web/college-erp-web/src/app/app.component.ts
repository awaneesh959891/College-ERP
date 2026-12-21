import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { ThemeService } from '@core/services/theme.service';
import { OfficialDocumentPreviewComponent } from '@shared/documents/official-document-preview.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, OfficialDocumentPreviewComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<router-outlet /><app-official-document-preview />`
})
export class AppComponent {
  // Eagerly initialize theme service at application root.
  private readonly themeService = inject(ThemeService);
}
