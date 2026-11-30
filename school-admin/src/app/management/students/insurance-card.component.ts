import { Component, ElementRef, Injector, OnDestroy, ViewEncapsulation, afterNextRender, computed, signal, viewChild } from '@angular/core';
import { InsuranceCardData } from '../../core/models/student-health-insurance.model';

const PRINTING_CLASS = 'hic-printing';

/** A line on the back: its icon (an SVG path in a 24 x 24 box), label and value */
interface CardDetail {
  label: string;
  value: string | null;
  icon: string;
  /** Takes the whole width */
  wide?: boolean;
}

const ICONS = {
  pin: 'M12 21s-7-6.2-7-11.5a7 7 0 0 1 14 0C19 14.8 12 21 12 21zM12 12a2.5 2.5 0 1 0 0-5 2.5 2.5 0 0 0 0 5z',
  school: 'M2.5 9.5 12 5l9.5 4.5L12 14zM6.5 11.5V16c0 1.2 2.5 2.5 5.5 2.5s5.5-1.3 5.5-2.5v-4.5M21.5 9.5V15',
  home: 'M4 11.5 12 5l8 6.5M6 10v9h12v-9M10 19v-5h4v5',
  clinic: 'M7 4v5a4 4 0 0 0 8 0V4M11 13v2.5a4 4 0 0 0 8 0V14M19 14a1.7 1.7 0 1 0 0-3.4 1.7 1.7 0 0 0 0 3.4z',
  hospital: 'M5 20V6h9v14M14 10h5v10M3 20h18M8 9.5h3M8 13h3M8 16.5h3',
  person: 'M12 11.5a3.7 3.7 0 1 0 0-7.4 3.7 3.7 0 0 0 0 7.4zM4.5 20c.6-4 3.7-6 7.5-6s6.9 2 7.5 6'
};

/**
 * The front and back of the insurance card, only visible on paper. To print only the card, the sheet is placed
 * directly in <body> while printing and everything else there is hidden (a class on <body> turns this on, so other
 * pages print as before). The text is always Arabic, right to left. The only logo is the school's own (School
 * Info); the drawings are our own: no official logo, stamp, signature or protected emblem (such as the red cross or crescent).
 */
@Component({
  selector: 'app-insurance-card',
  standalone: false,
  templateUrl: './insurance-card.component.html',
  styleUrl: './insurance-card.component.scss',
  // The sheet is moved out of this component while printing; every class starts with "hic-"
  encapsulation: ViewEncapsulation.None
})
export class InsuranceCardComponent implements OnDestroy {
  readonly card = signal<InsuranceCardData | null>(null);

  /** The lines on the back, in order */
  readonly details = computed<CardDetail[]>(() => {
    const c = this.card();
    return c ? [
      { label: 'المحافظة', value: c.governorate, icon: ICONS.pin },
      { label: 'المدرسة', value: c.schoolName, icon: ICONS.school },
      { label: 'العنوان', value: c.schoolAddress, icon: ICONS.home, wide: true },
      { label: 'العيادة التخصصية', value: c.specialistClinic, icon: ICONS.clinic },
      { label: 'المستشفى', value: c.hospital, icon: ICONS.hospital },
      { label: 'مدير المدرسة', value: c.principalName, icon: ICONS.person },
      { label: 'مدير فرع التأمين', value: c.insuranceBranchManager, icon: ICONS.person }
    ] : [];
  });

  private readonly sheet = viewChild.required<ElementRef<HTMLElement>>('sheet');
  private finishPrinting: (() => void) | null = null;
  private isPreparing = false;
  private destroyed = false;

  constructor(private host: ElementRef<HTMLElement>, private injector: Injector) {}

  ngOnDestroy(): void {
    this.destroyed = true;
    this.finishPrinting?.();
  }

  /** Prints the card once its photo is ready; resolves when printing ends, rejects when the photo can't be shown */
  async print(card: InsuranceCardData): Promise<void> {
    if (this.isPreparing || this.finishPrinting) return;
    this.isPreparing = true;
    try {
      await this.prepare(card);
    } finally {
      this.isPreparing = false;
    }
    if (this.destroyed) return;

    const sheet = this.sheet().nativeElement;
    await new Promise<void>(resolve => {
      this.finishPrinting = () => {
        this.finishPrinting = null;
        window.removeEventListener('afterprint', finish);
        document.body.classList.remove(PRINTING_CLASS);
        if (this.destroyed) {
          sheet.remove();
        } else {
          this.host.nativeElement.appendChild(sheet);
        }
        resolve();
      };
      const finish = () => this.finishPrinting?.();

      window.addEventListener('afterprint', finish);
      document.body.appendChild(sheet);
      document.body.classList.add(PRINTING_CLASS);
      window.print();
    });
    // Nothing private stays on the page
    this.card.set(null);
  }

  /** Shows the card and waits for its pictures and fonts; rejects when the photo can't be shown */
  private async prepare(card: InsuranceCardData): Promise<void> {
    // Unlike the photo, a damaged logo must not stop every card from being printed
    const logoSrc = await this.canShow(card.logoSrc) ? card.logoSrc : null;
    if (this.destroyed) return;

    const rendered = new Promise<void>(resolve => afterNextRender({ read: () => resolve() }, { injector: this.injector }));
    this.card.set({ ...card, logoSrc });
    await rendered;

    const images = this.sheet().nativeElement.querySelectorAll('img');
    await Promise.all([...images].map(image => image.decode()));
    await document.fonts?.ready;
  }

  private async canShow(src: string | null): Promise<boolean> {
    if (!src) return false;
    const image = new Image();
    image.src = src;
    try {
      await image.decode();
      return true;
    } catch {
      return false;
    }
  }
}
