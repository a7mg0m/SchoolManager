import {Component, afterNextRender, ChangeDetectionStrategy, HostListener, signal} from '@angular/core';
import {Observable} from 'rxjs';
import { ConfigService } from '../../ThemeOptions/store/config.service';
import { ConfigState } from '../../ThemeOptions/store/config.state';
import {ThemeOptions} from '../../theme-options';

@Component({
  selector: 'app-base-layout',
  templateUrl: './base-layout.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false,
})
export class BaseLayoutComponent {

  public config$: Observable<ConfigState>;

  constructor(
    public globals: ThemeOptions,
    private configService: ConfigService
  ) {
    this.config$ = this.configService.config$;

    afterNextRender(() => {
      const bootstrap = typeof window !== 'undefined' ? window.bootstrap : undefined;
      if (bootstrap) {
        const tooltipTriggers = document.querySelectorAll('[data-bs-toggle="tooltip"]');
        tooltipTriggers.forEach(el => new bootstrap.Tooltip(el));
      }

      document.body.classList.add('animations-ready');
    });
  }

  /**
   * Phones and small tablets (< 992px): the menu slides in over the page (opened by the header button),
   * never the narrow desktop icon bar
   */
  readonly isPhone = signal(typeof window !== 'undefined' && window.innerWidth < 992);


  @HostListener('window:resize')
  onResize() {
    const phone = window.innerWidth < 992;
    if (phone !== this.isPhone()) {
      this.isPhone.set(phone);
      // A menu left open on a phone would cover a wider screen
      this.globals.toggleSidebarMobile.set(false);
    }
  }

  toggleSidebarMobile() {
    this.globals.toggleSidebarMobile.set(!this.globals.toggleSidebarMobile());
  }
}



