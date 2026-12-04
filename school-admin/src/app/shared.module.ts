import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { NgbModule } from '@ng-bootstrap/ng-bootstrap';
import { FontAwesomeModule } from '@fortawesome/angular-fontawesome';
import { TranslatePipe } from '@ngx-translate/core';

// Shared Components
import { PageTitleComponent } from './Layout/Components/page-title/page-title.component';
import { LanguageSwitcherComponent } from './Layout/Components/header/elements/language-switcher/language-switcher.component';
import { AcademicContextNoteComponent } from './Layout/Components/academic-context-note/academic-context-note.component';

import { DocumentSlotComponent } from './Layout/Components/document-slot/document-slot.component';

// Permission directives (*appCan / [appCanDisable])
import { CanDirective, CanDisableDirective } from './core/directives/can.directive';
// Search + rows per page + paging for any table (<table appDataTable>)
import { DataTableDirective } from './core/directives/data-table.directive';
// Every reactive form: errors shown and focused on Save, "unsaved changes" warning, Save row kept visible;
// file inputs with a translated picker
import { FilePickerDirective, FormHelpDirective } from './core/forms/form-help';

@NgModule({
  declarations: [
    PageTitleComponent,
    LanguageSwitcherComponent,
    AcademicContextNoteComponent,
    CanDirective,
    CanDisableDirective,
    DataTableDirective,
    DocumentSlotComponent,
    FormHelpDirective,
    FilePickerDirective
  ],
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    RouterModule,
    NgbModule,
    FontAwesomeModule,
    TranslatePipe
  ],
  exports: [
    PageTitleComponent,
    LanguageSwitcherComponent,
    AcademicContextNoteComponent,
    CanDirective,
    CanDisableDirective,
    DataTableDirective,
    DocumentSlotComponent,
    FormHelpDirective,
    FilePickerDirective,
    // Re-export commonly used modules for convenience
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    RouterModule,
    NgbModule,
    FontAwesomeModule,
    TranslatePipe
  ]
})
export class SharedModule { }