import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { unsavedChangesGuard } from './core/forms/form-help';
import { SharedModule } from './shared.module';

// Clinic Components
import { VaccineListComponent } from './clinic/vaccines/vaccine-list.component';
import { VaccineSaveComponent } from './clinic/vaccines/vaccine-save.component';
import { VaccinationCampaignListComponent } from './clinic/vaccination-campaigns/vaccination-campaign-list.component';
import { VaccinationCampaignSaveComponent } from './clinic/vaccination-campaigns/vaccination-campaign-save.component';
import { ClinicVisitListComponent } from './clinic/visits/clinic-visit-list.component';
import { ClinicVisitSaveComponent } from './clinic/visits/clinic-visit-save.component';
import { StudentClinicListComponent } from './clinic/students/student-clinic-list.component';
import { StudentClinicComponent } from './clinic/students/student-clinic.component';

/** The /clinic/... pages, loaded the first time one of them is opened (inside the main layout and its guards) */
const routes: Routes = [
  {path: 'students', component: StudentClinicListComponent, data: {extraParameter: 'clinicMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'students/:id', component: StudentClinicComponent, data: {extraParameter: 'clinicMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'visits', component: ClinicVisitListComponent, data: {extraParameter: 'clinicMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'visits/save', component: ClinicVisitSaveComponent, data: {extraParameter: 'clinicMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'visits/save/:id', component: ClinicVisitSaveComponent, data: {extraParameter: 'clinicMenu', permission: 'edit'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'vaccines', component: VaccineListComponent, data: {extraParameter: 'clinicMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'vaccines/save', component: VaccineSaveComponent, data: {extraParameter: 'clinicMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'vaccines/save/:id', component: VaccineSaveComponent, data: {extraParameter: 'clinicMenu', permission: 'edit'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'vaccination-campaigns', component: VaccinationCampaignListComponent, data: {extraParameter: 'clinicMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'vaccination-campaigns/save', component: VaccinationCampaignSaveComponent, data: {extraParameter: 'clinicMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'vaccination-campaigns/save/:id', component: VaccinationCampaignSaveComponent, data: {extraParameter: 'clinicMenu', permission: 'edit'}, canDeactivate: [unsavedChangesGuard]},
];

@NgModule({
  declarations: [
    VaccineListComponent,
    VaccineSaveComponent,
    VaccinationCampaignListComponent,
    VaccinationCampaignSaveComponent,
    ClinicVisitListComponent,
    ClinicVisitSaveComponent,
    StudentClinicListComponent,
    StudentClinicComponent
  ],
  imports: [
    SharedModule,
    RouterModule.forChild(routes)
  ],
  exports: [
    VaccineListComponent,
    VaccineSaveComponent,
    VaccinationCampaignListComponent,
    VaccinationCampaignSaveComponent,
    ClinicVisitListComponent,
    ClinicVisitSaveComponent,
    StudentClinicListComponent,
    StudentClinicComponent
  ]
})
export class ClinicModule { }
