import { AfterViewInit, Directive, ElementRef, OnChanges, SimpleChanges, inject, input } from '@angular/core';

@Directive({
  selector: '[appAutoFocus]',
  standalone: true
})
export class AutoFocusDirective implements AfterViewInit, OnChanges {
  private readonly host = inject(ElementRef<HTMLElement>);
  readonly appAutoFocus = input<boolean | ''>(true);

  ngAfterViewInit(): void {
    this.scheduleFocus();
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['appAutoFocus'] && !changes['appAutoFocus'].firstChange) {
      this.scheduleFocus();
    }
  }

  private scheduleFocus(): void {
    const enabled = this.appAutoFocus();
    if (enabled === false) {
      return;
    }

    if (typeof window === 'undefined') {
      return;
    }

    window.setTimeout(() => {
      const root = this.host.nativeElement as HTMLElement;
      const target = this.isFocusableElement(root)
        ? root
        : (root.querySelector(
            'input:not([disabled]), textarea:not([disabled]), select:not([disabled]), [tabindex]:not([tabindex="-1"])'
          ) as HTMLElement | null);

      target?.focus({ preventScroll: false });
    }, 60);
  }

  private isFocusableElement(el: HTMLElement): boolean {
    const tag = el.tagName.toLowerCase();
    return (
      ((tag === 'input' || tag === 'textarea' || tag === 'select' || tag === 'button') && !(el as HTMLInputElement).disabled) ||
      (el.hasAttribute('tabindex') && el.getAttribute('tabindex') !== '-1')
    );
  }
}
